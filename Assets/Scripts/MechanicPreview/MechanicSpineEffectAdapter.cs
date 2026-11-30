using UnityEngine;

namespace MechanicPuzzle.Preview
{
    /// <summary>
    /// Target-project adapter for one-shot Spine effect prefabs.
    ///
    /// The client prefabs used BlockPuzzle.Feedback.SpineEffectPlayer, but the
    /// target runtime owns Spine playback through MechanicSpinePlayer. Keep
    /// the target player's sorting/fit/slot behavior and add only the
    /// one-shot lifetime contract required by these imported prefabs.
    /// </summary>
    public sealed class MechanicSpineEffectAdapter : MechanicSpinePlayer
    {
        public void Play(string animationName)
        {
            if (string.IsNullOrEmpty(animationName))
            {
                Destroy(gameObject);
                return;
            }

            PlayOnce(animationName, DestroyAfterPlayback);
        }

        private void DestroyAfterPlayback()
        {
            if (this != null && gameObject != null)
            {
                Destroy(gameObject);
            }
        }
    }
}
