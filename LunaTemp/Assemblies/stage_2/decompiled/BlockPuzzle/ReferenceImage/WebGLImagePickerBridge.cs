using System;
using UnityEngine;

namespace BlockPuzzle.ReferenceImage
{
	internal static class WebGLImagePickerBridge
	{
		private const string LogTag = "[WebGLImagePicker]";

		private const string OnImageSelectedMethod = "BlockPuzzle.ReferenceImage.WebGLImagePickerBridge.OnImageSelected";

		private const string OnImageCancelledMethod = "BlockPuzzle.ReferenceImage.WebGLImagePickerBridge.OnImageCancelled";

		private static Action<Texture2D> pendingOnSelected;

		private static Action pendingOnCancelled;

		public static bool IsWebEnvironment()
		{
			return true;
		}

		public static void OpenFilePicker(string acceptFilter, Action<Texture2D> onSelected, Action onCancelled)
		{
			Debug.Log("[WebGLImagePicker] OpenFilePicker: acceptFilter=" + acceptFilter);
			pendingOnSelected = onSelected;
			pendingOnCancelled = onCancelled;
			try
			{
				string jsCode = BuildFilePickerJs(acceptFilter ?? "image/png,image/jpeg,image/bmp");
				Application.ExternalEval(jsCode);
				Debug.Log("[WebGLImagePicker] File picker JS injected, waiting for user selection...");
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Format("{0} OpenFilePicker exception: {1}", "[WebGLImagePicker]", ex));
				pendingOnSelected = null;
				pendingOnCancelled = null;
				onCancelled();
			}
		}

		public static void OnImageSelected(int width, int height, string base64Rgba)
		{
			Debug.Log(string.Format("{0} OnImageSelected: {1}x{2}, base64 length={3}", "[WebGLImagePicker]", width, height, base64Rgba?.Length ?? 0));
			Action<Texture2D> callback = pendingOnSelected;
			pendingOnSelected = null;
			pendingOnCancelled = null;
			if (callback == null)
			{
				Debug.LogWarning("[WebGLImagePicker] OnImageSelected but no pending callback");
				return;
			}
			try
			{
				byte[] bytes = Convert.FromBase64String(base64Rgba);
				Debug.Log(string.Format("{0} RGBA bytes decoded: {1}, expected={2}", "[WebGLImagePicker]", bytes.Length, width * height * 4));
				if (bytes.Length != width * height * 4)
				{
					Debug.LogError(string.Format("{0} RGBA byte count mismatch: got {1}, expected {2}", "[WebGLImagePicker]", bytes.Length, width * height * 4));
					callback(null);
					return;
				}
				Color32[] pixels = new Color32[width * height];
				for (int y = 0; y < height; y++)
				{
					int srcRow = y;
					int dstRow = height - 1 - y;
					for (int x = 0; x < width; x++)
					{
						int srcOffset = (srcRow * width + x) * 4;
						int dstIndex = dstRow * width + x;
						pixels[dstIndex] = new Color32(bytes[srcOffset], bytes[srcOffset + 1], bytes[srcOffset + 2], bytes[srcOffset + 3]);
					}
				}
				Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
				texture.SetPixels32(pixels);
				texture.Apply();
				Debug.Log(string.Format("{0} Texture created from RGBA: {1}x{2}", "[WebGLImagePicker]", texture.width, texture.height));
				callback(texture);
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Format("{0} OnImageSelected exception: {1}", "[WebGLImagePicker]", ex));
				callback(null);
			}
		}

		public static void OnImageCancelled()
		{
			Debug.Log("[WebGLImagePicker] OnImageCancelled called");
			Action callback = pendingOnCancelled;
			pendingOnSelected = null;
			pendingOnCancelled = null;
			callback?.Invoke();
		}

		private static string BuildFilePickerJs(string acceptFilter)
		{
			return "(function() {  var input = document.createElement('input');  input.type = 'file';  input.accept = '" + EscapeJs(acceptFilter) + "';  input.style.display = 'none';  document.body.appendChild(input);  input.onchange = function(evt) {    var file = evt.target.files[0];    if (!file) {      UnityEngine.Application.ExternalCall('BlockPuzzle.ReferenceImage.WebGLImagePickerBridge.OnImageCancelled');      document.body.removeChild(input);      return;    }    var reader = new FileReader();    reader.onload = function(e) {      var img = new Image();      img.onload = function() {        var canvas = document.createElement('canvas');        canvas.width = img.width;        canvas.height = img.height;        var ctx = canvas.getContext('2d');        ctx.drawImage(img, 0, 0);        var imageData = ctx.getImageData(0, 0, img.width, img.height);        var rgba = imageData.data;        var binary = '';        var len = rgba.byteLength;        for (var i = 0; i < len; i += 8192) {          var chunk = rgba.subarray(i, Math.min(i + 8192, len));          binary += String.fromCharCode.apply(null, chunk);        }        var base64Rgba = btoa(binary);        UnityEngine.Application.ExternalCall('BlockPuzzle.ReferenceImage.WebGLImagePickerBridge.OnImageSelected', [img.width, img.height, base64Rgba]);        document.body.removeChild(input);      };      img.src = e.target.result;    };    reader.onerror = function() {      UnityEngine.Application.ExternalCall('BlockPuzzle.ReferenceImage.WebGLImagePickerBridge.OnImageCancelled');      document.body.removeChild(input);    };    reader.readAsDataURL(file);  };  input.click();})();";
		}

		private static string EscapeJs(string s)
		{
			if (string.IsNullOrEmpty(s))
			{
				return s;
			}
			return s.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"");
		}
	}
}
