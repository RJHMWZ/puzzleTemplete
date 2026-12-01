using UnityEngine;

namespace ChristmasBlockBlast
{
	public sealed class AudioController : MonoBehaviour
	{
		public ChristmasAssetCatalog Art;

		private AudioSource music;

		private AudioSource effects;

		public void Initialize(ChristmasAssetCatalog art)
		{
			Art = art;
			music = base.gameObject.AddComponent<AudioSource>();
			effects = base.gameObject.AddComponent<AudioSource>();
			music.loop = true;
			music.volume = 0.15f;
			music.clip = Art.Sound("jingle-bells-loop");
		}

		public void Unlock()
		{
			if ((bool)music && !music.isPlaying)
			{
				music.Play();
			}
		}

		public void Play(string name, float volume = 1f)
		{
			AudioClip clip = Art.Sound(name);
			if ((bool)clip)
			{
				effects.PlayOneShot(clip, volume);
			}
		}

		public void Clear(int lines)
		{
			int variant = ((lines >= 5) ? 5 : ((lines >= 3) ? Random.Range(3, 5) : Random.Range(1, 3)));
			Play("xiaochu" + variant, 0.6f);
		}
	}
}
