#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EditorTool
{
    /// <summary>
    /// Optimizes extracted export images without changing imported Unity assets.
    /// The caller retains the original resource ID and uses the returned MIME type.
    /// </summary>
    public static class PlayableHtmlImageOptimizer
    {
        private const string EncoderFlags = "-quiet -lossless -exact -z 9";
        private const int TimeoutMilliseconds = 45000;
        private static readonly byte[] PngSignature = { 137, 80, 78, 71, 13, 10, 26, 10 };

        /// <summary>
        /// Returns a cached, strictly smaller lossless WebP, or the original PNG.
        /// Only extracted PNGs outside Assets may be passed to this export helper.
        /// </summary>
        public static string OptimizePngForEmbedding(string sourcePng)
        {
            ValidateInput(sourcePng);
            string input = Path.GetFullPath(sourcePng);
            string temporaryOutput = null;
            try
            {
                PackageInfo package = PackageInfo.GetAllRegisteredPackages()
                    .FirstOrDefault(item => item.name == "com.unity.playworks.upp");
                if (package == null || string.IsNullOrEmpty(package.resolvedPath))
                    return KeepPng(sourcePng, "Playworks SDK package could not be resolved.");

                DirectoryInfo sdk = Directory.GetParent(package.resolvedPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (sdk == null) return KeepPng(sourcePng, "Playworks SDK root could not be resolved.");
                string relativeTool;
                if (Application.platform == RuntimePlatform.WindowsEditor)
                    relativeTool = Path.Combine("tools", "libwebp", "win64", "cwebp.exe");
                else if (Application.platform == RuntimePlatform.OSXEditor)
                    relativeTool = Path.Combine("tools", "libwebp", "mac64", "cwebp");
                else
                    return KeepPng(sourcePng, "This editor platform has no configured SDK WebP encoder.");

                string encoder = Path.Combine(sdk.FullName, relativeTool);
                if (!File.Exists(encoder)) return KeepPng(sourcePng, "SDK WebP encoder is missing: " + encoder);

                // Hash the executable as well as the package version: replacing
                // cwebp inside one SDK version must invalidate previous results.
                string key = HashText("v1\n" + package.version + "\n" + HashFile(encoder)
                    + "\n" + EncoderFlags + "\n" + HashFile(input));
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string cacheDirectory = Path.Combine(projectRoot, "Library", "PlayableHtmlImageOptimizer");
                Directory.CreateDirectory(cacheDirectory);
                string cachedWebp = Path.Combine(cacheDirectory, key + ".webp");
                string keepPngMarker = Path.Combine(cacheDirectory, key + ".png-is-smaller");
                long originalLength = new FileInfo(input).Length;
                if (IsCompleteWebp(cachedWebp) && new FileInfo(cachedWebp).Length < originalLength) return cachedWebp;
                if (File.Exists(keepPngMarker)) return sourcePng;

                temporaryOutput = Path.Combine(cacheDirectory, key + "." + Guid.NewGuid().ToString("N") + ".webp");
                string arguments = EncoderFlags + " " + QuoteArgument(input) + " -o " + QuoteArgument(temporaryOutput);
                string error;
                if (!Encode(encoder, arguments, out error)) return KeepPng(sourcePng, error);
                if (!IsCompleteWebp(temporaryOutput)) return KeepPng(sourcePng, "Encoder did not produce a complete WebP image.");
                if (new FileInfo(temporaryOutput).Length >= originalLength)
                {
                    // Content/encoder/flags keyed: do not retry an unchanged
                    // image on each fresh ZIP extraction when PNG is smaller.
                    File.WriteAllText(keepPngMarker, "PNG is no larger.", Encoding.ASCII);
                    return sourcePng;
                }

                if (File.Exists(cachedWebp)) File.Delete(cachedWebp);
                try
                {
                    File.Move(temporaryOutput, cachedWebp);
                }
                catch (IOException)
                {
                    // Another export may have filled the same content cache.
                    if (!IsCompleteWebp(cachedWebp) || new FileInfo(cachedWebp).Length >= originalLength) throw;
                }
                return cachedWebp;
            }
            catch (Exception error)
            {
                return KeepPng(sourcePng, "Lossless optimization failed: " + ShortMessage(error.Message));
            }
            finally
            {
                if (temporaryOutput != null && File.Exists(temporaryOutput))
                {
                    try { File.Delete(temporaryOutput); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static void ValidateInput(string sourcePng)
        {
            if (string.IsNullOrWhiteSpace(sourcePng)) throw new ArgumentException("An extracted PNG path is required.", nameof(sourcePng));
            if (!File.Exists(sourcePng)) throw new FileNotFoundException("Extracted PNG was not found.", sourcePng);
            if (!string.Equals(Path.GetExtension(sourcePng), ".png", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Only extracted PNG files can be optimized.", nameof(sourcePng));
            string input = Path.GetFullPath(sourcePng);
            string assets = Path.GetFullPath(Application.dataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            if (input.StartsWith(assets, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Pass the extracted export PNG, not an imported Assets file.", nameof(sourcePng));
            var header = new byte[PngSignature.Length];
            using (var stream = File.OpenRead(input))
            {
                if (stream.Read(header, 0, header.Length) != header.Length || !header.SequenceEqual(PngSignature))
                    throw new ArgumentException("Input does not have a valid PNG signature.", nameof(sourcePng));
            }
        }

        private static bool Encode(string encoder, string arguments, out string error)
        {
            error = null;
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo
                {
                    FileName = encoder,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                if (!process.Start())
                {
                    error = "SDK WebP encoder did not start.";
                    return false;
                }
                // Start both reads before waiting so neither redirected pipe
                // can fill and block the encoder.
                Task<string> output = process.StandardOutput.ReadToEndAsync();
                Task<string> diagnostic = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(TimeoutMilliseconds))
                {
                    try { process.Kill(); }
                    catch (InvalidOperationException) { }
                    process.WaitForExit(5000);
                    error = "SDK WebP encoder exceeded the 45-second image timeout.";
                    return false;
                }
                if (!Task.WaitAll(new Task[] { output, diagnostic }, 5000))
                {
                    error = "SDK WebP encoder output streams did not close.";
                    return false;
                }
                if (process.ExitCode != 0)
                {
                    error = "SDK WebP encoder exited with " + process.ExitCode + ": " + ShortMessage(diagnostic.Result);
                    return false;
                }
                return true;
            }
        }

        private static bool IsCompleteWebp(string path)
        {
            if (!File.Exists(path)) return false;
            var header = new byte[12];
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length < 20 || stream.Read(header, 0, header.Length) != header.Length) return false;
                if (Encoding.ASCII.GetString(header, 0, 4) != "RIFF" || Encoding.ASCII.GetString(header, 8, 4) != "WEBP") return false;
                uint payloadLength = (uint)(header[4] | header[5] << 8 | header[6] << 16 | header[7] << 24);
                return (long)payloadLength + 8 == stream.Length;
            }
        }

        private static string HashFile(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static string HashText(string value)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", string.Empty).ToLowerInvariant();
        }

        private static string QuoteArgument(string value)
        {
            var result = new StringBuilder("\"");
            int slashes = 0;
            foreach (char character in value)
            {
                if (character == '\\') { slashes++; continue; }
                if (character == '"')
                {
                    result.Append('\\', slashes * 2 + 1);
                    result.Append(character);
                }
                else
                {
                    result.Append('\\', slashes);
                    result.Append(character);
                }
                slashes = 0;
            }
            result.Append('\\', slashes * 2);
            result.Append('"');
            return result.ToString();
        }

        private static string KeepPng(string path, string reason)
        {
            Debug.LogWarning("[PlayableHtmlImageOptimizer] Keeping PNG " + Path.GetFileName(path) + ": " + reason);
            return path;
        }

        private static string ShortMessage(string value)
        {
            string message = (value ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
            return message.Length <= 400 ? message : message.Substring(0, 400);
        }
    }
}
#endif
