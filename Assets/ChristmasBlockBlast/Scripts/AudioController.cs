using UnityEngine;

namespace ChristmasBlockBlast
{
    public sealed class AudioController : MonoBehaviour
    {
        public ChristmasAssetCatalog Art;
        private AudioSource music, effects;
        public void Initialize(ChristmasAssetCatalog art)
        {
            Art = art; music = gameObject.AddComponent<AudioSource>(); effects = gameObject.AddComponent<AudioSource>();
            music.loop = true; music.volume = .15f; music.clip = Art.Sound("jingle-bells-loop");
        }
        public void Unlock() { if (music && !music.isPlaying) music.Play(); }
        public void Play(string name, float volume = 1) { var clip = Art.Sound(name); if (clip) effects.PlayOneShot(clip, volume); }
        public void Clear(int lines)
        {
            int variant = lines >= 5 ? 5 : lines >= 3 ? Random.Range(3, 5) : Random.Range(1, 3);
            Play("xiaochu" + variant, .6f);
        }
    }
}
