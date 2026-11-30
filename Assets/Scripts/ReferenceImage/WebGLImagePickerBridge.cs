using System;
using UnityEngine;

namespace BlockPuzzle.ReferenceImage
{
    /// <summary>
    /// Web 环境下的图片选择桥接类。
    ///
    /// 设计说明：
    ///   PlayWorks Luna 编译后 C# 变成 JavaScript，与浏览器同进程运行。
    ///   采用 Application.ExternalEval + ExternalCall 方案：
    ///   - C# → JS：ExternalEval(script) 执行 JS 代码（Luna 中等价于 eval(script)）
    ///   - JS → C#：ExternalCall(methodName, args) 回调 C# 静态方法
    ///
    ///   关键发现：Luna 的 Texture2D.LoadImage() 不工作（返回 true 但纹理保持 2x2 空），
    ///   因此不能走 base64 → C# LoadImage 路径。
    ///   改为在 JS 侧用 Image + Canvas 解码图片为 RGBA 像素数组，
    ///   传回 C# 后用 SetPixels32 写入纹理（单张纹理，POT 尺寸，稳定可靠）。
    ///
    /// 调用链：
    ///   C# OpenFilePicker(acceptFilter, onSelected, onCancelled)
    ///     → ExternalEval(注入 JS)
    ///     → JS: input.click() → 用户选择图片
    ///     → JS: new Image() → Canvas drawImage → getImageData → RGBA Uint8Array
    ///     → JS: 分块 base64 编码 RGBA 数据
    ///     → JS: ExternalCall("OnImageSelected", [width, height, base64_rgba])
    ///     → C# OnImageSelected(width, height, base64Rgba)
    ///     → C# new Texture2D(w,h) → SetPixels32 → Apply
    ///     → onSelected 回调 → ReferenceImageOverlayController
    /// </summary>
    internal static class WebGLImagePickerBridge
    {
        private const string LogTag = "[WebGLImagePicker]";

        private const string OnImageSelectedMethod =
            "BlockPuzzle.ReferenceImage.WebGLImagePickerBridge.OnImageSelected";
        private const string OnImageCancelledMethod =
            "BlockPuzzle.ReferenceImage.WebGLImagePickerBridge.OnImageCancelled";

        // 回调缓存
        private static Action<Texture2D> pendingOnSelected;
        private static Action pendingOnCancelled;

        /// <summary>
        /// 运行时检测是否在 Web 环境（浏览器）中运行。
        /// </summary>
        public static bool IsWebEnvironment()
        {
            return true;
        }

        /// <summary>
        /// 打开浏览器文件选择对话框。
        /// JS 侧完成图片解码为 RGBA 像素数据，传回 C# 创建 Texture2D。
        /// </summary>
        public static void OpenFilePicker(string acceptFilter, Action<Texture2D> onSelected, Action onCancelled)
        {
            Debug.Log($"{LogTag} OpenFilePicker: acceptFilter={acceptFilter}");

            pendingOnSelected = onSelected;
            pendingOnCancelled = onCancelled;

            try
            {
                var jsCode = BuildFilePickerJs(acceptFilter ?? "image/png,image/jpeg,image/bmp");
                Application.ExternalEval(jsCode);

                Debug.Log($"{LogTag} File picker JS injected, waiting for user selection...");
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LogTag} OpenFilePicker exception: {ex}");
                pendingOnSelected = null;
                pendingOnCancelled = null;
                onCancelled();
            }
        }

        /// <summary>
        /// JS → C# 回调：图片已解码为 RGBA 像素数据。
        /// </summary>
        public static void OnImageSelected(int width, int height, string base64Rgba)
        {
            Debug.Log($"{LogTag} OnImageSelected: {width}x{height}, base64 length={base64Rgba?.Length ?? 0}");

            var callback = pendingOnSelected;
            pendingOnSelected = null;
            pendingOnCancelled = null;

            if (callback == null)
            {
                Debug.LogWarning($"{LogTag} OnImageSelected but no pending callback");
                return;
            }

            try
            {
                var bytes = Convert.FromBase64String(base64Rgba);
                Debug.Log($"{LogTag} RGBA bytes decoded: {bytes.Length}, expected={width * height * 4}");

                if (bytes.Length != width * height * 4)
                {
                    Debug.LogError($"{LogTag} RGBA byte count mismatch: got {bytes.Length}, expected {width * height * 4}");
                    callback(null);
                    return;
                }

                // 将 RGBA 字节数组转为 Color32 数组
                // Canvas getImageData 的 Y 轴从上往下（y=0 在顶部），
                // Unity Texture2D 的 Y 轴从下往上（y=0 在底部），
                // 需要翻转行顺序，否则图片会上下颠倒。
                var pixels = new Color32[width * height];
                for (var y = 0; y < height; y++)
                {
                    var srcRow = y;
                    var dstRow = height - 1 - y;
                    for (var x = 0; x < width; x++)
                    {
                        var srcOffset = (srcRow * width + x) * 4;
                        var dstIndex = dstRow * width + x;
                        pixels[dstIndex] = new Color32(
                            bytes[srcOffset], bytes[srcOffset + 1],
                            bytes[srcOffset + 2], bytes[srcOffset + 3]);
                    }
                }

                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.SetPixels32(pixels);
                texture.Apply();

                Debug.Log($"{LogTag} Texture created from RGBA: {texture.width}x{texture.height}");
                callback(texture);
            }
            catch (Exception ex)
            {
                Debug.LogError($"{LogTag} OnImageSelected exception: {ex}");
                callback(null);
            }
        }

        /// <summary>
        /// JS → C# 回调：用户取消了选择。
        /// </summary>
        public static void OnImageCancelled()
        {
            Debug.Log($"{LogTag} OnImageCancelled called");

            var callback = pendingOnCancelled;
            pendingOnSelected = null;
            pendingOnCancelled = null;

            if (callback != null)
            {
                callback();
            }
        }

        /// <summary>
        /// 构建文件选择器的 JS 代码字符串。
        /// </summary>
        private static string BuildFilePickerJs(string acceptFilter)
        {
            return
                "(function() {" +
                "  var input = document.createElement('input');" +
                "  input.type = 'file';" +
                "  input.accept = '" + EscapeJs(acceptFilter) + "';" +
                "  input.style.display = 'none';" +
                "  document.body.appendChild(input);" +
                "  input.onchange = function(evt) {" +
                "    var file = evt.target.files[0];" +
                "    if (!file) {" +
                "      UnityEngine.Application.ExternalCall('" + OnImageCancelledMethod + "');" +
                "      document.body.removeChild(input);" +
                "      return;" +
                "    }" +
                "    var reader = new FileReader();" +
                "    reader.onload = function(e) {" +
                "      var img = new Image();" +
                "      img.onload = function() {" +
                "        var canvas = document.createElement('canvas');" +
                "        canvas.width = img.width;" +
                "        canvas.height = img.height;" +
                "        var ctx = canvas.getContext('2d');" +
                "        ctx.drawImage(img, 0, 0);" +
                "        var imageData = ctx.getImageData(0, 0, img.width, img.height);" +
                "        var rgba = imageData.data;" +
                "        var binary = '';" +
                "        var len = rgba.byteLength;" +
                "        for (var i = 0; i < len; i += 8192) {" +
                "          var chunk = rgba.subarray(i, Math.min(i + 8192, len));" +
                "          binary += String.fromCharCode.apply(null, chunk);" +
                "        }" +
                "        var base64Rgba = btoa(binary);" +
                "        UnityEngine.Application.ExternalCall('" + OnImageSelectedMethod + "', [img.width, img.height, base64Rgba]);" +
                "        document.body.removeChild(input);" +
                "      };" +
                "      img.src = e.target.result;" +
                "    };" +
                "    reader.onerror = function() {" +
                "      UnityEngine.Application.ExternalCall('" + OnImageCancelledMethod + "');" +
                "      document.body.removeChild(input);" +
                "    };" +
                "    reader.readAsDataURL(file);" +
                "  };" +
                "  input.click();" +
                "})();";
        }

        private static string EscapeJs(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"");
        }
    }
}
