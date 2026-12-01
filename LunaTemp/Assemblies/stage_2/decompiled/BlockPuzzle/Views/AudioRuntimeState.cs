using UnityEngine;

namespace BlockPuzzle.Views
{
	public class AudioRuntimeState
	{
		private float? masterVolume;

		private bool? soundEnabled;

		public float? MasterVolume
		{
			get
			{
				return masterVolume;
			}
			set
			{
				if (value.HasValue)
				{
					masterVolume = Mathf.Clamp01(value.Value);
				}
				else
				{
					masterVolume = null;
				}
			}
		}

		public bool? SoundEnabled
		{
			get
			{
				return soundEnabled;
			}
			set
			{
				soundEnabled = value;
			}
		}

		public void Reset()
		{
			masterVolume = null;
			soundEnabled = null;
		}
	}
}
