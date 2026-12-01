using System;
using System.Collections;
using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	[RequireComponent(typeof(SkeletonAnimation))]
	public class MechanicSpinePlayer : MonoBehaviour
	{
		[SerializeField]
		private SkeletonAnimation skeletonAnimation;

		private int sortingOrder;

		private bool hasSortingOrder;

		private readonly HashSet<string> hiddenSlotNames = new HashSet<string>();

		private readonly HashSet<string> visibleSlotNames = new HashSet<string>();

		private bool useVisibleSlotFilter;

		private bool slotFilterSubscribed;

		private const int LunaIdleMeshUpdateInterval = 4;

		private static int lunaIdleMeshSequence;

		private int lunaIdleMeshFrameOffset;

		private int lunaForceFullMeshFrame = -1;

		private bool lunaThrottleIdleMesh;

		private bool lunaFreezeStaticIdle;

		private bool lunaBlendModeFallbackEnabled;

		private void Awake()
		{
			EnsureSkeletonAnimation();
			lunaIdleMeshFrameOffset = lunaIdleMeshSequence++ % 4;
		}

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
			if (!lunaBlendModeFallbackEnabled || skeletonAnimation == null || !skeletonAnimation.valid)
			{
				return;
			}
			Renderer meshRenderer = GetComponent<Renderer>();
			Material[] authoredMaterials = ((meshRenderer != null) ? meshRenderer.sharedMaterials : null);
			Material normalMaterial = null;
			SkeletonDataAsset dataAsset = skeletonAnimation.skeletonDataAsset;
			if (dataAsset?.atlasAssets != null)
			{
				for (int j = 0; j < dataAsset.atlasAssets.Length; j++)
				{
					if (dataAsset.atlasAssets[j]?.PrimaryMaterial != null)
					{
						normalMaterial = dataAsset.atlasAssets[j].PrimaryMaterial;
						break;
					}
				}
			}
			if (normalMaterial == null && authoredMaterials != null && authoredMaterials.Length != 0)
			{
				normalMaterial = authoredMaterials[0];
			}
			if (normalMaterial == null)
			{
				return;
			}
			if (authoredMaterials != null)
			{
				foreach (Material blendMaterial in authoredMaterials)
				{
					if (blendMaterial != null && blendMaterial != normalMaterial)
					{
						skeletonAnimation.CustomMaterialOverride[blendMaterial] = normalMaterial;
					}
				}
			}
			if (dataAsset?.blendModeMaterials != null)
			{
				AddBlendModeOverrides(dataAsset.blendModeMaterials.additiveMaterials, normalMaterial);
				AddBlendModeOverrides(dataAsset.blendModeMaterials.screenMaterials, normalMaterial);
				AddBlendModeOverrides(dataAsset.blendModeMaterials.multiplyMaterials, normalMaterial);
			}
		}

		private void AddBlendModeOverrides(IList<BlendModeMaterials.ReplacementMaterial> replacements, Material normalMaterial)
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
			if (!(skeletonAnimation == null) && skeletonAnimation.valid)
			{
				if (!lunaThrottleIdleMesh || Time.frameCount <= lunaForceFullMeshFrame + 1)
				{
					skeletonAnimation.UpdateMode = UpdateMode.FullUpdate;
				}
				else if (lunaFreezeStaticIdle)
				{
					skeletonAnimation.UpdateMode = UpdateMode.Nothing;
					skeletonAnimation.enabled = false;
					base.enabled = false;
				}
				else
				{
					bool updateMesh = (Time.frameCount + lunaIdleMeshFrameOffset) % 4 == 0;
					skeletonAnimation.UpdateMode = ((!updateMesh) ? UpdateMode.OnlyAnimationStatus : UpdateMode.FullUpdate);
				}
			}
		}

		private void SetLunaIdleMeshThrottling(bool enabled, string animationName = null)
		{
			base.enabled = true;
			if (skeletonAnimation != null)
			{
				skeletonAnimation.enabled = true;
			}
			lunaThrottleIdleMesh = enabled;
			lunaFreezeStaticIdle = false;
			if (enabled && skeletonAnimation?.Skeleton?.Data != null && !string.IsNullOrEmpty(animationName))
			{
				Spine.Animation animation = skeletonAnimation.Skeleton.Data.FindAnimation(animationName);
				lunaFreezeStaticIdle = animation != null && animation.Duration <= 0.0001f;
			}
			lunaForceFullMeshFrame = Time.frameCount;
			if (skeletonAnimation != null)
			{
				skeletonAnimation.UpdateMode = UpdateMode.FullUpdate;
			}
		}

		public void Play(string animationName, bool loop)
		{
			if (!string.IsNullOrEmpty(animationName) && EnsureSkeletonAnimation())
			{
				skeletonAnimation.AnimationState.SetAnimation(0, animationName, loop);
				SetLunaIdleMeshThrottling(loop, animationName);
				ApplyCurrentPose();
				ApplySortingOrder();
			}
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
			TrackEntry entry = skeletonAnimation.AnimationState.SetAnimation(0, animationName, false);
			SetLunaIdleMeshThrottling(false);
			ApplyCurrentPose();
			ApplySortingOrder();
			if (!string.IsNullOrEmpty(eventName) && onEvent != null)
			{
				MechanicSpineEventRelay.SubscribeOnce(entry, eventName, onEvent);
			}
			entry.Complete += delegate
			{
				InvokeOnce();
			};
			entry.Interrupt += delegate
			{
				InvokeOnce();
			};
			entry.End += delegate
			{
				InvokeOnce();
			};
			StartCoroutine(InvokeCompletionFallback(entry, animationName, delegate
			{
				InvokeOnce();
			}));
			void InvokeOnce()
			{
				if (!invoked)
				{
					invoked = true;
					onComplete?.Invoke();
				}
			}
		}

		public void PlayOnceWithEvents(string animationName, Action<string> onEvent, Action onComplete = null, string timedEventName = null, float timedEventTime = -1f, IReadOnlyList<float> callbackTimes = null, Action<float> onTimedCallback = null, Action<bool> onFinished = null, float mixDurationOverride = -1f)
		{
			if (string.IsNullOrEmpty(animationName) || !EnsureSkeletonAnimation())
			{
				onComplete?.Invoke();
				return;
			}
			bool invoked = false;
			TrackEntry entry = skeletonAnimation.AnimationState.SetAnimation(0, animationName, false);
			SetLunaIdleMeshThrottling(false);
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
					StartCoroutine(InvokeTimedCallback(entry, Mathf.Max(0f, callbackTimes[i]), onTimedCallback));
				}
			}
			if (onEvent != null)
			{
				MechanicSpineEventRelay.Subscribe(entry, onEvent);
			}
			entry.Complete += delegate
			{
				InvokeOnce(true);
			};
			entry.Interrupt += delegate
			{
				InvokeOnce(false);
			};
			entry.End += delegate
			{
				InvokeOnce(false);
			};
			StartCoroutine(InvokeCompletionFallback(entry, animationName, InvokeOnce));
			void InvokeOnce(bool completedNaturally)
			{
				if (!invoked)
				{
					invoked = true;
					onFinished?.Invoke(completedNaturally);
					onComplete?.Invoke();
				}
			}
		}

		private IEnumerator InvokeCompletionFallback(TrackEntry entry, string animationName, Action<bool> onComplete)
		{
			float duration = 0.1f;
			if (TryGetAnimationDuration(animationName, out var animationDuration))
			{
				duration = Mathf.Max(duration, animationDuration);
			}
			float deadline = Time.time + duration + 0.05f;
			bool stayedOnTrack = true;
			while (Time.time < deadline)
			{
				if (entry == null || skeletonAnimation == null || skeletonAnimation.AnimationState.GetCurrent(0) != entry)
				{
					stayedOnTrack = false;
					break;
				}
				yield return null;
			}
			onComplete?.Invoke(stayedOnTrack);
		}

		private IEnumerator InvokeTimedEvent(TrackEntry entry, string eventName, float eventTime, Action<string> onEvent)
		{
			while (entry != null && skeletonAnimation != null && skeletonAnimation.AnimationState.GetCurrent(0) == entry && entry.TrackTime < eventTime)
			{
				yield return null;
			}
			if (entry != null && skeletonAnimation != null && skeletonAnimation.AnimationState.GetCurrent(0) == entry && entry.TrackTime >= eventTime && onEvent != null)
			{
				onEvent(eventName);
			}
		}

		private IEnumerator InvokeTimedCallback(TrackEntry entry, float eventTime, Action<float> callback)
		{
			while (entry != null && skeletonAnimation != null && skeletonAnimation.AnimationState.GetCurrent(0) == entry && entry.TrackTime < eventTime)
			{
				yield return null;
			}
			if (entry != null && skeletonAnimation != null && skeletonAnimation.AnimationState.GetCurrent(0) == entry && entry.TrackTime >= eventTime)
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
			Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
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
			if (!string.IsNullOrEmpty(slotName) && EnsureSkeletonAnimation())
			{
				ApplyCurrentPose();
				Slot slot = skeletonAnimation.Skeleton.FindSlot(slotName);
				if (slot != null)
				{
					slot.Attachment = null;
					skeletonAnimation.Skeleton.UpdateWorldTransform();
				}
			}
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
			if (EnsureSkeletonAnimation() && !slotFilterSubscribed)
			{
				skeletonAnimation.UpdateComplete += ApplySlotVisibilityFilter;
				slotFilterSubscribed = true;
			}
		}

		private void ApplySlotVisibilityFilter(ISkeletonAnimation _)
		{
			if (skeletonAnimation?.Skeleton == null)
			{
				return;
			}
			ExposedList<Slot> slots = skeletonAnimation.Skeleton.Slots;
			for (int i = 0; i < slots.Count; i++)
			{
				Slot slot = slots.Items[i];
				string slotName = slot?.Data?.Name;
				if (slot != null && (hiddenSlotNames.Contains(slotName) || (useVisibleSlotFilter && !visibleSlotNames.Contains(slotName))))
				{
					slot.Attachment = null;
				}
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

		public void FitToSize(float width, float height, bool preserveAspect = false, MechanicSpineFitBoundsSource boundsSource = MechanicSpineFitBoundsSource.SetupPose)
		{
			if (EnsureSkeletonAnimation() && TryGetBounds(boundsSource, out var skeletonWidth, out var skeletonHeight) && !(skeletonWidth <= 0f) && !(skeletonHeight <= 0f))
			{
				if (preserveAspect)
				{
					float scale = Mathf.Min(width / skeletonWidth, height / skeletonHeight);
					base.transform.localScale = new Vector3(scale, scale, 1f);
				}
				else
				{
					base.transform.localScale = new Vector3(width / skeletonWidth, height / skeletonHeight, 1f);
				}
			}
		}

		public void FitAnimationToSize(string animationName, float width, float height, bool preserveAspect = false, int sampleCount = 16)
		{
			if (EnsureSkeletonAnimation() && TryGetAnimationBounds(animationName, sampleCount, out var animationWidth, out var animationHeight) && !(animationWidth <= 0f) && !(animationHeight <= 0f))
			{
				if (preserveAspect)
				{
					float scale = Mathf.Min(width / animationWidth, height / animationHeight);
					base.transform.localScale = new Vector3(scale, scale, 1f);
				}
				else
				{
					base.transform.localScale = new Vector3(width / animationWidth, height / animationHeight, 1f);
				}
			}
		}

		private bool TryGetAnimationBounds(string animationName, int sampleCount, out float width, out float height)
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
				float time = animation.Duration * (float)i / (float)samples;
				measureSkeleton.SetToSetupPose();
				animation.Apply(measureSkeleton, 0f, time, false, null, 1f, MixBlend.Setup, MixDirection.In);
				measureSkeleton.UpdateWorldTransform();
				float[] vertexBuffer = null;
				measureSkeleton.GetBounds(out var poseX, out var poseY, out var poseWidth, out var poseHeight, ref vertexBuffer);
				if (!(poseWidth <= 0f) && !(poseHeight <= 0f))
				{
					hasBounds = true;
					minX = Mathf.Min(minX, poseX);
					minY = Mathf.Min(minY, poseY);
					maxX = Mathf.Max(maxX, poseX + poseWidth);
					maxY = Mathf.Max(maxY, poseY + poseHeight);
				}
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
			return TryGetSetupPoseBounds(out width, out height) || TryGetCurrentPoseBounds(out width, out height);
		}

		private bool TryGetCurrentPoseBounds(out float width, out float height)
		{
			width = 0f;
			height = 0f;
			ApplyCurrentPose();
			float[] vertexBuffer = null;
			skeletonAnimation.Skeleton.GetBounds(out var _, out var _, out width, out height, ref vertexBuffer);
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
			measureSkeleton.GetBounds(out var _, out var _, out width, out height, ref vertexBuffer);
			return width > 0f && height > 0f;
		}

		public bool TryGetBoneWorldPosition(string boneName, out Vector3 worldPosition)
		{
			worldPosition = base.transform.position;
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
			worldPosition = base.transform.TransformPoint(new Vector3(bone.WorldX, bone.WorldY, 0f));
			return true;
		}

		public bool TryGetFirstExistingBoneWorldPosition(string[] boneNames, out Vector3 worldPosition)
		{
			worldPosition = base.transform.position;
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
			if (EnsureSkeletonAnimation())
			{
				skeletonAnimation.AnimationState.Apply(skeletonAnimation.Skeleton);
				skeletonAnimation.Skeleton.UpdateWorldTransform();
			}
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
			if (lunaBlendModeFallbackEnabled)
			{
				ApplyLunaBlendModeFallback();
			}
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
