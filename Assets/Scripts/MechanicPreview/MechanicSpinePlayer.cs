using System;
using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    /// <summary>
    /// Keeps Spine event delegate signatures in a type that has no UnityEngine
    /// dependency. Luna decompiles each top-level type separately; isolating the
    /// signature prevents it from importing both Spine.Event and UnityEngine.Event
    /// and then emitting the ambiguous short name "Event".
    /// </summary>
    internal static class MechanicSpineEventRelay
    {
        public static void SubscribeOnce(TrackEntry entry, string eventName, Action onEvent)
        {
            if (entry == null || string.IsNullOrEmpty(eventName) || onEvent == null)
            {
                return;
            }

            bool invoked = false;
            entry.Event += (TrackEntry _, Spine.Event spineEvent) =>
            {
                if (invoked || spineEvent?.Data == null || spineEvent.Data.Name != eventName)
                {
                    return;
                }

                invoked = true;
                onEvent.Invoke();
            };
        }

        public static void Subscribe(TrackEntry entry, Action<string> onEvent)
        {
            if (entry == null || onEvent == null)
            {
                return;
            }

            entry.Event += (TrackEntry _, Spine.Event spineEvent) =>
            {
                if (spineEvent?.Data != null)
                {
                    onEvent.Invoke(spineEvent.Data.Name);
                }
            };
        }
    }

    public enum MechanicSpineFitBoundsSource
    {
        SetupPose,
        CurrentPose
    }

    [RequireComponent(typeof(SkeletonAnimation))]
    public class MechanicSpinePlayer : MonoBehaviour
    {
        [SerializeField] private SkeletonAnimation skeletonAnimation;
        private int sortingOrder;
        private bool hasSortingOrder;
        private readonly HashSet<string> hiddenSlotNames = new HashSet<string>();
        private readonly HashSet<string> visibleSlotNames = new HashSet<string>();
        private bool useVisibleSlotFilter;
        private bool slotFilterSubscribed;
#if UNITY_LUNA
        // Luna runs on the browser's main thread. Rebuilding every idle Spine
        // mesh every frame is a persistent steady-state cost on the all-elements
        // challenge board. Keep animation time/events current, but stagger idle
        // pose/mesh generation across four frames. On skipped frames only the
        // AnimationState clock advances; this preserves idle playback speed but
        // avoids re-applying every bone and rebuilding a mesh that will not be
        // displayed. One-shot/action clips always use a full update so their
        // silhouettes, events and completion visuals stay exact.
        private const int LunaIdleMeshUpdateInterval = 4;
        private static int lunaIdleMeshSequence;
        private int lunaIdleMeshFrameOffset;
        private int lunaForceFullMeshFrame = -1;
        private bool lunaThrottleIdleMesh;
        private bool lunaFreezeStaticIdle;
        private bool lunaBlendModeFallbackEnabled;
#endif

        private void Awake()
        {
            EnsureSkeletonAnimation();
#if UNITY_LUNA
            // Instance ids are commonly allocated with the same parity, so a
            // small round-robin counter distributes work more reliably than
            // GetInstanceID() % 2.
            lunaIdleMeshFrameOffset = lunaIdleMeshSequence++ % LunaIdleMeshUpdateInterval;
#endif
        }

#if UNITY_LUNA
        /// <summary>
        /// Enables the WebGL-safe material path for a Spine asset whose blend-mode
        /// materials are not rendered correctly by the Luna bridge. The original
        /// texture and slot animation are retained; only the Additive/Screen
        /// material blend is replaced with the asset's normal Spine material.
        /// </summary>
        public void SetLunaBlendModeFallback(bool enabled)
        {
            lunaBlendModeFallbackEnabled = enabled;
            if (enabled && EnsureSkeletonAnimation())
            {
                ApplyLunaBlendModeFallback();
            }
        }

        private void ApplyLunaBlendModeFallback()
        {
            if (!lunaBlendModeFallbackEnabled
                || skeletonAnimation == null
                || !skeletonAnimation.valid)
            {
                return;
            }

            // CupHolder's prefab contains the normal material at slot 0 and its
            // Additive/Screen variants at slots 1/2.  CustomMaterialOverride is
            // the Spine runtime's supported replacement hook and is applied again
            // whenever the mesh is rebuilt, including when light_click reveals
            // the glow slots.
            Renderer meshRenderer = GetComponent<Renderer>();
            Material[] authoredMaterials = meshRenderer != null
                ? meshRenderer.sharedMaterials
                : null;

            // Prefer the AtlasAsset's primary material.  MeshRenderer.sharedMaterials
            // is rewritten by SkeletonRenderer after the first mesh build, so its
            // first slot is not a stable source of truth across Luna refreshes.
            Material normalMaterial = null;
            SkeletonDataAsset dataAsset = skeletonAnimation.skeletonDataAsset;
            if (dataAsset?.atlasAssets != null)
            {
                for (int i = 0; i < dataAsset.atlasAssets.Length; i++)
                {
                    if (dataAsset.atlasAssets[i]?.PrimaryMaterial != null)
                    {
                        normalMaterial = dataAsset.atlasAssets[i].PrimaryMaterial;
                        break;
                    }
                }
            }

            if (normalMaterial == null && authoredMaterials != null && authoredMaterials.Length > 0)
            {
                normalMaterial = authoredMaterials[0];
            }
            if (normalMaterial == null)
            {
                return;
            }

            if (authoredMaterials != null)
            {
                for (int i = 0; i < authoredMaterials.Length; i++)
                {
                    Material blendMaterial = authoredMaterials[i];
                    if (blendMaterial != null && blendMaterial != normalMaterial)
                    {
                        skeletonAnimation.CustomMaterialOverride[blendMaterial] = normalMaterial;
                    }
                }
            }

            // The blend-mode importer clones AtlasRegions and assigns the
            // Additive/Screen replacement materials to those cloned pages.  Add
            // the serialized replacement objects explicitly as well; this covers
            // the case where Luna has already replaced MeshRenderer.sharedMaterials
            // with a shorter submesh array before the first light_click rebuild.
            if (dataAsset?.blendModeMaterials != null)
            {
                AddBlendModeOverrides(dataAsset.blendModeMaterials.additiveMaterials, normalMaterial);
                AddBlendModeOverrides(dataAsset.blendModeMaterials.screenMaterials, normalMaterial);
                AddBlendModeOverrides(dataAsset.blendModeMaterials.multiplyMaterials, normalMaterial);
            }
        }

        private void AddBlendModeOverrides(
            IList<BlendModeMaterials.ReplacementMaterial> replacements,
            Material normalMaterial)
        {
            if (replacements == null || normalMaterial == null)
            {
                return;
            }

            for (int i = 0; i < replacements.Count; i++)
            {
                Material blendMaterial = replacements[i]?.material;
                if (blendMaterial != null && blendMaterial != normalMaterial)
                {
                    skeletonAnimation.CustomMaterialOverride[blendMaterial] = normalMaterial;
                }
            }
        }

        private void Update()
        {
            if (skeletonAnimation == null || !skeletonAnimation.valid)
            {
                return;
            }

            if (!lunaThrottleIdleMesh || Time.frameCount <= lunaForceFullMeshFrame + 1)
            {
                // Keep one complete frame after the animation switch as well as
                // the switch frame itself. A completion callback can change the
                // idle after this component's Update has already run; the extra
                // frame guarantees SkeletonAnimation.LateUpdate rebuilds that
                // new pose before a static idle disables both components.
                skeletonAnimation.UpdateMode = UpdateMode.FullUpdate;
                return;
            }

            if (lunaFreezeStaticIdle)
            {
                // Setup-pose idles such as CupHolder/light_stand have a real
                // animation entry but zero duration and no changing timelines.
                // After their switch frame has rendered, both animation and mesh
                // work can stop until Play/PlayOnce changes the track again.
                skeletonAnimation.UpdateMode = UpdateMode.Nothing;
                skeletonAnimation.enabled = false;
                enabled = false;
                return;
            }

            bool updateMesh =
                (Time.frameCount + lunaIdleMeshFrameOffset) % LunaIdleMeshUpdateInterval == 0;
            skeletonAnimation.UpdateMode = updateMesh
                ? UpdateMode.FullUpdate
                : UpdateMode.OnlyAnimationStatus;
        }

        private void SetLunaIdleMeshThrottling(bool enabled, string animationName = null)
        {
            this.enabled = true;
            if (skeletonAnimation != null)
            {
                skeletonAnimation.enabled = true;
            }

            lunaThrottleIdleMesh = enabled;
            lunaFreezeStaticIdle = false;
            if (enabled
                && skeletonAnimation?.Skeleton?.Data != null
                && !string.IsNullOrEmpty(animationName))
            {
                Spine.Animation animation = skeletonAnimation.Skeleton.Data.FindAnimation(animationName);
                lunaFreezeStaticIdle = animation != null && animation.Duration <= 0.0001f;
            }
            lunaForceFullMeshFrame = Time.frameCount;
            // The animation switch itself must be rendered immediately. Update()
            // starts staggering subsequent idle frames only after this call.
            if (skeletonAnimation != null)
            {
                skeletonAnimation.UpdateMode = UpdateMode.FullUpdate;
            }
        }
#endif

        public void Play(string animationName, bool loop)
        {
            if (string.IsNullOrEmpty(animationName) || !EnsureSkeletonAnimation())
            {
                return;
            }

            skeletonAnimation.AnimationState.SetAnimation(0, animationName, loop);
#if UNITY_LUNA
            SetLunaIdleMeshThrottling(loop, animationName);
#endif
            ApplyCurrentPose();
            ApplySortingOrder();
        }

        public void PlayOnce(string animationName, Action onComplete = null)
        {
            PlayOnce(animationName, null, null, onComplete);
        }

        public void PlayOnce(string animationName, string eventName, Action onEvent, Action onComplete = null)
        {
            if (string.IsNullOrEmpty(animationName) || !EnsureSkeletonAnimation())
            {
                onComplete?.Invoke();
                return;
            }

            bool invoked = false;
            void InvokeOnce()
            {
                if (invoked)
                {
                    return;
                }

                invoked = true;
                onComplete?.Invoke();
            }

            TrackEntry entry = skeletonAnimation.AnimationState.SetAnimation(0, animationName, false);
#if UNITY_LUNA
            SetLunaIdleMeshThrottling(false);
#endif
            // SetAnimation only changes the track.  The normal Unity update loop
            // applies that track before the next render, but the Luna/WebGL bridge
            // can render a frame in between.  Apply the pose now so one-shot
            // effects (toaster bread, pencil tip, landing/death clips) never show
            // their setup-pose rectangle for a frame.
            ApplyCurrentPose();
            ApplySortingOrder();
            if (!string.IsNullOrEmpty(eventName) && onEvent != null)
            {
                MechanicSpineEventRelay.SubscribeOnce(entry, eventName, onEvent);
            }

            entry.Complete += _ => InvokeOnce();
            entry.Interrupt += _ => InvokeOnce();
            entry.End += _ => InvokeOnce();
#if UNITY_LUNA
            StartCoroutine(InvokeCompletionFallback(
                entry,
                animationName,
                _ => InvokeOnce()));
#endif
        }

        public void PlayOnceWithEvents(
            string animationName,
            Action<string> onEvent,
            Action onComplete = null,
            string timedEventName = null,
            float timedEventTime = -1f,
            IReadOnlyList<float> callbackTimes = null,
            Action<float> onTimedCallback = null,
            Action<bool> onFinished = null,
            float mixDurationOverride = -1f)
        {
            if (string.IsNullOrEmpty(animationName) || !EnsureSkeletonAnimation())
            {
                onComplete?.Invoke();
                return;
            }

            bool invoked = false;
            void InvokeOnce(bool completedNaturally)
            {
                if (invoked)
                {
                    return;
                }

                invoked = true;
                onFinished?.Invoke(completedNaturally);
                onComplete?.Invoke();
            }

            TrackEntry entry = skeletonAnimation.AnimationState.SetAnimation(0, animationName, false);
#if UNITY_LUNA
            SetLunaIdleMeshThrottling(false);
#endif
            if (mixDurationOverride >= 0f)
            {
                entry.MixDuration = mixDurationOverride;
            }
            ApplyCurrentPose();
            ApplySortingOrder();
            if (!string.IsNullOrEmpty(timedEventName) && timedEventTime >= 0f && onEvent != null)
            {
                StartCoroutine(InvokeTimedEvent(entry, timedEventName, timedEventTime, onEvent));
            }

            if (callbackTimes != null && onTimedCallback != null)
            {
                for (int i = 0; i < callbackTimes.Count; i++)
                {
                    StartCoroutine(InvokeTimedCallback(
                        entry,
                        Mathf.Max(0f, callbackTimes[i]),
                        onTimedCallback));
                }
            }

            if (onEvent != null)
            {
                MechanicSpineEventRelay.Subscribe(entry, onEvent);
            }

            entry.Complete += _ => InvokeOnce(true);
            entry.Interrupt += _ => InvokeOnce(false);
            entry.End += _ => InvokeOnce(false);
#if UNITY_LUNA
            StartCoroutine(InvokeCompletionFallback(entry, animationName, InvokeOnce));
#endif
        }

#if UNITY_LUNA
        /// <summary>
        /// Luna's Spine bridge can miss Complete/End for a non-looping track.
        /// Mechanic removal is deliberately tied to completion, so a missed event
        /// otherwise leaves the old special-element image on the board forever.
        /// The normal Spine callbacks remain authoritative; this guarded timer only
        /// completes the same idempotent callback when the bridge did not.
        /// </summary>
        private System.Collections.IEnumerator InvokeCompletionFallback(
            TrackEntry entry,
            string animationName,
            Action<bool> onComplete)
        {
            float duration = 0.1f;
            if (TryGetAnimationDuration(animationName, out float animationDuration))
            {
                duration = Mathf.Max(duration, animationDuration);
            }

            float deadline = Time.time + duration + 0.05f;
            bool stayedOnTrack = true;
            while (Time.time < deadline)
            {
                if (entry == null
                    || skeletonAnimation == null
                    || skeletonAnimation.AnimationState.GetCurrent(0) != entry)
                {
                    stayedOnTrack = false;
                    break;
                }

                yield return null;
            }

            onComplete?.Invoke(stayedOnTrack);
        }
#endif

        private System.Collections.IEnumerator InvokeTimedEvent(
            TrackEntry entry,
            string eventName,
            float eventTime,
            Action<string> onEvent)
        {
            while (entry != null
                && skeletonAnimation != null
                && skeletonAnimation.AnimationState.GetCurrent(0) == entry
                && entry.TrackTime < eventTime)
            {
                yield return null;
            }

            if (entry != null
                && skeletonAnimation != null
                && skeletonAnimation.AnimationState.GetCurrent(0) == entry
                && entry.TrackTime >= eventTime
                && onEvent != null)
            {
                onEvent.Invoke(eventName);
            }
        }

        private System.Collections.IEnumerator InvokeTimedCallback(
            TrackEntry entry,
            float eventTime,
            Action<float> callback)
        {
            while (entry != null
                && skeletonAnimation != null
                && skeletonAnimation.AnimationState.GetCurrent(0) == entry
                && entry.TrackTime < eventTime)
            {
                yield return null;
            }

            if (entry != null
                && skeletonAnimation != null
                && skeletonAnimation.AnimationState.GetCurrent(0) == entry
                && entry.TrackTime >= eventTime)
            {
                callback?.Invoke(eventTime);
            }
        }

        public void SetSortingOrder(int sortingOrder)
        {
            this.sortingOrder = sortingOrder;
            hasSortingOrder = true;
            ApplySortingOrder();
        }

        private void ApplySortingOrder()
        {
            if (!hasSortingOrder)
            {
                return;
            }

            var renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].sortingOrder = sortingOrder;
                }
            }
        }

        public bool SetSkin(string skinName)
        {
            if (string.IsNullOrEmpty(skinName) || !EnsureSkeletonAnimation())
            {
                return false;
            }

            Skin skin = skeletonAnimation.Skeleton.Data.FindSkin(skinName);
            if (skin == null)
            {
                return false;
            }

            skeletonAnimation.Skeleton.SetSkin(skin);
            skeletonAnimation.Skeleton.SetSlotsToSetupPose();
            ApplyCurrentPose();
            return true;
        }

        public void ClearSlotAttachment(string slotName)
        {
            if (string.IsNullOrEmpty(slotName) || !EnsureSkeletonAnimation())
            {
                return;
            }

            ApplyCurrentPose();
            Slot slot = skeletonAnimation.Skeleton.FindSlot(slotName);
            if (slot == null)
            {
                return;
            }

            slot.Attachment = null;
            skeletonAnimation.Skeleton.UpdateWorldTransform();
        }

        public void SetHiddenSlots(params string[] slotNames)
        {
            hiddenSlotNames.Clear();
            if (slotNames != null)
            {
                for (int i = 0; i < slotNames.Length; i++)
                {
                    if (!string.IsNullOrEmpty(slotNames[i]))
                    {
                        hiddenSlotNames.Add(slotNames[i]);
                    }
                }
            }

            EnsureSlotFilterSubscription();
            ApplySlotVisibilityFilter(null);
        }

        public void SetVisibleSlotsOnly(params string[] slotNames)
        {
            visibleSlotNames.Clear();
            if (slotNames != null)
            {
                for (int i = 0; i < slotNames.Length; i++)
                {
                    if (!string.IsNullOrEmpty(slotNames[i]))
                    {
                        visibleSlotNames.Add(slotNames[i]);
                    }
                }
            }

            useVisibleSlotFilter = true;
            EnsureSlotFilterSubscription();
            ApplySlotVisibilityFilter(null);
        }

        public void ClearSlotVisibilityFilter()
        {
            hiddenSlotNames.Clear();
            visibleSlotNames.Clear();
            useVisibleSlotFilter = false;
        }

        private void EnsureSlotFilterSubscription()
        {
            if (!EnsureSkeletonAnimation() || slotFilterSubscribed)
            {
                return;
            }

            skeletonAnimation.UpdateComplete += ApplySlotVisibilityFilter;
            slotFilterSubscribed = true;
        }

        private void ApplySlotVisibilityFilter(ISkeletonAnimation _)
        {
            if (skeletonAnimation?.Skeleton == null)
            {
                return;
            }

            var slots = skeletonAnimation.Skeleton.Slots;
            for (int i = 0; i < slots.Count; i++)
            {
                Slot slot = slots.Items[i];
                string slotName = slot?.Data?.Name;
                if (slot == null
                    || (!hiddenSlotNames.Contains(slotName)
                        && (!useVisibleSlotFilter || visibleSlotNames.Contains(slotName))))
                {
                    continue;
                }

                slot.Attachment = null;
            }
        }

        public bool TryGetAnimationDuration(string animationName, out float duration)
        {
            duration = 0f;
            if (string.IsNullOrEmpty(animationName) || !EnsureSkeletonAnimation())
            {
                return false;
            }

            Spine.Animation animation = skeletonAnimation.Skeleton.Data.FindAnimation(animationName);
            if (animation == null)
            {
                return false;
            }

            duration = animation.Duration;
            return duration > 0f;
        }

        public void FitToSize(
            float width,
            float height,
            bool preserveAspect = false,
            MechanicSpineFitBoundsSource boundsSource = MechanicSpineFitBoundsSource.SetupPose)
        {
            if (!EnsureSkeletonAnimation())
            {
                return;
            }

            if (!TryGetBounds(boundsSource, out float skeletonWidth, out float skeletonHeight))
            {
                return;
            }

            if (skeletonWidth <= 0f || skeletonHeight <= 0f)
            {
                return;
            }

            if (preserveAspect)
            {
                float scale = Mathf.Min(width / skeletonWidth, height / skeletonHeight);
                transform.localScale = new Vector3(scale, scale, 1f);
                return;
            }

            transform.localScale = new Vector3(width / skeletonWidth, height / skeletonHeight, 1f);
        }

        /// <summary>
        /// Fits against the union of an animation's sampled bounds instead of
        /// only its setup/first pose. This is required for one-shot clips whose
        /// fragments expand after frame zero (for example the penguin landing
        /// death clip); Luna otherwise keeps the idle scale for the whole clip.
        /// </summary>
        public void FitAnimationToSize(
            string animationName,
            float width,
            float height,
            bool preserveAspect = false,
            int sampleCount = 16)
        {
            if (!EnsureSkeletonAnimation()
                || !TryGetAnimationBounds(animationName, sampleCount, out float animationWidth, out float animationHeight)
                || animationWidth <= 0f
                || animationHeight <= 0f)
            {
                return;
            }

            if (preserveAspect)
            {
                float scale = Mathf.Min(width / animationWidth, height / animationHeight);
                transform.localScale = new Vector3(scale, scale, 1f);
                return;
            }

            transform.localScale = new Vector3(width / animationWidth, height / animationHeight, 1f);
        }

        private bool TryGetAnimationBounds(
            string animationName,
            int sampleCount,
            out float width,
            out float height)
        {
            width = 0f;
            height = 0f;
            if (string.IsNullOrEmpty(animationName) || skeletonAnimation?.Skeleton?.Data == null)
            {
                return false;
            }

            Spine.Animation animation = skeletonAnimation.Skeleton.Data.FindAnimation(animationName);
            if (animation == null)
            {
                return false;
            }

            Skeleton measureSkeleton = new Skeleton(skeletonAnimation.Skeleton.Data);
            if (skeletonAnimation.Skeleton.Skin != null)
            {
                measureSkeleton.SetSkin(skeletonAnimation.Skeleton.Skin);
            }

            int samples = Mathf.Max(2, sampleCount);
            bool hasBounds = false;
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            for (int i = 0; i <= samples; i++)
            {
                float time = animation.Duration * i / samples;
                measureSkeleton.SetToSetupPose();
                animation.Apply(
                    measureSkeleton,
                    0f,
                    time,
                    false,
                    null,
                    1f,
                    MixBlend.Setup,
                    MixDirection.In);
                measureSkeleton.UpdateWorldTransform();

                float[] vertexBuffer = null;
                measureSkeleton.GetBounds(
                    out float poseX,
                    out float poseY,
                    out float poseWidth,
                    out float poseHeight,
                    ref vertexBuffer);
                if (poseWidth <= 0f || poseHeight <= 0f)
                {
                    continue;
                }

                hasBounds = true;
                minX = Mathf.Min(minX, poseX);
                minY = Mathf.Min(minY, poseY);
                maxX = Mathf.Max(maxX, poseX + poseWidth);
                maxY = Mathf.Max(maxY, poseY + poseHeight);
            }

            if (!hasBounds)
            {
                return false;
            }

            width = maxX - minX;
            height = maxY - minY;
            return width > 0f && height > 0f;
        }

        private bool TryGetBounds(MechanicSpineFitBoundsSource boundsSource, out float width, out float height)
        {
            if (boundsSource == MechanicSpineFitBoundsSource.CurrentPose)
            {
                return TryGetCurrentPoseBounds(out width, out height);
            }

            return TryGetSetupPoseBounds(out width, out height)
                || TryGetCurrentPoseBounds(out width, out height);
        }

        private bool TryGetCurrentPoseBounds(out float width, out float height)
        {
            width = 0f;
            height = 0f;
            ApplyCurrentPose();
            float[] vertexBuffer = null;
            skeletonAnimation.Skeleton.GetBounds(out _, out _, out width, out height, ref vertexBuffer);
            return width > 0f && height > 0f;
        }

        private bool TryGetSetupPoseBounds(out float width, out float height)
        {
            width = 0f;
            height = 0f;
            if (skeletonAnimation?.Skeleton?.Data == null)
            {
                return false;
            }

            Skeleton measureSkeleton = new Skeleton(skeletonAnimation.Skeleton.Data);
            if (skeletonAnimation.Skeleton.Skin != null)
            {
                measureSkeleton.SetSkin(skeletonAnimation.Skeleton.Skin);
            }

            measureSkeleton.SetBonesToSetupPose();
            measureSkeleton.SetSlotsToSetupPose();
            measureSkeleton.UpdateWorldTransform();

            float[] vertexBuffer = null;
            measureSkeleton.GetBounds(out _, out _, out width, out height, ref vertexBuffer);
            return width > 0f && height > 0f;
        }

        public bool TryGetBoneWorldPosition(string boneName, out Vector3 worldPosition)
        {
            worldPosition = transform.position;
            if (string.IsNullOrEmpty(boneName) || !EnsureSkeletonAnimation())
            {
                return false;
            }

            ApplyCurrentPose();
            Bone bone = skeletonAnimation.Skeleton.FindBone(boneName);
            if (bone == null)
            {
                return false;
            }

            worldPosition = transform.TransformPoint(new Vector3(bone.WorldX, bone.WorldY, 0f));
            return true;
        }

        public bool TryGetFirstExistingBoneWorldPosition(string[] boneNames, out Vector3 worldPosition)
        {
            worldPosition = transform.position;
            if (boneNames == null)
            {
                return false;
            }

            foreach (string boneName in boneNames)
            {
                if (TryGetBoneWorldPosition(boneName, out worldPosition))
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyCurrentPose()
        {
            if (!EnsureSkeletonAnimation())
            {
                return;
            }

            skeletonAnimation.AnimationState.Apply(skeletonAnimation.Skeleton);
            skeletonAnimation.Skeleton.UpdateWorldTransform();
        }

        private bool EnsureSkeletonAnimation()
        {
            if (skeletonAnimation == null)
            {
                skeletonAnimation = GetComponent<SkeletonAnimation>();
            }

            if (skeletonAnimation == null)
            {
                return false;
            }

            if (!skeletonAnimation.valid)
            {
                skeletonAnimation.Initialize(false);
                ApplySortingOrder();
            }

#if UNITY_LUNA
            if (lunaBlendModeFallbackEnabled)
            {
                ApplyLunaBlendModeFallback();
            }
#endif

            return skeletonAnimation.valid;
        }

        private void OnDestroy()
        {
            if (slotFilterSubscribed && skeletonAnimation != null)
            {
                skeletonAnimation.UpdateComplete -= ApplySlotVisibilityFilter;
            }
        }
    }
}
