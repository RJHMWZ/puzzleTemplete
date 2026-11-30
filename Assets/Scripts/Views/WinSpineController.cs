using System;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using MechanicPuzzle.Preview;
using Spine.Unity;
using UnityEngine;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// Reproduces the original client's win Spine sequence.  The Spine "clear"
    /// event clears the native board, but mechanic overlays are deliberately
    /// kept alive until the animation completes so their final particles are
    /// not cut after the opening flash.
    /// </summary>
    public class WinSpineController : MonoBehaviour
    {
        private const string WinAnimationName = "show";

        private IEventBus eventBus;
        private SkeletonDataAsset skeletonData;
        private GameObject effectObject;
        private MechanicSpinePlayer player;
        private Action clearBoard;
        private Action completeSequence;
        private bool subscribed;
        private bool clearHandled;
        private bool completionHandled;

        public void Initialize(
            IEventBus targetEventBus,
            SkeletonDataAsset targetSkeletonData,
            Action onClearBoard,
            Action onCompleteSequence)
        {
            Unsubscribe();
            eventBus = targetEventBus;
            skeletonData = targetSkeletonData;
            clearBoard = onClearBoard;
            completeSequence = onCompleteSequence;

            if (eventBus != null)
            {
                eventBus.Subscribe<GameWinEvent>(OnGameWin);
                subscribed = true;
            }

            EnsureEffectObject();
        }

        public void Play()
        {
            clearHandled = false;
            completionHandled = false;

            if (!EnsureEffectObject())
            {
                InvokeClearOnce();
                InvokeCompletionOnce();
                return;
            }

            effectObject.SetActive(true);
            effectObject.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            effectObject.transform.localRotation = Quaternion.identity;
            effectObject.transform.localScale = Vector3.one * 1.33f;
            player.SetSortingOrder(GameplaySortingOrders.WorldUi);
            player.PlayOnceWithEvents(
                WinAnimationName,
                OnSpineEvent,
                () =>
                {
                    if (effectObject != null)
                    {
                        effectObject.SetActive(false);
                    }

                    // Keep a safe fallback for malformed/missing Spine events,
                    // but use the actual animation completion rather than a
                    // guessed timer before entering the playable end card.
                    InvokeClearOnce();
                    InvokeCompletionOnce();
                });
        }

        private bool EnsureEffectObject()
        {
            if (effectObject != null && player != null)
            {
                return true;
            }

            if (skeletonData == null)
            {
                Debug.LogWarning("[WinSpineController] Win SkeletonDataAsset is not configured.");
                return false;
            }

            effectObject = new GameObject("WinSpineEffect");
            effectObject.transform.SetParent(transform, false);
            SkeletonAnimation.AddToGameObject(effectObject, skeletonData);
            player = effectObject.AddComponent<MechanicSpinePlayer>();
            player.SetSortingOrder(GameplaySortingOrders.WorldUi);
            effectObject.SetActive(false);
            return true;
        }

        private void OnGameWin(GameWinEvent evt)
        {
            CollectionGoalDisplay goalDisplay = CollectionGoalDisplay.Instance;
            if (goalDisplay != null)
            {
                goalDisplay.RunAfterFinalTickShow(Play);
                return;
            }

            Play();
        }

        private void OnSpineEvent(string eventName)
        {
            if (eventName == "clear")
            {
                InvokeClearOnce();
            }

            if (eventName == "clear" || eventName == "mask")
            {
                Debug.Log($"[WinSpineController] Spine event: {eventName}");
            }
        }

        private void InvokeClearOnce()
        {
            if (clearHandled)
            {
                return;
            }

            clearHandled = true;
            clearBoard?.Invoke();
        }

        private void InvokeCompletionOnce()
        {
            if (completionHandled)
            {
                return;
            }

            completionHandled = true;
            completeSequence?.Invoke();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (subscribed && eventBus != null)
            {
                eventBus.Unsubscribe<GameWinEvent>(OnGameWin);
            }

            subscribed = false;
        }
    }
}
