using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public sealed class MechanicSpineEffectAdapter : MechanicSpinePlayer
	{
		public void Play(string animationName)
		{
			if (string.IsNullOrEmpty(animationName))
			{
				Object.Destroy(base.gameObject);
			}
			else
			{
				PlayOnce(animationName, DestroyAfterPlayback);
			}
		}

		private void DestroyAfterPlayback()
		{
			if (this != null && base.gameObject != null)
			{
				Object.Destroy(base.gameObject);
			}
		}
	}
}
