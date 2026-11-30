// The editor needs to render exactly the same explicit pencil pieces as the
// Luna/WebGL export.  The authored SpriteMask prefab has a fixed seven-cell
// strip and cannot render adjacent paths independently.
#if UNITY_EDITOR && !UNITY_LUNA
#define UNITY_LUNA
#endif

using System;
using System.Collections.Generic;
using BlockPuzzle.Views;
using DG.Tweening;
using MechanicPuzzle.Shared;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    public class CrystalPathAnimator : MonoBehaviour
    {
        private const float CutTweenDuration = 0.28f;
        private const float DestroyAfterDeathDelay = 1.2f;
        private const int FullWoodExtensionCount = 7;
        private const float PencilBaseDesignCellSize = 0.83f;
        // Body size controls are separate from the Spine base. Keep the default
        // at 1 so existing pencil and blue crystal visuals do not change.
        private const float PencilBodyWidthScale = 1f;
        private const float PencilBodyLengthScale = 1f;
        private const float BlueCrystalBodyWidthScale = 1.1f;
        private const float BlueCrystalBodyLengthScale = 1f;
        // The authored pencil prefab contains a SpriteMask.  Its default range
        // is shared by every instantiated pencil, so neighbouring paths can
        // accidentally hide each other's wood sprites.  Reserve a small range
        // above the mechanic base layer and give every runtime path one order.
        private const int MaskScopeOrderStart = GameplaySortingOrders.MechanicBase + 1;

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
        private int maskScopeOrder = GameplaySortingOrders.MechanicBase;
        private readonly HashSet<int> occupiedColumns = new HashSet<int>();
        private readonly HashSet<int> blockingColumns = new HashSet<int>();
#if UNITY_LUNA
        // Only the cross-axis thickness is inset.  The path axis must retain
        // its full cell pitch, otherwise a horizontal/vertical crystal stops
        // short of the board grid lines.
        private const float LunaPencilCrossAxisFillRatio = 0.90f;
        private GameObject pencilTipObject;
        private SpriteRenderer pencilTipRenderer;
        private Sprite lunaPencilBodySprite;
        private Sprite lunaPencilPointSprite;
        private float lunaWoodCount;
        private bool lunaPiecesReady;
        private bool lunaPencilSpriteMissingLogged;
#endif

        public int Direction => direction;
        public bool IsBlockingGravity => IsWoodMoveTweenActive() || basePlayerAnimationBusy || deathPendingAfterWoodMove;
        public bool DestroyCompleted => destroyCompleted || this == null;

        public void Configure(
            Transform parent,
            GameObject crystalSpinePrefab,
            Sprite wood,
            Sprite pencilBody,
            Sprite pencilPoint,
            MechanicResolvedVisual visual,
            IReadOnlyList<Vector2Int> cells,
            Func<int, int, Vector3> resolveCellPosition,
            float targetCellSize,
            float targetVisualCellSize,
            float targetCellSpacing,
            int pathVisualId,
            int blockType,
            Action<string> cutAnimationStarted = null,
            Action<string> cutAnimationCompleted = null)
        {
            if (parent == null || crystalSpinePrefab == null || cells == null || cells.Count == 0 || resolveCellPosition == null)
            {
                return;
            }

            visualParent = parent;
            spinePrefab = crystalSpinePrefab;
            woodSprite = wood;
#if UNITY_LUNA
            lunaPencilBodySprite = pencilBody;
            lunaPencilPointSprite = pencilPoint;
#endif
            var previousColumns = new List<int>(occupiedColumns);
            var newColumns = new List<int>();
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
            bool isBlueCrystal = blockType == MechanicBlockTypes.CrystalBlue;
            bodyWidthScale = Mathf.Max(0.01f, isBlueCrystal ? BlueCrystalBodyWidthScale : PencilBodyWidthScale);
            bodyLengthScale = Mathf.Max(0.01f, isBlueCrystal ? BlueCrystalBodyLengthScale : PencilBodyLengthScale);
#if UNITY_LUNA
            // The Luna path is rendered as separate SpriteRenderers (base,
            // shaft and terminal point), so a normal 0.9-cell fit leaves the
            // board spacing exposed between the Spine device and the first
            // crystal segment.  Use one full pitch for the special element;
            // adjacent pieces then meet at the same edge as the client.
            visualCellSize = targetCellSize + targetCellSpacing;
#else
            visualCellSize = targetVisualCellSize;
#endif
            direction = Mathf.Clamp(direction > 0 ? direction : 1, 1, 4);

            EnsurePencilObject();
            ConfigureSpriteMaskScope(pathVisualId);
            if (woodRenderer != null)
            {
#if UNITY_LUNA
                // Luna uses pre-cropped, serialized assets. Runtime Sprite.Create
                // does not produce a dependable renderable asset in the exporter.
                woodRenderer.sprite = lunaPencilBodySprite ?? woodSprite;
#else
                woodRenderer.sprite = woodSprite;
#endif
            }

            Vector2Int baseCell = cells[0];
            lastBasePosition = resolveCellPosition(baseCell.x, baseCell.y);
            pencilObject.transform.localPosition = lastBasePosition - basePlayerInitialLocalPosition + new Vector3(0f, 0f, -0.21f);
            basePlayer.SetSortingOrder(GameplaySortingOrders.MechanicBase);
            basePlayer.ClearSlotAttachment("wood");
#if UNITY_LUNA
            // The Spine setup pose contains its own rectangular wood attachment.
            // Luna can restore that attachment after SetAnimation, which makes
            // the WebGL pencil look like a cylinder even though the authored
            // pointed SpriteRenderer is present. Keep the Spine slot hidden;
            // the direct wood sprite below is the only Luna pencil shaft.
            basePlayer.SetHiddenSlots("wood");
#endif
            ApplyPencilBaseScale(basePlayer, basePlayerInitialLocalScale);

            int newExtensionCount = Mathf.Max(0, cells.Count - 1);
            if (!initialized)
            {
#if UNITY_LUNA
                // Luna currently renders SpriteMask children without Unity's mask
                // clipping.  Do not keep the client's seven-cell hidden wood strip
                // in that environment: size the fallback visual to the actual path.
                maxExtensionCount = newExtensionCount;
#else
                maxExtensionCount = Mathf.Max(FullWoodExtensionCount, newExtensionCount);
#endif
            }

            int removedExtensionCount = initialized ? Mathf.Max(0, extensionCount - newExtensionCount) : 0;
            bool cutDetected = removedExtensionCount > 0;
            if (cutDetected)
            {
                for (int i = 0; i < previousColumns.Count; i++)
                {
                    blockingColumns.Add(previousColumns[i]);
                }

                for (int i = 0; i < newColumns.Count; i++)
                {
                    blockingColumns.Add(newColumns[i]);
                }
            }

            occupiedColumns.Clear();
            for (int i = 0; i < newColumns.Count; i++)
            {
                occupiedColumns.Add(newColumns[i]);
            }

            if (!basePlayerAnimationBusy && !string.IsNullOrEmpty(idleAnimation))
            {
                basePlayer.Play(idleAnimation, loopIdle);
                basePlayer.ClearSlotAttachment("wood");
#if UNITY_LUNA
                basePlayer.SetHiddenSlots("wood");
#endif
            }

            woodObject.SetActive(true);
#if UNITY_LUNA
            // The client retracts the wood through a SpriteMask behind the
            // pencil base. Luna does not reproduce that mask reliably, so keep
            // both static pieces behind the Spine base: the base itself acts as
            // the exit occluder while ApplyLunaWood moves them inward.
            woodRenderer.sortingOrder = GameplaySortingOrders.MechanicBase - 2;
            // Luna cannot reproduce the client's SpriteMask path reliably.
            // Rebuild the same visual from two crops of the authored complete
            // pencil: a straight shaft and a one-cell terminal point.
            EnsureLunaPieces();
            if (!lunaPiecesReady)
            {
                // Fallback when the direction sprite is missing from the Luna
                // export: keep the round-2 full-strip transform logic.
                ResolveLunaWoodTransform(newExtensionCount, out Vector3 fallbackPosition, out Quaternion fallbackRotation, out Vector3 fallbackScale);
                if (!initialized)
                {
                    woodObject.transform.localPosition = fallbackPosition;
                    woodObject.transform.localRotation = fallbackRotation;
                    woodObject.transform.localScale = fallbackScale;
                }
                else if (cutDetected)
                {
                    PlayCutAnimation(
                        fallbackPosition,
                        fallbackRotation,
                        fallbackScale,
                        removedExtensionCount,
                        newExtensionCount <= 0,
                        newExtensionCount);
                }
                else if (IsWoodMoveTweenActive())
                {
                    woodObject.transform.localRotation = fallbackRotation;
                    woodObject.transform.localScale = fallbackScale;
                }
                else if (newExtensionCount <= 0)
                {
                    woodObject.SetActive(false);
                    extensionCount = newExtensionCount;
                    initialized = true;
                    return;
                }
                else
                {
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
                PlayCutAnimation(
                    Vector3.zero,
                    Quaternion.identity,
                    Vector3.one,
                    removedExtensionCount,
                    newExtensionCount <= 0,
                    newExtensionCount);
            }
            else if (IsWoodMoveTweenActive())
            {
                // The count-driver tween owns the piece transforms this frame.
            }
            else if (newExtensionCount <= 0)
            {
                ApplyLunaWood(0f);
                extensionCount = newExtensionCount;
                initialized = true;
                return;
            }
            else
            {
                ApplyLunaWood(newExtensionCount);
            }

            extensionCount = newExtensionCount;
            initialized = true;
            return;
#else
            woodRenderer.sortingOrder = maskScopeOrder;
            Vector3 woodPosition;
            Quaternion woodRotation;
            Vector3 woodScale;
            ApplyMaskGeometry(newExtensionCount);
            ResolveWoodTransform(newExtensionCount, out woodPosition, out woodRotation, out woodScale);
            if (!initialized)
            {
                woodObject.transform.localPosition = woodPosition;
                woodObject.transform.localRotation = woodRotation;
                woodObject.transform.localScale = woodScale;
            }
            else if (cutDetected)
            {
                PlayCutAnimation(woodPosition, woodRotation, woodScale, removedExtensionCount, newExtensionCount <= 0);
            }
            else if (IsWoodMoveTweenActive())
            {
                woodObject.transform.localRotation = woodRotation;
                woodObject.transform.localScale = woodScale;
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

                ApplyWoodTransform(woodPosition, woodRotation, woodScale);
            }

            extensionCount = newExtensionCount;
            lastWoodPosition = woodPosition;
            lastWoodRotation = woodRotation;
            lastWoodScale = woodScale;
            initialized = true;
#endif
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

            foreach (int column in occupiedColumns)
            {
                if (columns.Contains(column))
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

            bool hasActivePathVisual = woodObject != null && woodObject.activeSelf;
#if UNITY_LUNA
            hasActivePathVisual = hasActivePathVisual
                || (pencilTipObject != null && pencilTipObject.activeSelf);
#endif
            if (initialized && extensionCount > 0 && hasActivePathVisual)
            {
                deathPendingAfterWoodMove = true;
                foreach (int column in occupiedColumns)
                {
                    blockingColumns.Add(column);
                }

#if UNITY_LUNA
                if (lunaPiecesReady)
                {
                    PlayCutAnimation(Vector3.zero, Quaternion.identity, Vector3.one, extensionCount, true);
                }
                else
                {
                    ResolveLunaWoodTransform(0, out Vector3 fallbackPosition, out Quaternion fallbackRotation, out Vector3 fallbackScale);
                    PlayCutAnimation(fallbackPosition, fallbackRotation, fallbackScale, extensionCount, true);
                }
#else
                ApplyMaskGeometry(0);
                ResolveWoodTransform(0, out Vector3 woodPosition, out Quaternion woodRotation, out Vector3 woodScale);
                PlayCutAnimation(woodPosition, woodRotation, woodScale, extensionCount, true);
#endif
                extensionCount = 0;
                return;
            }

            StartDeathAndDestroy();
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
#if UNITY_LUNA
            if (pencilTipObject != null)
            {
                pencilTipObject.SetActive(false);
            }
#endif

            if (basePlayer != null && !string.IsNullOrEmpty(deathAnimation))
            {
                basePlayer.PlayOnce(deathAnimation, () =>
                {
                    if (this != null)
                    {
                        destroyCompleted = true;
                        gameObject.SetActive(false);
                        Destroy(gameObject);
                    }
                });
                float safetyDelay = DestroyAfterDeathDelay;
                if (basePlayer.TryGetAnimationDuration(deathAnimation, out float deathDuration))
                {
                    safetyDelay = Mathf.Max(safetyDelay, deathDuration + 0.1f);
                }
                StartCoroutine(ForceDestroyAfterDelay(safetyDelay));
                basePlayer.ClearSlotAttachment("wood");
#if UNITY_LUNA
                basePlayer.SetHiddenSlots("wood");
#endif
            }
            else
            {
                destroyCompleted = true;
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private System.Collections.IEnumerator ForceDestroyAfterDelay(float delay)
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
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private bool basePlayerAnimationBusy;

        private void PlayCutAnimation(
            Vector3 targetPosition,
            Quaternion targetRotation,
            Vector3 targetScale,
            int removedCellCount,
            bool hideWhenComplete,
            int targetExtensionCount = -1)
        {
            float cutDuration = ResolveCutDurationPerCell();
            if (!string.IsNullOrEmpty(cutAnimation))
            {
                onCutAnimationStarted?.Invoke(cutAnimation);
                basePlayerAnimationBusy = true;
                basePlayer.PlayOnceWithEvents(
                    cutAnimation,
                    null,
                    () =>
                    {
                        basePlayerAnimationBusy = false;
                        if (basePlayer != null && !deathStarted && !string.IsNullOrEmpty(idleAnimation))
                        {
                            basePlayer.Play(idleAnimation, loopIdle);
                            basePlayer.ClearSlotAttachment("wood");
#if UNITY_LUNA
                            basePlayer.SetHiddenSlots("wood");
#endif
                        }
                    },
                    onFinished: completedNaturally =>
                    {
                        if (completedNaturally)
                        {
                            onCutAnimationCompleted?.Invoke(cutAnimation);
                        }
                    });
                basePlayer.ClearSlotAttachment("wood");
#if UNITY_LUNA
                basePlayer.SetHiddenSlots("wood");
#endif
            }

            PlayWoodChipEffect();

            KillWoodTweens();
#if UNITY_LUNA
            if (lunaPiecesReady)
            {
                // Interpolate the remaining extension count so the complete
                // direction sprite follows the client's wood slide.
                // Configure() can be called again before the previous tween
                // completes (for example when a clear wave reaches two cells
                // of the same path). Use the just-observed entity length when
                // it is supplied instead of subtracting from the animator's
                // potentially stale extensionCount; this keeps both
                // directions at the same remaining segment count.
                int targetCount = targetExtensionCount >= 0
                    ? targetExtensionCount
                    : Mathf.Max(0, extensionCount - removedCellCount);
                float fromCount = lunaWoodCount;
                woodMoveTween = DOTween.To(() => fromCount, value => ApplyLunaWood(value), (float)targetCount, cutDuration)
                    .SetEase(Ease.Linear)
                    .OnComplete(() =>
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

            // Fallback when the direction sprite is missing from the export:
            // slide the generic wood strip like the previous Luna revision.
            woodObject.transform.localRotation = targetRotation;
            woodMoveTween = woodObject.transform
                .DOLocalMove(targetPosition, cutDuration)
                .SetEase(Ease.Linear)
                .OnComplete(() =>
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
#else
            woodObject.transform.localRotation = targetRotation;

            woodMoveTween = woodObject.transform
                .DOLocalMove(targetPosition, cutDuration)
                .SetEase(Ease.Linear)
                .OnComplete(() =>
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
#endif
        }

        private float ResolveCutDurationPerCell()
        {
            if (basePlayer != null && basePlayer.TryGetAnimationDuration(woodChipAnimation, out float chipDuration))
            {
                return Mathf.Max(0.05f, chipDuration);
            }

            if (basePlayer != null && basePlayer.TryGetAnimationDuration(cutAnimation, out float cutDuration))
            {
                return Mathf.Max(0.05f, cutDuration);
            }

            return CutTweenDuration;
        }

        private void PlayWoodChipEffect()
        {
            if (spinePrefab == null || visualParent == null || string.IsNullOrEmpty(woodChipAnimation))
            {
                return;
            }

            var effectObject = Instantiate(spinePrefab, visualParent, false);
            effectObject.name = $"MechanicCrystalWoodChip_{GetInstanceID()}";

            Transform effectMask = FindChildByName(effectObject.transform, "Mask");
            if (effectMask != null)
            {
                effectMask.gameObject.SetActive(false);
            }

            var player = effectObject.GetComponentInChildren<MechanicSpinePlayer>(true);
            if (player == null)
            {
                Destroy(effectObject);
                return;
            }

            effectObject.transform.localPosition = lastBasePosition - player.transform.localPosition + new Vector3(0f, 0f, -0.245f);
            player.SetSortingOrder(GameplaySortingOrders.StateEffect);
            player.ClearSlotAttachment("wood");
#if UNITY_LUNA
            player.SetHiddenSlots("wood");
#endif
            ApplyPencilBaseScale(player, player.transform.localScale);
            player.PlayOnce(woodChipAnimation, () =>
            {
                if (effectObject != null)
                {
                    Destroy(effectObject);
                }
            });
        }

        private void ResolveWoodTransform(
            int currentExtensionCount,
            out Vector3 position,
            out Quaternion rotation,
            out Vector3 scale)
        {
            int count = Mathf.Max(0, currentExtensionCount);
            int eatenCount = Mathf.Max(0, maxExtensionCount - count);
            float pitch = cellSize + cellSpacing;
            float maskScaleY = maskTransform != null ? Mathf.Max(0.001f, maskTransform.localScale.y) : 1f;
            position = woodInitialLocalPosition - Vector3.up * (eatenCount * pitch / maskScaleY);
            rotation = Quaternion.identity;
            scale = new Vector3(
                woodInitialLocalScale.x * bodyWidthScale,
                woodInitialLocalScale.y * bodyLengthScale,
                woodInitialLocalScale.z);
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
            if (pencilObject != null)
            {
                return;
            }

            pencilObject = Instantiate(spinePrefab, transform, false);
            pencilObject.name = "CrystalPencil";
            basePlayer = pencilObject.GetComponentInChildren<MechanicSpinePlayer>(true);
            if (basePlayer == null)
            {
                basePlayer = pencilObject.AddComponent<MechanicSpinePlayer>();
            }

            basePlayerInitialLocalPosition = basePlayer.transform.localPosition;
            basePlayerInitialLocalScale = basePlayer.transform.localScale;
            maskTransform = FindChildByName(pencilObject.transform, "Mask");
            spriteMask = maskTransform != null ? maskTransform.GetComponent<SpriteMask>() : null;
            if (maskTransform != null)
            {
                maskInitialLocalRotation = maskTransform.localRotation;
                maskInitialLocalScale = maskTransform.localScale;
            }

#if UNITY_LUNA
            // Do not reuse the imported Mask/wood SpriteRenderer in Luna. Its
            // serialized generic wood sprite can remain bound in PlayCanvas even
            // after assigning another Sprite, which is the flat cylinder seen in
            // WebGL. Disable that whole imported path and create one clean renderer
            // whose only sprite is the direction-specific pencil path body.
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

            // The point is a crop of the same board pencil texture. Do not use
            // target_pencil here: that file is a goal icon with different
            // padding/proportions and cannot match the client's board visual.
            pencilTipObject = new GameObject("LunaPencilTip");
            pencilTipObject.transform.SetParent(pencilObject.transform, false);
            pencilTipRenderer = pencilTipObject.AddComponent<SpriteRenderer>();
            pencilTipRenderer.maskInteraction = SpriteMaskInteraction.None;
#else
            Transform woodTransform = FindChildByName(pencilObject.transform, "wood");
            if (woodTransform != null)
            {
                woodObject = woodTransform.gameObject;
                woodRenderer = woodObject.GetComponent<SpriteRenderer>();
                woodInitialLocalPosition = woodTransform.localPosition;
                woodInitialLocalScale = woodTransform.localScale;
            }

            if (woodObject == null)
            {
                woodObject = new GameObject("wood");
                woodObject.transform.SetParent(
                    maskTransform != null ? maskTransform : pencilObject.transform,
                    false);
                woodRenderer = woodObject.AddComponent<SpriteRenderer>();
                woodInitialLocalPosition = woodObject.transform.localPosition;
                woodInitialLocalScale = woodObject.transform.localScale;
            }
#endif
        }

        /// <summary>
        /// SpriteMask is a renderer-wide feature rather than a hierarchy-local
        /// feature.  Each crystal path therefore needs a private sorting-order
        /// range; otherwise a neighbouring pencil's mask clips this path's
        /// wood.  The Luna branch renders explicit pieces and has no SpriteMask.
        /// </summary>
        private void ConfigureSpriteMaskScope(int pathVisualId)
        {
#if !UNITY_LUNA
            if (spriteMask == null || woodRenderer == null)
            {
                return;
            }

            // A board has at most 32 valid crystal paths (each has a base and
            // at least one extension), so this remains below content/overlay
            // layers while providing a unique range for every path.
            int safeId = Mathf.Clamp(pathVisualId, 1, 64);
            maskScopeOrder = MaskScopeOrderStart + safeId;
            spriteMask.isCustomRangeActive = true;
            spriteMask.backSortingOrder = maskScopeOrder;
            spriteMask.frontSortingOrder = maskScopeOrder;
            woodRenderer.sortingOrder = maskScopeOrder;
#endif
        }

#if UNITY_LUNA
        private void ResolveLunaWoodTransform(
            int currentExtensionCount,
            out Vector3 position,
            out Quaternion rotation,
            out Vector3 scale)
        {
            int count = Mathf.Max(0, currentExtensionCount);
            float pitch = cellSize + cellSpacing;
            float crossAxisCellSize = visualCellSize * LunaPencilCrossAxisFillRatio * bodyWidthScale;
            float length = count > 0
                ? (visualCellSize + Mathf.Max(0, count - 1) * pitch) * bodyLengthScale
                : 0f;
            Vector3 directionVector = GetDirectionVector(direction);

            // Extension cells begin one pitch away from the pencil base. Their
            // midpoint is therefore pitch * (count + 1) / 2 from the base.
            position = basePlayerInitialLocalPosition
                + directionVector * (pitch * (count + 1) * 0.5f * bodyLengthScale);
            rotation = Quaternion.identity;

            Vector2 spriteSize = woodRenderer != null && woodRenderer.sprite != null
                ? woodRenderer.sprite.bounds.size
                : Vector2.one;
            float spriteWidth = spriteSize.x > Mathf.Epsilon ? spriteSize.x : 1f;
            float spriteHeight = spriteSize.y > Mathf.Epsilon ? spriteSize.y : 1f;
            bool horizontal = direction == 2 || direction == 4;
            scale = horizontal
                ? new Vector3(length / spriteWidth, crossAxisCellSize / spriteHeight, 1f)
                : new Vector3(crossAxisCellSize / spriteWidth, length / spriteHeight, 1f);
        }

        /// <summary>
        /// Binds the pre-cropped direction-specific shaft and terminal point.
        /// These sprites are serialized through Crystal variants 5-8 so Luna
        /// exports them as normal assets instead of creating sprites at runtime.
        /// </summary>
        private void EnsureLunaPieces()
        {
            if (woodRenderer == null)
            {
                return;
            }

            if (lunaPiecesReady
                && woodRenderer.sprite == lunaPencilBodySprite
                && (pencilTipRenderer == null || pencilTipRenderer.sprite == lunaPencilPointSprite))
            {
                woodRenderer.sprite = lunaPencilBodySprite;
                woodRenderer.maskInteraction = SpriteMaskInteraction.None;
                woodRenderer.sortingOrder = GameplaySortingOrders.MechanicBase - 2;
                if (pencilTipRenderer != null)
                {
                    pencilTipRenderer.sprite = lunaPencilPointSprite;
                    pencilTipRenderer.sortingOrder = GameplaySortingOrders.MechanicBase - 1;
                }
                return;
            }

            lunaPiecesReady = false;
            if (lunaPencilBodySprite == null || lunaPencilPointSprite == null)
            {
                if (!lunaPencilSpriteMissingLogged)
                {
                    lunaPencilSpriteMissingLogged = true;
                    Debug.LogWarning(
                        $"[CrystalPathAnimator] Serialized Luna pencil pieces missing for direction {direction}; falling back to the complete pencil sprite.");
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
            woodRenderer.sortingOrder = GameplaySortingOrders.MechanicBase - 2;
            if (pencilTipRenderer != null)
            {
                pencilTipRenderer.sprite = lunaPencilPointSprite;
                pencilTipRenderer.maskInteraction = SpriteMaskInteraction.None;
                pencilTipRenderer.sortingOrder = GameplaySortingOrders.MechanicBase - 1;
            }

            lunaPiecesReady = true;
        }

        /// <summary>
        /// Positions the shaft and tip pieces for the remaining extension count.
        /// Accepts fractional counts so the cut tween can interpolate smoothly.
        /// </summary>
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
            // The shaft is thinner than a cell to leave a cross-axis margin,
            // while its length still reaches the exact grid boundaries.
            float crossAxisCellSize = visualCellSize * LunaPencilCrossAxisFillRatio * bodyWidthScale;
            float bodyCount = Mathf.Max(0f, lunaWoodCount - 1f);
            // The body crop starts at the near edge of the first extension
            // cell and ends at the near edge of the terminal (tip) cell.  It
            // therefore has to span one complete cell pitch per body cell.
            float terminalJoinOverlap = bodyCount > 0.001f
                ? Mathf.Max(0f, visualCellSize - crossAxisCellSize)
                : 0f;
            float length = (bodyCount * pitch + terminalJoinOverlap) * bodyLengthScale;

            float spanStart = (pitch - visualCellSize * 0.5f) * bodyLengthScale;
            Vector3 directionVector = GetDirectionVector(direction);
            Bounds spriteBounds = bodySprite.bounds;
            bool horizontal = direction == 2 || direction == 4;
            float thickness = crossAxisCellSize;
            Vector3 fullScale = horizontal
                ? new Vector3(length / Mathf.Max(0.001f, spriteBounds.size.x), thickness / Mathf.Max(0.001f, spriteBounds.size.y), 1f)
                : new Vector3(thickness / Mathf.Max(0.001f, spriteBounds.size.x), length / Mathf.Max(0.001f, spriteBounds.size.y), 1f);
            Vector3 center = basePlayerInitialLocalPosition
                + directionVector * (spanStart + length * 0.5f);
            woodObject.SetActive(length > 0.001f);
            if (length > 0.001f)
            {
                woodObject.transform.localPosition = center;
                woodObject.transform.localRotation = Quaternion.identity;
                woodObject.transform.localScale = fullScale;
            }

            if (pencilTipObject != null
                && pencilTipRenderer != null
                && pencilTipRenderer.sprite != null)
            {
                Bounds tipBounds = pencilTipRenderer.sprite.bounds;
                float tipSize = crossAxisCellSize;
                pencilTipObject.transform.localPosition = basePlayerInitialLocalPosition
                    + directionVector * (((pitch * lunaWoodCount) + terminalJoinOverlap * 0.5f) * bodyLengthScale)
                    + new Vector3(0f, 0f, -0.02f);
                pencilTipObject.transform.localRotation = Quaternion.identity;
                float tipScale = tipSize / Mathf.Max(0.001f, Mathf.Max(tipBounds.size.x, tipBounds.size.y));
                pencilTipObject.transform.localScale = horizontal
                    ? new Vector3(tipScale * bodyLengthScale, tipScale, 1f)
                    : new Vector3(tipScale, tipScale * bodyLengthScale, 1f);
            }
        }

        private void ReleaseLunaPieceSprites()
        {
            // The pieces are imported project assets owned by Unity/Luna, not
            // runtime-created sprites. Never destroy them with the animator.
            lunaPencilBodySprite = null;
            lunaPencilPointSprite = null;
            lunaPiecesReady = false;
        }
#endif

        private void ApplyPencilBaseScale(MechanicSpinePlayer player, Vector3 initialScale)
        {
            if (player == null || PencilBaseDesignCellSize <= 0f)
            {
                return;
            }

            float scale = visualCellSize / PencilBaseDesignCellSize;
            player.transform.localScale = new Vector3(
                initialScale.x * scale,
                initialScale.y * scale,
                initialScale.z);
        }

        private void ApplyMaskGeometry(int currentExtensionCount)
        {
            if (maskTransform == null || spriteMask == null || spriteMask.sprite == null)
            {
                return;
            }

            int visualCount = Mathf.Max(1, maxExtensionCount > 0 ? maxExtensionCount : currentExtensionCount);
            float pitch = cellSize + cellSpacing;
            float length = visualCellSize + Mathf.Max(0, visualCount - 1) * pitch;
            Vector3 directionVector = GetDirectionVector(direction);
            maskTransform.localRotation = maskInitialLocalRotation * Quaternion.Euler(0f, 0f, GetWoodRotationZ(direction));

            Vector2 maskSize = spriteMask.sprite.bounds.size;
            float widthScale = (maskSize.x > 0f ? visualCellSize / maskSize.x : maskInitialLocalScale.x) * bodyWidthScale;
            float heightScale = (maskSize.y > 0f ? length / maskSize.y : maskInitialLocalScale.y) * bodyLengthScale;
            maskTransform.localScale = new Vector3(widthScale, heightScale, maskInitialLocalScale.z);

            Vector3 targetWoodCenter = basePlayerInitialLocalPosition
                + directionVector * (((pitch * (visualCount + 1) * 0.5f) - visualCellSize * 0.08f) * bodyLengthScale);
            Vector3 scaledWoodOffset = Vector3.Scale(maskTransform.localScale, woodInitialLocalPosition);
            maskTransform.localPosition = targetWoodCenter - (maskTransform.localRotation * scaledWoodOffset);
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
#if UNITY_LUNA
            ReleaseLunaPieceSprites();
#endif
        }
    }
}
