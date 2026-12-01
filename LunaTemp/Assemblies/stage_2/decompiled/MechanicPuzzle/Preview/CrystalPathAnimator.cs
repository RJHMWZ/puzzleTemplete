using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public class CrystalPathAnimator : MonoBehaviour
	{
		private const float CutTweenDuration = 0.28f;

		private const float DestroyAfterDeathDelay = 1.2f;

		private const int FullWoodExtensionCount = 7;

		private const float PencilBaseDesignCellSize = 0.83f;

		private const float PencilBodyWidthScale = 1f;

		private const float PencilBodyLengthScale = 1f;

		private const float BlueCrystalBodyWidthScale = 1.1f;

		private const float BlueCrystalBodyLengthScale = 1f;

		private const int MaskScopeOrderStart = 101;

		private GameObject spinePrefab;

		private Sprite woodSprite;

		private GameObject pencilObject;

		private GameObject woodObject;

		private SpriteRenderer woodRenderer;

		private MechanicSpinePlayer basePlayer;

		private Transform maskTransform;

		private SpriteMask spriteMask;

		private Transform visualParent;

		private Tween woodMoveTween;

		private string idleAnimation;

		private string cutAnimation;

		private string woodChipAnimation;

		private string deathAnimation;

		private Action<string> onCutAnimationStarted;

		private Action<string> onCutAnimationCompleted;

		private bool loopIdle = true;

		private int direction;

		private int extensionCount = -1;

		private int maxExtensionCount = -1;

		private float cellSize;

		private float visualCellSize;

		private float cellSpacing;

		private float bodyWidthScale = 1f;

		private float bodyLengthScale = 1f;

		private Vector3 lastBasePosition;

		private Vector3 lastWoodPosition;

		private Vector3 lastWoodScale;

		private Quaternion lastWoodRotation = Quaternion.identity;

		private Vector3 basePlayerInitialLocalPosition;

		private Vector3 basePlayerInitialLocalScale = Vector3.one;

		private Quaternion maskInitialLocalRotation = Quaternion.identity;

		private Vector3 maskInitialLocalScale;

		private Vector3 woodInitialLocalPosition;

		private Vector3 woodInitialLocalScale;

		private bool initialized;

		private bool deathStarted;

		private bool deathPendingAfterWoodMove;

		private bool destroyCompleted;

		private int maskScopeOrder = 100;

		private readonly HashSet<int> occupiedColumns = new HashSet<int>();

		private readonly HashSet<int> blockingColumns = new HashSet<int>();

		private const float LunaPencilCrossAxisFillRatio = 0.9f;

		private GameObject pencilTipObject;

		private SpriteRenderer pencilTipRenderer;

		private Sprite lunaPencilBodySprite;

		private Sprite lunaPencilPointSprite;

		private float lunaWoodCount;

		private bool lunaPiecesReady;

		private bool lunaPencilSpriteMissingLogged;

		private bool basePlayerAnimationBusy;

		public int Direction => direction;

		public bool IsBlockingGravity => IsWoodMoveTweenActive() || basePlayerAnimationBusy || deathPendingAfterWoodMove;

		public bool DestroyCompleted => destroyCompleted || this == null;

		public void Configure(Transform parent, GameObject crystalSpinePrefab, Sprite wood, Sprite pencilBody, Sprite pencilPoint, MechanicResolvedVisual visual, IReadOnlyList<Vector2Int> cells, Func<int, int, Vector3> resolveCellPosition, float targetCellSize, float targetVisualCellSize, float targetCellSpacing, int pathVisualId, int blockType, Action<string> cutAnimationStarted = null, Action<string> cutAnimationCompleted = null)
		{
			if (parent == null || crystalSpinePrefab == null || cells == null || cells.Count == 0 || resolveCellPosition == null)
			{
				return;
			}
			visualParent = parent;
			spinePrefab = crystalSpinePrefab;
			woodSprite = wood;
			lunaPencilBodySprite = pencilBody;
			lunaPencilPointSprite = pencilPoint;
			List<int> previousColumns = new List<int>(occupiedColumns);
			List<int> newColumns = new List<int>();
			for (int i = 0; i < cells.Count; i++)
			{
				newColumns.Add(cells[i].x);
			}
			idleAnimation = visual.idleAnimation;
			cutAnimation = visual.clickAnimation;
			woodChipAnimation = visual.clickOverlayEffectAnimation;
			deathAnimation = visual.dieAnimation;
			onCutAnimationStarted = cutAnimationStarted;
			onCutAnimationCompleted = cutAnimationCompleted;
			loopIdle = visual.loopIdle;
			cellSize = targetCellSize;
			cellSpacing = targetCellSpacing;
			bool isBlueCrystal = blockType == 23;
			bodyWidthScale = Mathf.Max(0.01f, isBlueCrystal ? 1.1f : 1f);
			bodyLengthScale = Mathf.Max(0.01f, isBlueCrystal ? 1f : 1f);
			visualCellSize = targetCellSize + targetCellSpacing;
			direction = Mathf.Clamp((direction <= 0) ? 1 : direction, 1, 4);
			EnsurePencilObject();
			ConfigureSpriteMaskScope(pathVisualId);
			if (woodRenderer != null)
			{
				woodRenderer.sprite = lunaPencilBodySprite ?? woodSprite;
			}
			Vector2Int baseCell = cells[0];
			lastBasePosition = resolveCellPosition(baseCell.x, baseCell.y);
			pencilObject.transform.localPosition = lastBasePosition - basePlayerInitialLocalPosition + new Vector3(0f, 0f, -0.21f);
			basePlayer.SetSortingOrder(100);
			basePlayer.ClearSlotAttachment("wood");
			basePlayer.SetHiddenSlots("wood");
			ApplyPencilBaseScale(basePlayer, basePlayerInitialLocalScale);
			int newExtensionCount = Mathf.Max(0, cells.Count - 1);
			if (!initialized)
			{
				maxExtensionCount = newExtensionCount;
			}
			int removedExtensionCount = (initialized ? Mathf.Max(0, extensionCount - newExtensionCount) : 0);
			bool cutDetected = removedExtensionCount > 0;
			if (cutDetected)
			{
				for (int j = 0; j < previousColumns.Count; j++)
				{
					blockingColumns.Add(previousColumns[j]);
				}
				for (int k = 0; k < newColumns.Count; k++)
				{
					blockingColumns.Add(newColumns[k]);
				}
			}
			occupiedColumns.Clear();
			for (int l = 0; l < newColumns.Count; l++)
			{
				occupiedColumns.Add(newColumns[l]);
			}
			if (!basePlayerAnimationBusy && !string.IsNullOrEmpty(idleAnimation))
			{
				basePlayer.Play(idleAnimation, loopIdle);
				basePlayer.ClearSlotAttachment("wood");
				basePlayer.SetHiddenSlots("wood");
			}
			woodObject.SetActive(true);
			woodRenderer.sortingOrder = 98;
			EnsureLunaPieces();
			if (!lunaPiecesReady)
			{
				ResolveLunaWoodTransform(newExtensionCount, out var fallbackPosition, out var fallbackRotation, out var fallbackScale);
				if (!initialized)
				{
					woodObject.transform.localPosition = fallbackPosition;
					woodObject.transform.localRotation = fallbackRotation;
					woodObject.transform.localScale = fallbackScale;
				}
				else if (cutDetected)
				{
					PlayCutAnimation(fallbackPosition, fallbackRotation, fallbackScale, removedExtensionCount, newExtensionCount <= 0, newExtensionCount);
				}
				else if (IsWoodMoveTweenActive())
				{
					woodObject.transform.localRotation = fallbackRotation;
					woodObject.transform.localScale = fallbackScale;
				}
				else
				{
					if (newExtensionCount <= 0)
					{
						woodObject.SetActive(false);
						extensionCount = newExtensionCount;
						initialized = true;
						return;
					}
					ApplyWoodTransform(fallbackPosition, fallbackRotation, fallbackScale);
				}
				extensionCount = newExtensionCount;
				initialized = true;
				return;
			}
			if (!initialized)
			{
				ApplyLunaWood(newExtensionCount);
			}
			else if (cutDetected)
			{
				PlayCutAnimation(Vector3.zero, Quaternion.identity, Vector3.one, removedExtensionCount, newExtensionCount <= 0, newExtensionCount);
			}
			else if (!IsWoodMoveTweenActive())
			{
				if (newExtensionCount <= 0)
				{
					ApplyLunaWood(0f);
					extensionCount = newExtensionCount;
					initialized = true;
					return;
				}
				ApplyLunaWood(newExtensionCount);
			}
			extensionCount = newExtensionCount;
			initialized = true;
		}

		public void SetDirection(int value)
		{
			direction = Mathf.Clamp(value, 1, 4);
		}

		public bool IsBlockingGravityForColumns(HashSet<int> columns)
		{
			if (!IsBlockingGravity || columns == null || columns.Count == 0)
			{
				return false;
			}
			foreach (int column in blockingColumns)
			{
				if (columns.Contains(column))
				{
					return true;
				}
			}
			foreach (int column2 in occupiedColumns)
			{
				if (columns.Contains(column2))
				{
					return true;
				}
			}
			return false;
		}

		public void PlayDeathAndDestroy()
		{
			if (deathStarted)
			{
				return;
			}
			if (IsWoodMoveTweenActive())
			{
				deathPendingAfterWoodMove = true;
				return;
			}
			bool hasActivePathVisual = (woodObject != null && woodObject.activeSelf) || (pencilTipObject != null && pencilTipObject.activeSelf);
			if (initialized && extensionCount > 0 && hasActivePathVisual)
			{
				deathPendingAfterWoodMove = true;
				foreach (int column in occupiedColumns)
				{
					blockingColumns.Add(column);
				}
				if (lunaPiecesReady)
				{
					PlayCutAnimation(Vector3.zero, Quaternion.identity, Vector3.one, extensionCount, true);
				}
				else
				{
					ResolveLunaWoodTransform(0, out var fallbackPosition, out var fallbackRotation, out var fallbackScale);
					PlayCutAnimation(fallbackPosition, fallbackRotation, fallbackScale, extensionCount, true);
				}
				extensionCount = 0;
			}
			else
			{
				StartDeathAndDestroy();
			}
		}

		private void StartDeathAndDestroy()
		{
			if (deathStarted)
			{
				return;
			}
			deathStarted = true;
			deathPendingAfterWoodMove = false;
			KillWoodTweens();
			if (woodObject != null)
			{
				woodObject.SetActive(false);
			}
			if (pencilTipObject != null)
			{
				pencilTipObject.SetActive(false);
			}
			if (basePlayer != null && !string.IsNullOrEmpty(deathAnimation))
			{
				basePlayer.PlayOnce(deathAnimation, delegate
				{
					if (this != null)
					{
						destroyCompleted = true;
						base.gameObject.SetActive(false);
						UnityEngine.Object.Destroy(base.gameObject);
					}
				});
				float safetyDelay = 1.2f;
				if (basePlayer.TryGetAnimationDuration(deathAnimation, out var deathDuration))
				{
					safetyDelay = Mathf.Max(safetyDelay, deathDuration + 0.1f);
				}
				StartCoroutine(ForceDestroyAfterDelay(safetyDelay));
				basePlayer.ClearSlotAttachment("wood");
				basePlayer.SetHiddenSlots("wood");
			}
			else
			{
				destroyCompleted = true;
				base.gameObject.SetActive(false);
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}

		private IEnumerator ForceDestroyAfterDelay(float delay)
		{
			float elapsed = 0f;
			while (this != null && elapsed < delay)
			{
				elapsed += Time.unscaledDeltaTime;
				yield return null;
			}
			if (this != null)
			{
				destroyCompleted = true;
				base.gameObject.SetActive(false);
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}

		private void PlayCutAnimation(Vector3 targetPosition, Quaternion targetRotation, Vector3 targetScale, int removedCellCount, bool hideWhenComplete, int targetExtensionCount = -1)
		{
			float cutDuration = ResolveCutDurationPerCell();
			if (!string.IsNullOrEmpty(cutAnimation))
			{
				onCutAnimationStarted?.Invoke(cutAnimation);
				basePlayerAnimationBusy = true;
				basePlayer.PlayOnceWithEvents(cutAnimation, null, delegate
				{
					basePlayerAnimationBusy = false;
					if (basePlayer != null && !deathStarted && !string.IsNullOrEmpty(idleAnimation))
					{
						basePlayer.Play(idleAnimation, loopIdle);
						basePlayer.ClearSlotAttachment("wood");
						basePlayer.SetHiddenSlots("wood");
					}
				}, null, -1f, null, null, delegate(bool completedNaturally)
				{
					if (completedNaturally)
					{
						onCutAnimationCompleted?.Invoke(cutAnimation);
					}
				});
				basePlayer.ClearSlotAttachment("wood");
				basePlayer.SetHiddenSlots("wood");
			}
			PlayWoodChipEffect();
			KillWoodTweens();
			if (lunaPiecesReady)
			{
				int targetCount = ((targetExtensionCount >= 0) ? targetExtensionCount : Mathf.Max(0, extensionCount - removedCellCount));
				float fromCount = lunaWoodCount;
				woodMoveTween = DOTween.To(() => fromCount, delegate(float value)
				{
					ApplyLunaWood(value);
				}, targetCount, cutDuration).SetEase(Ease.Linear).OnComplete(delegate
				{
					woodMoveTween = null;
					if (hideWhenComplete)
					{
						ApplyLunaWood(0f);
					}
					blockingColumns.Clear();
					if (deathPendingAfterWoodMove)
					{
						StartDeathAndDestroy();
					}
				});
				return;
			}
			woodObject.transform.localRotation = targetRotation;
			woodMoveTween = woodObject.transform.DOLocalMove(targetPosition, cutDuration).SetEase(Ease.Linear).OnComplete(delegate
			{
				woodMoveTween = null;
				if (hideWhenComplete && woodObject != null)
				{
					woodObject.SetActive(false);
				}
				blockingColumns.Clear();
				if (deathPendingAfterWoodMove)
				{
					StartDeathAndDestroy();
				}
			});
		}

		private float ResolveCutDurationPerCell()
		{
			if (basePlayer != null && basePlayer.TryGetAnimationDuration(woodChipAnimation, out var chipDuration))
			{
				return Mathf.Max(0.05f, chipDuration);
			}
			if (basePlayer != null && basePlayer.TryGetAnimationDuration(cutAnimation, out var cutDuration))
			{
				return Mathf.Max(0.05f, cutDuration);
			}
			return 0.28f;
		}

		private void PlayWoodChipEffect()
		{
			if (spinePrefab == null || visualParent == null || string.IsNullOrEmpty(woodChipAnimation))
			{
				return;
			}
			GameObject effectObject = UnityEngine.Object.Instantiate(spinePrefab, visualParent, false);
			effectObject.name = $"MechanicCrystalWoodChip_{GetInstanceID()}";
			Transform effectMask = FindChildByName(effectObject.transform, "Mask");
			if (effectMask != null)
			{
				effectMask.gameObject.SetActive(false);
			}
			MechanicSpinePlayer player = effectObject.GetComponentInChildren<MechanicSpinePlayer>(true);
			if (player == null)
			{
				UnityEngine.Object.Destroy(effectObject);
				return;
			}
			effectObject.transform.localPosition = lastBasePosition - player.transform.localPosition + new Vector3(0f, 0f, -0.245f);
			player.SetSortingOrder(400);
			player.ClearSlotAttachment("wood");
			player.SetHiddenSlots("wood");
			ApplyPencilBaseScale(player, player.transform.localScale);
			player.PlayOnce(woodChipAnimation, delegate
			{
				if (effectObject != null)
				{
					UnityEngine.Object.Destroy(effectObject);
				}
			});
		}

		private void ResolveWoodTransform(int currentExtensionCount, out Vector3 position, out Quaternion rotation, out Vector3 scale)
		{
			int count = Mathf.Max(0, currentExtensionCount);
			int eatenCount = Mathf.Max(0, maxExtensionCount - count);
			float pitch = cellSize + cellSpacing;
			float maskScaleY = ((maskTransform != null) ? Mathf.Max(0.001f, maskTransform.localScale.y) : 1f);
			position = woodInitialLocalPosition - Vector3.up * ((float)eatenCount * pitch / maskScaleY);
			rotation = Quaternion.identity;
			scale = new Vector3(woodInitialLocalScale.x * bodyWidthScale, woodInitialLocalScale.y * bodyLengthScale, woodInitialLocalScale.z);
		}

		private bool IsWoodMoveTweenActive()
		{
			return woodMoveTween != null && woodMoveTween.IsActive() && woodMoveTween.IsPlaying();
		}

		private void ApplyWoodTransform(Vector3 position, Quaternion rotation, Vector3 scale)
		{
			KillWoodTweens();
			woodObject.transform.localPosition = position;
			woodObject.transform.localRotation = rotation;
			woodObject.transform.localScale = scale;
		}

		private void EnsurePencilObject()
		{
			if (!(pencilObject != null))
			{
				pencilObject = UnityEngine.Object.Instantiate(spinePrefab, base.transform, false);
				pencilObject.name = "CrystalPencil";
				basePlayer = pencilObject.GetComponentInChildren<MechanicSpinePlayer>(true);
				if (basePlayer == null)
				{
					basePlayer = pencilObject.AddComponent<MechanicSpinePlayer>();
				}
				basePlayerInitialLocalPosition = basePlayer.transform.localPosition;
				basePlayerInitialLocalScale = basePlayer.transform.localScale;
				maskTransform = FindChildByName(pencilObject.transform, "Mask");
				spriteMask = ((maskTransform != null) ? maskTransform.GetComponent<SpriteMask>() : null);
				if (maskTransform != null)
				{
					maskInitialLocalRotation = maskTransform.localRotation;
					maskInitialLocalScale = maskTransform.localScale;
				}
				Transform importedWood = FindChildByName(pencilObject.transform, "wood");
				if (importedWood != null)
				{
					importedWood.gameObject.SetActive(false);
				}
				if (maskTransform != null)
				{
					maskTransform.gameObject.SetActive(false);
				}
				woodObject = new GameObject("LunaPencilWood");
				woodObject.transform.SetParent(pencilObject.transform, false);
				woodRenderer = woodObject.AddComponent<SpriteRenderer>();
				woodRenderer.maskInteraction = SpriteMaskInteraction.None;
				woodInitialLocalPosition = Vector3.zero;
				woodInitialLocalScale = Vector3.one;
				pencilTipObject = new GameObject("LunaPencilTip");
				pencilTipObject.transform.SetParent(pencilObject.transform, false);
				pencilTipRenderer = pencilTipObject.AddComponent<SpriteRenderer>();
				pencilTipRenderer.maskInteraction = SpriteMaskInteraction.None;
			}
		}

		private void ConfigureSpriteMaskScope(int pathVisualId)
		{
		}

		private void ResolveLunaWoodTransform(int currentExtensionCount, out Vector3 position, out Quaternion rotation, out Vector3 scale)
		{
			int count = Mathf.Max(0, currentExtensionCount);
			float pitch = cellSize + cellSpacing;
			float crossAxisCellSize = visualCellSize * 0.9f * bodyWidthScale;
			float length = ((count > 0) ? ((visualCellSize + (float)Mathf.Max(0, count - 1) * pitch) * bodyLengthScale) : 0f);
			Vector3 directionVector = GetDirectionVector(direction);
			position = basePlayerInitialLocalPosition + directionVector * (pitch * (float)(count + 1) * 0.5f * bodyLengthScale);
			rotation = Quaternion.identity;
			Vector2 spriteSize = ((woodRenderer != null && woodRenderer.sprite != null) ? ((Vector2)woodRenderer.sprite.bounds.size) : Vector2.one);
			float spriteWidth = ((spriteSize.x > Mathf.Epsilon) ? spriteSize.x : 1f);
			float spriteHeight = ((spriteSize.y > Mathf.Epsilon) ? spriteSize.y : 1f);
			bool horizontal = direction == 2 || direction == 4;
			scale = (horizontal ? new Vector3(length / spriteWidth, crossAxisCellSize / spriteHeight, 1f) : new Vector3(crossAxisCellSize / spriteWidth, length / spriteHeight, 1f));
		}

		private void EnsureLunaPieces()
		{
			if (woodRenderer == null)
			{
				return;
			}
			if (lunaPiecesReady && woodRenderer.sprite == lunaPencilBodySprite && (pencilTipRenderer == null || pencilTipRenderer.sprite == lunaPencilPointSprite))
			{
				woodRenderer.sprite = lunaPencilBodySprite;
				woodRenderer.maskInteraction = SpriteMaskInteraction.None;
				woodRenderer.sortingOrder = 98;
				if (pencilTipRenderer != null)
				{
					pencilTipRenderer.sprite = lunaPencilPointSprite;
					pencilTipRenderer.sortingOrder = 99;
				}
				return;
			}
			lunaPiecesReady = false;
			if (lunaPencilBodySprite == null || lunaPencilPointSprite == null)
			{
				if (!lunaPencilSpriteMissingLogged)
				{
					lunaPencilSpriteMissingLogged = true;
					Debug.LogWarning($"[CrystalPathAnimator] Serialized Luna pencil pieces missing for direction {direction}; falling back to the complete pencil sprite.");
				}
				woodRenderer.sprite = woodSprite;
				if (pencilTipRenderer != null)
				{
					pencilTipRenderer.sprite = null;
				}
				return;
			}
			woodRenderer.sprite = lunaPencilBodySprite;
			woodRenderer.maskInteraction = SpriteMaskInteraction.None;
			woodRenderer.sortingOrder = 98;
			if (pencilTipRenderer != null)
			{
				pencilTipRenderer.sprite = lunaPencilPointSprite;
				pencilTipRenderer.maskInteraction = SpriteMaskInteraction.None;
				pencilTipRenderer.sortingOrder = 99;
			}
			lunaPiecesReady = true;
		}

		private void ApplyLunaWood(float count)
		{
			lunaWoodCount = Mathf.Max(0f, count);
			if (woodObject == null || woodRenderer == null || !lunaPiecesReady)
			{
				return;
			}
			Sprite bodySprite = woodRenderer.sprite;
			if (bodySprite == null)
			{
				return;
			}
			if (lunaWoodCount <= 0.01f)
			{
				woodObject.SetActive(false);
				if (pencilTipObject != null)
				{
					pencilTipObject.SetActive(false);
				}
				return;
			}
			if (pencilTipObject != null)
			{
				pencilTipObject.SetActive(pencilTipRenderer != null && pencilTipRenderer.sprite != null);
			}
			float pitch = cellSize + cellSpacing;
			float crossAxisCellSize = visualCellSize * 0.9f * bodyWidthScale;
			float bodyCount = Mathf.Max(0f, lunaWoodCount - 1f);
			float terminalJoinOverlap = ((bodyCount > 0.001f) ? Mathf.Max(0f, visualCellSize - crossAxisCellSize) : 0f);
			float length = (bodyCount * pitch + terminalJoinOverlap) * bodyLengthScale;
			float spanStart = (pitch - visualCellSize * 0.5f) * bodyLengthScale;
			Vector3 directionVector = GetDirectionVector(direction);
			Bounds spriteBounds = bodySprite.bounds;
			bool horizontal = direction == 2 || direction == 4;
			float thickness = crossAxisCellSize;
			Vector3 fullScale = (horizontal ? new Vector3(length / Mathf.Max(0.001f, spriteBounds.size.x), thickness / Mathf.Max(0.001f, spriteBounds.size.y), 1f) : new Vector3(thickness / Mathf.Max(0.001f, spriteBounds.size.x), length / Mathf.Max(0.001f, spriteBounds.size.y), 1f));
			Vector3 center = basePlayerInitialLocalPosition + directionVector * (spanStart + length * 0.5f);
			woodObject.SetActive(length > 0.001f);
			if (length > 0.001f)
			{
				woodObject.transform.localPosition = center;
				woodObject.transform.localRotation = Quaternion.identity;
				woodObject.transform.localScale = fullScale;
			}
			if (pencilTipObject != null && pencilTipRenderer != null && pencilTipRenderer.sprite != null)
			{
				Bounds tipBounds = pencilTipRenderer.sprite.bounds;
				float tipSize = crossAxisCellSize;
				pencilTipObject.transform.localPosition = basePlayerInitialLocalPosition + directionVector * ((pitch * lunaWoodCount + terminalJoinOverlap * 0.5f) * bodyLengthScale) + new Vector3(0f, 0f, -0.02f);
				pencilTipObject.transform.localRotation = Quaternion.identity;
				float tipScale = tipSize / Mathf.Max(0.001f, Mathf.Max(tipBounds.size.x, tipBounds.size.y));
				pencilTipObject.transform.localScale = (horizontal ? new Vector3(tipScale * bodyLengthScale, tipScale, 1f) : new Vector3(tipScale, tipScale * bodyLengthScale, 1f));
			}
		}

		private void ReleaseLunaPieceSprites()
		{
			lunaPencilBodySprite = null;
			lunaPencilPointSprite = null;
			lunaPiecesReady = false;
		}

		private void ApplyPencilBaseScale(MechanicSpinePlayer player, Vector3 initialScale)
		{
			if (!(player == null))
			{
				float scale = visualCellSize / 0.83f;
				player.transform.localScale = new Vector3(initialScale.x * scale, initialScale.y * scale, initialScale.z);
			}
		}

		private void ApplyMaskGeometry(int currentExtensionCount)
		{
			if (!(maskTransform == null) && !(spriteMask == null) && !(spriteMask.sprite == null))
			{
				int visualCount = Mathf.Max(1, (maxExtensionCount > 0) ? maxExtensionCount : currentExtensionCount);
				float pitch = cellSize + cellSpacing;
				float length = visualCellSize + (float)Mathf.Max(0, visualCount - 1) * pitch;
				Vector3 directionVector = GetDirectionVector(direction);
				maskTransform.localRotation = maskInitialLocalRotation * Quaternion.Euler(0f, 0f, GetWoodRotationZ(direction));
				Vector2 maskSize = spriteMask.sprite.bounds.size;
				float widthScale = ((maskSize.x > 0f) ? (visualCellSize / maskSize.x) : maskInitialLocalScale.x) * bodyWidthScale;
				float heightScale = ((maskSize.y > 0f) ? (length / maskSize.y) : maskInitialLocalScale.y) * bodyLengthScale;
				maskTransform.localScale = new Vector3(widthScale, heightScale, maskInitialLocalScale.z);
				Vector3 targetWoodCenter = basePlayerInitialLocalPosition + directionVector * ((pitch * (float)(visualCount + 1) * 0.5f - visualCellSize * 0.08f) * bodyLengthScale);
				Vector3 scaledWoodOffset = Vector3.Scale(maskTransform.localScale, woodInitialLocalPosition);
				maskTransform.localPosition = targetWoodCenter - maskTransform.localRotation * scaledWoodOffset;
			}
		}

		private static Transform FindChildByName(Transform root, string childName)
		{
			if (root == null || string.IsNullOrEmpty(childName))
			{
				return null;
			}
			if (root.name == childName)
			{
				return root;
			}
			for (int i = 0; i < root.childCount; i++)
			{
				Transform found = FindChildByName(root.GetChild(i), childName);
				if (found != null)
				{
					return found;
				}
			}
			return null;
		}

		private static float GetWoodRotationZ(int activeDirection)
		{
			switch (activeDirection)
			{
			case 2:
				return -90f;
			case 3:
				return 180f;
			case 4:
				return 90f;
			default:
				return 0f;
			}
		}

		private static Vector3 GetDirectionVector(int activeDirection)
		{
			switch (activeDirection)
			{
			case 1:
				return Vector3.up;
			case 2:
				return Vector3.right;
			case 3:
				return Vector3.down;
			case 4:
				return Vector3.left;
			default:
				return Vector3.right;
			}
		}

		private void KillWoodTweens()
		{
			woodMoveTween?.Kill();
			woodMoveTween = null;
		}

		private void OnDestroy()
		{
			destroyCompleted = true;
			KillWoodTweens();
			ReleaseLunaPieceSprites();
		}
	}
}
