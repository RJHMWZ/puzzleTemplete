namespace BlockPuzzle.Views
{
    /// <summary>
    /// 音频运行时状态 - 与配置分离
    /// </summary>
    public class AudioRuntimeState
    {
        private float? masterVolume;
        private bool? soundEnabled;

        public float? MasterVolume
        {
            get => masterVolume;
            set
            {
                if (value.HasValue)
                    masterVolume = UnityEngine.Mathf.Clamp01(value.Value);
                else
                    masterVolume = null;
            }
        }

        public bool? SoundEnabled
        {
            get => soundEnabled;
            set => soundEnabled = value;
        }

        public void Reset()
        {
            masterVolume = null;
            soundEnabled = null;
        }
    }
}
