using System;
using System.Collections.Generic;
using DG.Tweening;
using MechanicPuzzle.Shared;
using TMPro;
using UnityEngine;
using BlockPuzzle.Configs;
using BlockPuzzle.Views;

namespace MechanicPuzzle.Preview
{
    public class MechanicOverlayView : MonoBehaviour
    {
        private class MechanicSpineVisualInstance
        {
            public string key;
            public GameObject gameObject;
            public MechanicSpinePlayer player;
            public int type;
            public int variant;
            public int hp;
            public int state;
            public int color;
            public int x;
            public int y;
            public int width;
            public int height;
            public int sortingOrder;
            public float zOffset;
            public bool hasFittedSize;
            public int fittedWidth;
            public int fittedHeight;
            public int fittedVariant;
            public bool fittedPreserveSpineAspect;
            public MechanicSpineFitBoundsSource fittedBoundsSource;
            public Vector2 fittedScale;
            public bool isPlayingAction;
            public bool isPlayingPreviewTip;
            public string idleAnimation;
            public string previewTipAnimation;
            public bool isIdleLayer;
            public int idleLayerIndex;
            public string idleLayerAnimation;
            public string skinName;
            public TMP_Text curtainCountText;
            public int actionToken;
            public Action gravityFallCancellation;
            public bool alignBoneEveryFrame;
            public string alignBoneName;
            public Vector3 alignTargetLocalPosition;
        }

        private class QueuedMechanicAnimation
        {
            public MechanicAnimationRequest request;
            public Action onComplete;
            public Action<string> onEvent;
            public string timedEventName;
            public float timedEventTime;
        }

        private class VisualStateOverride
        {
            public MechanicBlock block;
            public int token;
        }

        private class UiParticleBoneFollow
        {
            public GameObject particle;
            public MechanicSpinePlayer player;
            public string boneName;
            public Vector2 offset;
        }

        private enum MechanicRenderPurpose
        {
            Board,
            Content,
            StateEffect,
            InteractionEffect,
            DestroyEffect,
            BoardEffect,
            Fly,
            Text,
            Movement
        }

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly Stack<GameObject> spawnedSpritePool = new Stack<GameObject>();
        private readonly Dictionary<string, MechanicSpineVisualInstance> spineVisuals = new Dictionary<string, MechanicSpineVisualInstance>();
        private readonly Dictionary<int, CrystalPathAnimator> crystalPathVisuals = new Dictionary<int, CrystalPathAnimator>();
        private readonly List<CrystalPathAnimator> blockingCrystalPathAnimations = new List<CrystalPathAnimator>();
        private readonly Dictionary<string, Queue<QueuedMechanicAnimation>> animationQueues = new Dictionary<string, Queue<QueuedMechanicAnimation>>();
        private readonly Dictionary<string, VisualStateOverride> visualStateOverrides = new Dictionary<string, VisualStateOverride>();
        private readonly Dictionary<string, MechanicSpinePlayer> mailBoxBreadOverlayPlayers = new Dictionary<string, MechanicSpinePlayer>();
        private readonly List<UiParticleBoneFollow> uiParticleBoneFollows = new List<UiParticleBoneFollow>();
        private readonly List<MechanicSpineVisualInstance> spineBoneAlignmentVisuals = new List<MechanicSpineVisualInstance>();
        private readonly List<string> staleSpineKeys = new List<string>();
        private readonly List<int> staleCrystalPathIds = new List<int>();
        private readonly HashSet<string> activeAnimationQueues = new HashSet<string>();
        private readonly HashSet<string> currentSpineKeys = new HashSet<string>();
        private readonly HashSet<int> currentCrystalPathIds = new HashSet<int>();
        private readonly HashSet<GameObject> transientSpineObjects = new HashSet<GameObject>();
        private readonly HashSet<string> suppressedSpineKeys = new HashSet<string>();
        private readonly HashSet<string> pendingCupHolderLightDeathKeys = new HashSet<string>();
        private int gravityVisualSequence;
        private static readonly string[] CurtainGetTargetBoneNames =
        {
            "num_color",
            "color",
            "target_shadow"
        };
        private const string TargetBoxItemIdleAnimation = "stand2";
        private const string TargetBoxItemAnchorBoneName = "blq";
        private const string CupHolderLightIdleAnimation = "light_stand";
        private const string CupHolderLightClickAnimation = "light_click";
        private const string CupHolderLightDieAnimation = "light_dead";
        private const float CupHolderRackLengthScale = 1.07f;
        private const string GiftBoxBearFlyEventName = "giftbox_bear_fly";
        private const string GiftBoxBearFreeSlotName = "bear_free";
        private const string MailBoxBreadSlotName = "mianbao_tanchu";
        private const string MailBoxBreadFlyEventName = "bread_fly";
        private const float MailBoxBreadOverlayStartTime = 0.2f;
        private const float CurtainDesignCellWorldSize = 0.83f;
        // Curtains are board-covering overlays. Keep their authored design
        // cell exactly one grid cell wide; the previous 0.98 multiplier left
        // a visible strip of the underlying block on the left/right edges.
        private const float CurtainHorizontalScaleMultiplier = 1f;
        private const float CurtainVerticalScaleMultiplier = 1f;
        private const float CurtainTopEdgeOffsetCells = 0.56f;
        private const float CurtainGetFlyDuration = 0.38f;
        private const float TransientSpineSafetyTimeout = 4f;
#if UNITY_LUNA
        // Normal visual changes call Refresh directly from MechanicPreviewBridge.
        // This poll is only a fallback for a missed native clear event, so running
        // the full board/entity signature and stale-object scan every frame wastes
        // a sizeable part of Luna's single-threaded frame budget.
        private const float RuntimeVisualSafetyPollInterval = 0.25f;
#endif
        private const float PipeTapFillScale = 1.02f;
        private const float PipeStraightLengthScale = 1.04f;
        private const float PipeCornerFillScale = 1.035f;
        private const float BaseZOffset = -0.2f;
        private const float OverlayZOffset = -0.23f;
        private const float ContentZOffset = -0.24f;
        private const float StateEffectZOffset = -0.25f;
        private const float DestroyEffectZOffset = -0.26f;
        private const float BoardEffectZOffset = -0.27f;
        private const float FlyZOffset = -0.26f;
        private const float TextZOffset = -0.27f;
        private const float GravityZOffset = -0.3f;
#if UNITY_LUNA
        // Imported Coffee UIParticle prefabs store m_Scale3D=(20,20,20).
        // Luna uses native ParticleSystemRenderer instead of Coffee's canvas
        // mesh, so selected effects which rely on that authored adapter scale
        // must restore it explicitly on their child particle systems.
        private const float LunaCoffeeUiParticleScale = 20f;
        private const int LunaIdleBoneAlignmentInterval = 4;

        private static bool IsCoffeeUiParticleAdapter(MonoBehaviour adapter)
        {
            if (adapter == null)
            {
                return false;
            }

            // Unity returns the simple Type.Name ("UIParticle"), while the
            // current Luna compiler emits GetType().Name as the full managed
            // name ("Coffee.UIExtensions.UIParticle"). Accept both exact
            // runtime values so the adapter is actually disabled in WebGL.
            string typeName = adapter.GetType().Name;
            return typeName == "UIParticle"
                || typeName == "Coffee.UIExtensions.UIParticle";
        }
#endif
        private GridView gridView;
        private MechanicBoardRuntime runtime;
        private MechanicVisualRegistry visualRegistry;
        private Canvas uiParticleCanvas;
        private RectTransform uiParticleRoot;
        private bool clearedForWin;
        private bool hasRuntimeVisualSignature;
        private int lastRuntimeVisualSignature;
#if UNITY_LUNA
        private float nextRuntimeVisualSafetyPollTime;
#endif

        public void Bind(GridView targetGridView, MechanicBoardRuntime boardRuntime, MechanicVisualRegistry registry = null)
        {
            bool runtimeChanged = runtime != boardRuntime;
            bool bindingChanged = gridView != targetGridView
                || runtimeChanged
                || visualRegistry != registry;
#if UNITY_LUNA
            if (runtimeChanged && runtime != null)
            {
                runtime.CupHolderLightRemoved -= HandleCupHolderLightRemoved;
            }
#endif
            if (bindingChanged)
            {
                // A new JSON/session can reuse the same overlay GameObject.
                // Clear every object owned by the previous runtime before the
                // first draw; pruning alone intentionally keeps active action
                // objects and can therefore leave first-load sprites visible.
                ClearAllMechanicVisuals();
            }

            clearedForWin = false;
            hasRuntimeVisualSignature = false;
            lastRuntimeVisualSignature = 0;
#if UNITY_LUNA
            nextRuntimeVisualSafetyPollTime = 0f;
#endif
            gridView = targetGridView;
            runtime = boardRuntime;
            visualRegistry = registry;
#if UNITY_LUNA
            if (runtimeChanged && runtime != null)
            {
                runtime.CupHolderLightRemoved += HandleCupHolderLightRemoved;
            }
#endif
            Refresh();
        }

        private void LateUpdate()
        {
            if (gridView == null)
            {
                return;
            }

            bool updateIdleBoneAlignment =
#if UNITY_LUNA
                Time.frameCount % LunaIdleBoneAlignmentInterval == 0;
#else
                true;
#endif
            for (int i = 0; i < spineBoneAlignmentVisuals.Count; i++)
            {
                MechanicSpineVisualInstance instance = spineBoneAlignmentVisuals[i];
                if (instance == null || instance.gameObject == null || !instance.alignBoneEveryFrame)
                {
                    continue;
                }

#if UNITY_LUNA
                // Idle Spine meshes are intentionally rebuilt once every four
                // frames on Luna. Querying their unchanged bones on skipped
                // frames only burns browser main-thread time. Actions and tips
                // retain full-rate alignment.
                if (!updateIdleBoneAlignment
                    && !instance.isPlayingAction
                    && !instance.isPlayingPreviewTip)
                {
                    continue;
                }
#endif

                AlignSpineBoneToLocalPosition(instance, instance.alignBoneName, instance.alignTargetLocalPosition);
            }

            for (int i = uiParticleBoneFollows.Count - 1; i >= 0; i--)
            {
                UiParticleBoneFollow follow = uiParticleBoneFollows[i];
                if (follow == null || follow.particle == null || follow.player == null)
                {
                    uiParticleBoneFollows.RemoveAt(i);
                    continue;
                }

                if (follow.player.TryGetBoneWorldPosition(
                        follow.boneName,
                        out Vector3 boneWorldPosition))
                {
                    Vector3 particleLocalPosition =
                        gridView.transform.InverseTransformPoint(boneWorldPosition);
                    SetUiParticlePosition(follow.particle, particleLocalPosition, follow.offset);
                }
            }

            if (!clearedForWin && runtime != null && gridView != null)
            {
#if UNITY_LUNA
                if (Time.unscaledTime < nextRuntimeVisualSafetyPollTime)
                {
                    return;
                }

                nextRuntimeVisualSafetyPollTime = Time.unscaledTime + RuntimeVisualSafetyPollInterval;
#endif
                int visualSignature = ComputeRuntimeVisualSignature();
                if (!hasRuntimeVisualSignature || visualSignature != lastRuntimeVisualSignature)
                {
                    Refresh();
                }
                else
                {
                    // Refresh is event-driven in the normal path. Keep the
                    // lightweight stale-object prune active as a WebGL safety
                    // net when a native clear event arrives before the next
                    // bridge refresh.
                    PruneStaleSpineVisuals();
                    PruneStaleCrystalPathVisuals();
                }
            }
        }

        public void Refresh()
        {
            if (clearedForWin)
            {
                return;
            }

            ClearSpawnedSprites();
            currentSpineKeys.Clear();
            currentCrystalPathIds.Clear();
            spineBoneAlignmentVisuals.Clear();
            if (gridView == null || runtime == null || runtime.cells == null)
            {
                return;
            }

            foreach (var entity in runtime.MultiCellEntities)
            {
                if (entity?.block != null && !entity.isOverlay)
                {
                    MechanicBlock drawBlock = ResolveVisualStateBlock(entity.anchorX, entity.anchorY, entity.block);
                    ResolveRenderLayer(drawBlock, out int sortingOrder, out float zOffset, out _);
                    DrawMechanicVisual(entity.anchorX, entity.anchorY, drawBlock, $"MechanicMultiCell_{entity.id}_{drawBlock.type}_{drawBlock.variant}", sortingOrder, zOffset);
                    if (entity.block.type == MechanicBlockTypes.CupHolder)
                    {
                        DrawCupHolderCups(entity);
                    }
                    else if (entity.block.type == MechanicBlockTypes.TargetBox)
                    {
                        DrawTargetBoxItems(entity);
                    }
                }
            }

            foreach (var entity in runtime.CrystalPathEntities)
            {
                DrawCrystalPath(entity);
            }

            foreach (var entity in runtime.CurtainEntities)
            {
                DrawCurtain(entity);
            }

            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    var cell = runtime.cells[x, y];
                    if (cell?.baseBlock != null
                        && !cell.HasMultiCell
                        && !(cell.HasCrystalPath && MechanicBlockTypes.IsCrystal(cell.baseBlock.type))
                        && MechanicVisualResolver.HasBoardSpineVisual(visualRegistry, cell.baseBlock))
                    {
                        MechanicBlock drawBlock = ResolveVisualStateBlock(x, y, cell.baseBlock);
                        ResolveRenderLayer(drawBlock, out int sortingOrder, out float zOffset, out string objectPrefix);
                        DrawMechanicVisual(x, y, drawBlock, $"{objectPrefix}_{x}_{y}_{drawBlock.type}_{drawBlock.variant}", sortingOrder, zOffset);
                    }

                    if (cell?.overlayBlock != null && cell.overlayBlock.type != MechanicBlockTypes.Curtain)
                    {
                        DrawOverlay(x, y, cell.overlayBlock);
                    }
                }
            }

            PruneStaleSpineVisuals();
            PruneStaleCrystalPathVisuals();
            lastRuntimeVisualSignature = ComputeRuntimeVisualSignature();
            hasRuntimeVisualSignature = true;
        }

        private int ComputeRuntimeVisualSignature()
        {
            if (runtime?.cells == null)
            {
                return 0;
            }

            unchecked
            {
                int hash = 17;
                for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
                {
                    for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                    {
                        MechanicCell cell = runtime.cells[x, y];
                        hash = MixRuntimeVisualSignature(hash, cell?.multiCellOwnerId ?? 0);
                        hash = MixRuntimeVisualSignature(hash, cell?.crystalPathOwnerId ?? 0);
                        hash = MixRuntimeVisualSignature(hash, cell?.crystalPathIndex ?? 0);
                        hash = MixRuntimeVisualSignature(hash, cell?.pipePathOwnerId ?? 0);
                        hash = MixRuntimeVisualSignature(hash, cell?.pipePathIndex ?? 0);
                        hash = MixRuntimeVisualSignature(hash, cell?.curtainOwnerId ?? 0);
                        hash = MixRuntimeVisualSignature(hash, cell?.isMultiCellAnchor == true ? 1 : 0);
                        hash = MixRuntimeVisualSignature(hash, cell?.baseBlock);
                        hash = MixRuntimeVisualSignature(hash, cell?.overlayBlock);
                    }
                }

                foreach (MechanicMultiCellEntity entity in runtime.MultiCellEntities)
                {
                    if (entity == null)
                    {
                        hash = MixRuntimeVisualSignature(hash, 0);
                        continue;
                    }

                    hash = MixRuntimeVisualSignature(hash, entity.id);
                    hash = MixRuntimeVisualSignature(hash, entity.anchorX);
                    hash = MixRuntimeVisualSignature(hash, entity.anchorY);
                    hash = MixRuntimeVisualSignature(hash, entity.width);
                    hash = MixRuntimeVisualSignature(hash, entity.height);
                    hash = MixRuntimeVisualSignature(hash, entity.isOverlay ? 1 : 0);
                    hash = MixRuntimeVisualSignature(hash, entity.block);
                    hash = MixRuntimeVisualSignature(hash, entity.cupHolderCups);
                    hash = MixRuntimeVisualSignature(hash, entity.targetBoxItems);
                }

                foreach (MechanicCrystalPathEntity entity in runtime.CrystalPathEntities)
                {
                    hash = MixRuntimeVisualSignature(hash, entity?.id ?? 0);
                    hash = MixRuntimeVisualSignature(hash, entity?.direction ?? 0);
                    if (entity?.cells != null)
                    {
                        foreach (Vector2Int cell in entity.cells)
                        {
                            hash = MixRuntimeVisualSignature(hash, cell.x);
                            hash = MixRuntimeVisualSignature(hash, cell.y);
                        }
                    }
                }

                foreach (MechanicPipePathEntity entity in runtime.PipePathEntities)
                {
                    hash = MixRuntimeVisualSignature(hash, entity?.id ?? 0);
                    hash = MixRuntimeVisualSignature(hash, entity?.startDirection ?? 0);
                    if (entity?.cells != null)
                    {
                        foreach (Vector2Int cell in entity.cells)
                        {
                            hash = MixRuntimeVisualSignature(hash, cell.x);
                            hash = MixRuntimeVisualSignature(hash, cell.y);
                        }
                    }
                }

                foreach (MechanicCurtainRuntimeEntity entity in runtime.CurtainEntities)
                {
                    if (entity == null)
                    {
                        hash = MixRuntimeVisualSignature(hash, 0);
                        continue;
                    }

                    hash = MixRuntimeVisualSignature(hash, entity.id);
                    hash = MixRuntimeVisualSignature(hash, entity.anchorX);
                    hash = MixRuntimeVisualSignature(hash, entity.anchorY);
                    hash = MixRuntimeVisualSignature(hash, entity.width);
                    hash = MixRuntimeVisualSignature(hash, entity.height);
                    hash = MixRuntimeVisualSignature(hash, entity.variant);
                    hash = MixRuntimeVisualSignature(hash, entity.color);
                    hash = MixRuntimeVisualSignature(hash, entity.remainingLayer);
                    hash = MixRuntimeVisualSignature(hash, entity.isDying ? 1 : 0);
                    hash = MixRuntimeVisualSignature(hash, entity.block);
                }

                return hash;
            }
        }

        private static int MixRuntimeVisualSignature(int hash, int value)
        {
            unchecked
            {
                return hash * 31 + value;
            }
        }

        private static int MixRuntimeVisualSignature(int hash, MechanicBlock block)
        {
            hash = MixRuntimeVisualSignature(hash, block?.type ?? 0);
            hash = MixRuntimeVisualSignature(hash, block?.variant ?? 0);
            hash = MixRuntimeVisualSignature(hash, block?.hp ?? 0);
            hash = MixRuntimeVisualSignature(hash, block?.state ?? 0);
            hash = MixRuntimeVisualSignature(hash, block?.visualVariant ?? 0);
            hash = MixRuntimeVisualSignature(hash, block?.direction ?? 0);
            hash = MixRuntimeVisualSignature(hash, block?.color ?? 0);
            hash = MixRuntimeVisualSignature(hash, block?.isOverlay == true ? 1 : 0);
            return hash;
        }

        private static int MixRuntimeVisualSignature(int hash, bool[,] values)
        {
            if (values == null)
            {
                return MixRuntimeVisualSignature(hash, 0);
            }

            hash = MixRuntimeVisualSignature(hash, values.GetLength(0));
            hash = MixRuntimeVisualSignature(hash, values.GetLength(1));
            for (int y = 0; y < values.GetLength(1); y++)
            {
                for (int x = 0; x < values.GetLength(0); x++)
                {
                    hash = MixRuntimeVisualSignature(hash, values[x, y] ? 1 : 0);
                }
            }

            return hash;
        }

        private void DrawOverlay(int x, int y, MechanicBlock block)
        {
            MechanicBlock drawBlock = ResolveVisualStateBlock(x, y, block);
            ResolveRenderLayer(drawBlock, out int sortingOrder, out float zOffset, out string objectPrefix);
            DrawMechanicVisual(x, y, drawBlock, $"{objectPrefix}_{x}_{y}_{drawBlock.type}_{drawBlock.variant}", sortingOrder, zOffset);
        }

        private void DrawCurtain(MechanicCurtainRuntimeEntity entity)
        {
            if (entity?.block == null)
            {
                return;
            }

            MechanicBlock drawBlock = ResolveVisualStateBlock(entity.anchorX, entity.anchorY, entity.block);
            ResolveRenderLayer(drawBlock, out int sortingOrder, out float zOffset, out string objectPrefix);
            DrawMechanicVisual(entity.anchorX, entity.anchorY, drawBlock, $"{objectPrefix}_{entity.id}_{drawBlock.variant}", sortingOrder, zOffset);
        }

        private void ResolveRenderLayer(MechanicBlock block, out int sortingOrder, out float zOffset, out string objectPrefix)
        {
            ResolveRenderLayer(block, MechanicRenderPurpose.Board, out sortingOrder, out zOffset, out objectPrefix);
        }

        private void ResolveRenderLayer(MechanicBlock block, MechanicRenderPurpose purpose, out int sortingOrder, out float zOffset, out string objectPrefix)
        {
            bool isOverlay = block != null && (block.isOverlay || MechanicBlockDefs.Get(block.type, block.variant).isOverlay);
            switch (purpose)
            {
                case MechanicRenderPurpose.Board:
                    sortingOrder = isOverlay
                        ? GameplaySortingOrders.MechanicOverlay
                        : GameplaySortingOrders.MechanicBase;
                    zOffset = isOverlay ? OverlayZOffset : BaseZOffset;
                    objectPrefix = isOverlay
                        ? (block != null && block.type == MechanicBlockTypes.Curtain ? "MechanicCurtain" : "MechanicOverlay")
                        : "MechanicBaseSpine";
                    return;
                case MechanicRenderPurpose.Content:
                    sortingOrder = GameplaySortingOrders.MechanicContent;
                    zOffset = ContentZOffset;
                    objectPrefix = "MechanicContent";
                    return;
                case MechanicRenderPurpose.StateEffect:
                    sortingOrder = GameplaySortingOrders.StateEffect;
                    zOffset = StateEffectZOffset;
                    objectPrefix = "MechanicStateEffect";
                    return;
                case MechanicRenderPurpose.InteractionEffect:
                    sortingOrder = GameplaySortingOrders.StateHitEffect;
                    zOffset = StateEffectZOffset - 0.005f;
                    objectPrefix = "MechanicInteractionEffect";
                    return;
                case MechanicRenderPurpose.DestroyEffect:
                    sortingOrder = GameplaySortingOrders.DestroyEffect;
                    zOffset = DestroyEffectZOffset;
                    objectPrefix = "MechanicDestroyEffect";
                    return;
                case MechanicRenderPurpose.BoardEffect:
                    sortingOrder = GameplaySortingOrders.BoardEffect;
                    zOffset = BoardEffectZOffset;
                    objectPrefix = "MechanicBoardEffect";
                    return;
                case MechanicRenderPurpose.Fly:
                    sortingOrder = GameplaySortingOrders.Fly;
                    zOffset = FlyZOffset;
                    objectPrefix = "MechanicFly";
                    return;
                case MechanicRenderPurpose.Text:
                    sortingOrder = GameplaySortingOrders.WorldUi;
                    zOffset = TextZOffset;
                    objectPrefix = "MechanicText";
                    return;
                case MechanicRenderPurpose.Movement:
                    sortingOrder = GameplaySortingOrders.Movement;
                    zOffset = GravityZOffset;
                    objectPrefix = "MechanicMovement";
                    return;
                default:
                    sortingOrder = GameplaySortingOrders.MechanicBase;
                    zOffset = BaseZOffset;
                    objectPrefix = "MechanicBaseSpine";
                    return;
            }
        }

        private static bool TryGetActionRenderPurpose(
            MechanicAnimationAction action,
            out MechanicRenderPurpose purpose)
        {
            switch (action)
            {
                case MechanicAnimationAction.StateChanged:
                    purpose = MechanicRenderPurpose.StateEffect;
                    return true;
                case MechanicAnimationAction.Hit:
                case MechanicAnimationAction.Click:
                case MechanicAnimationAction.Cut:
                    purpose = MechanicRenderPurpose.InteractionEffect;
                    return true;
                case MechanicAnimationAction.Die:
                case MechanicAnimationAction.DieNoDestroy:
                    purpose = MechanicRenderPurpose.DestroyEffect;
                    return true;
                default:
                    purpose = MechanicRenderPurpose.Board;
                    return false;
            }
        }

        private void ApplyRenderPurpose(
            MechanicSpineVisualInstance instance,
            MechanicBlock block,
            MechanicRenderPurpose purpose)
        {
            if (instance == null || instance.gameObject == null || block == null)
            {
                return;
            }

            ResolveRenderLayer(block, purpose, out int sortingOrder, out float zOffset, out _);
            instance.sortingOrder = sortingOrder;
            instance.zOffset = zOffset;
            instance.player.SetSortingOrder(sortingOrder);

            Vector3 position = instance.gameObject.transform.localPosition;
            position.z = zOffset;
            instance.gameObject.transform.localPosition = position;
        }

        private void RestoreBoardRenderLayer(
            MechanicSpineVisualInstance instance,
            MechanicBlock block)
        {
            if (instance == null || instance.gameObject == null || block == null)
            {
                return;
            }

            ResolveRenderLayer(block, out int sortingOrder, out float zOffset, out _);
            instance.sortingOrder = sortingOrder;
            instance.zOffset = zOffset;
            instance.player.SetSortingOrder(sortingOrder);

            Vector3 position = instance.gameObject.transform.localPosition;
            position.z = zOffset;
            instance.gameObject.transform.localPosition = position;
        }

        private void DrawCrystalPath(MechanicCrystalPathEntity entity)
        {
            if (entity == null || entity.cells.Count == 0)
            {
                return;
            }

            Vector2Int headCell = entity.cells[0];
            var headBlock = runtime.cells[headCell.x, headCell.y]?.baseBlock;
            if (headBlock == null || headBlock.variant < 1 || headBlock.variant > 4)
            {
                return;
            }

            var visual = MechanicVisualResolver.Resolve(visualRegistry, headBlock, MechanicVisualPurpose.Board);
            if (visual.spinePrefab == null)
            {
                DrawLegacyCrystalPath(entity, headBlock);
                return;
            }

            currentCrystalPathIds.Add(entity.id);
            if (!crystalPathVisuals.TryGetValue(entity.id, out var animator) || animator == null)
            {
                var obj = new GameObject($"MechanicCrystalPath_{entity.id}");
                obj.transform.SetParent(gridView.transform, false);
                obj.transform.localPosition = Vector3.zero;
                animator = obj.AddComponent<CrystalPathAnimator>();
                crystalPathVisuals[entity.id] = animator;
            }

            var cutAudioRequest = new MechanicAnimationRequest
            {
                type = headBlock.type,
                variant = headBlock.variant,
                fromVariant = headBlock.variant,
                toVariant = headBlock.variant,
                hp = headBlock.hp,
                toHp = headBlock.hp,
                state = headBlock.state,
                toState = headBlock.state,
                x = headCell.x,
                y = headCell.y,
                position = headCell,
                width = 1,
                height = 1,
                action = MechanicAnimationAction.Cut
            };
            Vector3 cutAudioLocalPosition =
                gridView.GetCellWorldPosition(headCell.x, headCell.y);
            ResolveCrystalPencilSprites(
                headBlock.type,
                entity.direction,
                out Sprite completePencilSprite,
                out Sprite pencilBodySprite,
                out Sprite pencilPointSprite);
            animator.SetDirection(entity.direction);
            animator.Configure(
                gridView.transform,
                visual.spinePrefab,
                completePencilSprite,
                pencilBodySprite,
                pencilPointSprite,
                visual,
                entity.cells,
                gridView.GetCellWorldPosition,
                gridView.CellSize,
                ResolveSingleCellVisualSize().x,
                gridView.CellSpacing,
                entity.id,
                headBlock.type,
                animationName =>
                {
                    PlayMechanicAudio(
                        cutAudioRequest,
                        animationName,
                        cutAudioLocalPosition,
                        MechanicAudioTrigger.AnimationStart);
                },
                animationName =>
                {
                    PlayMechanicAudio(
                        cutAudioRequest,
                        animationName,
                        cutAudioLocalPosition,
                        MechanicAudioTrigger.AnimationComplete);
                });
        }

        private void DrawLegacyCrystalPath(MechanicCrystalPathEntity entity, MechanicBlock headBlock)
        {
            ResolveRenderLayer(headBlock, out int sortingOrder, out float zOffset, out _);
            DrawMechanicVisual(entity.cells[0].x, entity.cells[0].y, headBlock, $"MechanicCrystalBase_{entity.id}", sortingOrder, zOffset - 0.01f);

            if (entity.cells.Count <= 1)
            {
                return;
            }

            Vector2Int first = entity.cells[1];
            Vector2Int last = entity.cells[entity.cells.Count - 1];
            Vector3 firstPos = gridView.GetCellWorldPosition(first.x, first.y);
            Vector3 lastPos = gridView.GetCellWorldPosition(last.x, last.y);
            Vector3 center = (firstPos + lastPos) * 0.5f;
            GameObject obj = RentSpawnedSpriteObject($"MechanicCrystalColumn_{entity.id}");
            obj.transform.localPosition = center + new Vector3(0f, 0f, -0.215f);

            var renderer = obj.GetComponent<SpriteRenderer>();
            var extensionBlock = MechanicBlockDefs.CreateRuntimeBlock(headBlock.type, entity.direction + 4);
            renderer.sprite = MechanicVisualFactory.GetSprite(visualRegistry, extensionBlock);
            renderer.color = Color.white;
            renderer.sortingOrder = sortingOrder;

            if (renderer.sprite != null)
            {
                int extensionCount = entity.cells.Count - 1;
                Vector2 extensionSize = ResolveMechanicFitSize(
                    entity.direction == 2 || entity.direction == 4 ? extensionCount : 1,
                    entity.direction == 1 || entity.direction == 3 ? extensionCount : 1);
                float width = extensionSize.x;
                float height = extensionSize.y;

                Vector2 spriteSize = renderer.sprite.bounds.size;
                obj.transform.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
            }

        }

        private void ResolveCrystalPencilSprites(
            int type,
            int direction,
            out Sprite completeSprite,
            out Sprite bodySprite,
            out Sprite pointSprite)
        {
#if UNITY_LUNA || UNITY_EDITOR
            completeSprite = null;
            bodySprite = null;
            pointSprite = null;

            // Variants 5-8 contain three serialized assets per direction:
            // board = complete fallback, content = shaft, fly = terminal point.
            // Direct binding lookup keeps all three reachable by Luna's exporter.
            int completeVariant = Mathf.Clamp(direction, 1, 4) + 4;
            if (visualRegistry != null
                && visualRegistry.TryGetBinding(
                    type,
                    completeVariant,
                    out MechanicVisualBinding binding)
                && binding != null
                && binding.boardSprite != null)
            {
                completeSprite = binding.boardSprite;
                bodySprite = binding.contentSprite;
                pointSprite = binding.flySprite;
                if (bodySprite != null && pointSprite != null)
                {
                    return;
                }
            }

            Debug.LogError(
                $"[MechanicOverlayView] Missing serialized pencil pieces for Crystal variant {completeVariant}.");
#else
            string spritePath = type == MechanicBlockTypes.CrystalBlue
                ? $"Journey/block/\u4e2d\u5c42/\u6c34\u6676\u67f1/{new[] { "\u4e0a", "\u53f3", "\u4e0b", "\u5de6" }[Mathf.Clamp(direction, 1, 4) - 1]}"
                : "Journey/block/\u4e2d\u5c42/\u94c5\u7b14/wood";
            completeSprite = Resources.Load<Sprite>(spritePath);
            bodySprite = null;
            pointSprite = null;
#endif
        }

        private void DrawMechanicVisual(int x, int y, MechanicBlock block, string objectName, int sortingOrder, float zOffset)
        {
            var def = MechanicBlockDefs.Get(block.type, block.variant);
            var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
            ApplyPipeVisualOverrides(x, y, block, ref visual);
            bool isMultiCell = visual.isMultiCell || def.isMultiCellVisual;
            int visualWidth = visual.isMultiCell && visual.width > 0 ? visual.width : def.width;
            int visualHeight = visual.isMultiCell && visual.height > 0 ? visual.height : def.height;
            Vector3 localPos = block.type == MechanicBlockTypes.Curtain
                ? ResolveCurtainLocalPosition(x, y, visualWidth, visualHeight)
                : ResolveMechanicLocalPosition(x, y, isMultiCell ? visualWidth : 1, isMultiCell ? visualHeight : 1);

            if (visual.spinePrefab != null)
            {
                DrawSpineVisual(x, y, block, visual, objectName, sortingOrder, zOffset, localPos, visualWidth, visualHeight);
                return;
            }

            GameObject obj = RentSpawnedSpriteObject(objectName);
            obj.transform.localPosition = localPos + new Vector3(0f, 0f, zOffset);

            var renderer = obj.GetComponent<SpriteRenderer>();
            renderer.sprite = MechanicVisualFactory.GetSprite(visualRegistry, block);
            if (block.type == MechanicBlockTypes.Curtain)
            {
                renderer.color = MechanicVisualFactory.GetTint(block);
            }
            renderer.sortingOrder = sortingOrder;

            if (renderer.sprite == null)
            {
                return;
            }

            Vector2 spriteSize = renderer.sprite.bounds.size;
            Vector2 fitSize = block.type == MechanicBlockTypes.FruitBasket
                ? ResolveFullCellVisualSize()
                : block.type == MechanicBlockTypes.Curtain
                    ? ResolveCoveredVisualSize(visualWidth, visualHeight)
                    : ResolveMechanicFitSize(visualWidth, visualHeight);
            float width = fitSize.x;
            float height = fitSize.y;
            obj.transform.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
        }

        private MechanicBlock ResolveVisualStateBlock(int x, int y, MechanicBlock block)
        {
            if (block == null)
            {
                return null;
            }

            string key = MakeSpineKey(x, y, block.type);
            return visualStateOverrides.TryGetValue(key, out var stateOverride) && stateOverride?.block != null
                ? stateOverride.block
                : block;
        }

        private int BeginVisualStateOverride(MechanicAnimationRequest request, bool isPreview = false)
        {
            if (!ShouldUseVisualStateOverride(request, isPreview))
            {
                return 0;
            }

            int fromVariant = request.fromVariant > 0 ? request.fromVariant : request.variant;
            var block = MechanicBlockDefs.CreateRuntimeBlock(request.type, fromVariant);
            block.hp = request.hp;
            block.state = request.state;
            block.visualVariant = fromVariant;
            block.color = request.color;
            string key = MakeSpineKey(request.x, request.y, request.type);
            int token = visualStateOverrides.TryGetValue(key, out var existing) && existing != null ? existing.token + 1 : 1;
            visualStateOverrides[key] = new VisualStateOverride
            {
                block = block,
                token = token
            };

            return token;
        }

        private void EndVisualStateOverride(MechanicAnimationRequest request, int token)
        {
            if (token == 0)
            {
                return;
            }

            string key = MakeSpineKey(request.x, request.y, request.type);
            if (visualStateOverrides.TryGetValue(key, out var stateOverride) && stateOverride != null && stateOverride.token == token)
            {
                visualStateOverrides.Remove(key);
            }
        }

        private bool ShouldUseVisualStateOverride(MechanicAnimationRequest request, bool isPreview)
        {
            if (request.removeAfterAnimation)
            {
                return true;
            }

            if (request.action != MechanicAnimationAction.StateChanged)
            {
                return false;
            }

            if (isPreview && request.type == MechanicBlockTypes.FruitBasket)
            {
                return true;
            }

            if (request.type == MechanicBlockTypes.TargetBox)
            {
                // Keep the closed door through the pre-animation refresh. The
                // opened board visual is revealed when the door animation starts.
                return isPreview;
            }

            return !ShouldRevealTargetStateDuringStateChange(request);
        }

        private bool ShouldRevealTargetStateDuringStateChange(MechanicAnimationRequest request)
        {
            if (visualRegistry == null)
            {
                return false;
            }

            int fromVariant = request.fromVariant > 0 ? request.fromVariant : request.variant;
            var block = MechanicBlockDefs.CreateRuntimeBlock(request.type, fromVariant);
            block.hp = request.hp;
            block.state = request.state;
            block.visualVariant = fromVariant;
            block.color = request.color;
            var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
            return visual.stateChangeAsOverlayEffect;
        }

        public void PreviewVisualStateOverrides(IReadOnlyList<MechanicAnimationRequest> requests)
        {
            if (requests == null)
            {
                return;
            }

            for (int i = 0; i < requests.Count; i++)
            {
                MechanicAnimationRequest request = requests[i];
                BeginVisualStateOverride(request, true);
                if (IsCupHolderLightDeathRequest(request))
                {
                    pendingCupHolderLightDeathKeys.Add(
                        MakeCupHolderLightSpineKey(request.ownerId, request.position.x, request.position.y));
                }
            }
        }

        public void PlayAnimationRequest(
            MechanicAnimationRequest request,
            Action onComplete = null,
            Action<string> onEvent = null,
            string timedEventName = null,
            float timedEventTime = -1f)
        {
            if (clearedForWin)
            {
                onComplete?.Invoke();
                return;
            }

            if (ShouldBypassAnimationQueue(request))
            {
                PlayAnimationRequestNow(
                    request,
                    onComplete,
                    onEvent,
                    timedEventName,
                    timedEventTime);
                return;
            }

            string queueKey = MakeAnimationQueueKey(request);
            if (!animationQueues.TryGetValue(queueKey, out var queue))
            {
                queue = new Queue<QueuedMechanicAnimation>();
                animationQueues[queueKey] = queue;
            }

            queue.Enqueue(new QueuedMechanicAnimation
            {
                request = request,
                onComplete = onComplete,
                onEvent = onEvent,
                timedEventName = timedEventName,
                timedEventTime = timedEventTime
            });

            TryPlayNextQueuedAnimation(queueKey);
        }

        private static bool ShouldBypassAnimationQueue(MechanicAnimationRequest request)
        {
            return request.type == MechanicBlockTypes.FruitBasket
                && request.action == MechanicAnimationAction.StateChanged
                && !request.removeAfterAnimation;
        }

        private void TryPlayNextQueuedAnimation(string queueKey)
        {
            if (string.IsNullOrEmpty(queueKey) || activeAnimationQueues.Contains(queueKey))
            {
                return;
            }

            if (!animationQueues.TryGetValue(queueKey, out var queue) || queue.Count == 0)
            {
                animationQueues.Remove(queueKey);
                return;
            }

            var item = queue.Dequeue();
            activeAnimationQueues.Add(queueKey);
            bool completed = false;
            void CompleteQueuedAnimation()
            {
                if (completed)
                {
                    return;
                }

                completed = true;
                activeAnimationQueues.Remove(queueKey);
                item.onComplete?.Invoke();

                if (animationQueues.TryGetValue(queueKey, out var currentQueue) && currentQueue.Count > 0)
                {
                    TryPlayNextQueuedAnimation(queueKey);
                }
                else
                {
                    animationQueues.Remove(queueKey);
                }
            }

            PlayAnimationRequestNow(
                item.request,
                CompleteQueuedAnimation,
                item.onEvent,
                item.timedEventName,
                item.timedEventTime);
        }

        private void PlayAnimationRequestNow(
            MechanicAnimationRequest request,
            Action onComplete = null,
            Action<string> onEvent = null,
            string timedEventName = null,
            float timedEventTime = -1f)
        {
            // A queued base action must not emerge above a curtain or ice after
            // another event has refreshed the view. Overlay actions remain live.
            if (runtime != null
                && runtime.IsInside(request.x, request.y)
                && runtime.IsBaseInteractionBlocked(request.x, request.y)
                && runtime.cells[request.x, request.y]?.baseBlock?.type == request.type)
            {
                onComplete?.Invoke();
                return;
            }

            if (ShouldReleaseVisualStateOverrideAtAnimationStart(request))
            {
                string visualKey = MakeSpineKey(request.x, request.y, request.type);
                if (visualStateOverrides.Remove(visualKey))
                {
                    Refresh();
                }
            }

            int visualOverrideToken = BeginVisualStateOverride(request);

            void CompleteWithVisualOverrideRelease()
            {
                EndVisualStateOverride(request, visualOverrideToken);
                if (visualOverrideToken != 0)
                {
                    Refresh();
                }

                onComplete?.Invoke();
            }

            if (gridView == null || visualRegistry == null)
            {
                CompleteWithVisualOverrideRelease();
                return;
            }

            // CupHolder bulbs are sub-items rather than board blocks.  In Luna
            // their death request can be consumed after the board refresh has
            // already removed the corresponding Spine visual.  Handle the
            // request before resolving/validating the board Spine so the break
            // feedback is driven by gameplay state, not render timing.
            if (IsCupHolderLightDeathRequest(request))
            {
                PlayCupHolderLightDeathRequest(request, CompleteWithVisualOverrideRelease);
                return;
            }

            int fromVariant = request.fromVariant > 0 ? request.fromVariant : request.variant;
            int toVariant = request.toVariant > 0 ? request.toVariant : request.variant;
            var fromBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, fromVariant);
            fromBlock.hp = request.hp;
            fromBlock.state = request.state;
            fromBlock.visualVariant = fromVariant;
            fromBlock.color = request.color;
            ResolveRenderLayer(fromBlock, out int sortingOrder, out float zOffset, out string objectPrefix);

            var fromVisual = MechanicVisualResolver.Resolve(visualRegistry, fromBlock, MechanicVisualPurpose.Board);
            ApplyDefaultParticleBinding(request.type, ref fromVisual);
            if (fromVisual.spinePrefab == null)
            {
                CompleteWithVisualOverrideRelease();
                return;
            }

            int width = Mathf.Max(1, request.width);
            int height = Mathf.Max(1, request.height);
            Vector3 localPos = request.type == MechanicBlockTypes.Curtain
                ? ResolveCurtainLocalPosition(request.x, request.y, width, height)
                : ResolveMechanicLocalPosition(request.x, request.y, width, height);
            string key = MakeSpineKey(request.x, request.y, request.type);
            PlayConfiguredUiParticle(request, fromVisual, localPos);
            if (request.type == MechanicBlockTypes.GiftBox
                && (request.action == MechanicAnimationAction.StateChanged || request.action == MechanicAnimationAction.Die)
                && request.hp > request.toHp)
            {
                PlayGiftBoxHpChangeAnimationRequest(
                    request,
                    key,
                    localPos,
                    width,
                    height,
                    toVariant,
                    CompleteWithVisualOverrideRelease,
                    onEvent);
                return;
            }

            string animationName = MechanicVisualResolver.GetAnimationName(fromVisual, request);
            if (string.IsNullOrEmpty(animationName)
                && request.action == MechanicAnimationAction.Click
                && request.type == MechanicBlockTypes.CupHolder)
            {
                animationName = CupHolderLightClickAnimation;
            }

            if (string.IsNullOrEmpty(animationName))
            {
                CompleteWithVisualOverrideRelease();
                return;
            }

            if (request.type == MechanicBlockTypes.Pipe && request.action == MechanicAnimationAction.Hit)
            {
                PlayPipeTapHitAnimationRequest(request, fromBlock, fromVisual, animationName, localPos, width, height, CompleteWithVisualOverrideRelease);
                return;
            }

            if (request.action == MechanicAnimationAction.Click
                && request.type == MechanicBlockTypes.CupHolder)
            {
                if (TryPlayCupHolderLightClick(request, CompleteWithVisualOverrideRelease))
                {
                    PlayMechanicAudio(
                        request,
                        animationName,
                        localPos,
                        MechanicAudioTrigger.AnimationStart);
                }
                else
                {
                    CompleteWithVisualOverrideRelease();
                }

                return;
            }

            if (request.action == MechanicAnimationAction.Click && TryGetIdleLayerAnimations(fromVisual, out _))
            {
                PlayMechanicAudio(
                    request,
                    animationName,
                    localPos,
                    MechanicAudioTrigger.AnimationStart);
                PlayLayeredClickAnimationRequest(request, fromVisual, animationName, key, localPos, width, height, CompleteWithVisualOverrideRelease);
                return;
            }

            if (request.action == MechanicAnimationAction.StateChanged
                && (fromVisual.stateChangeAsOverlayEffect || request.type == MechanicBlockTypes.TargetBox)
                && !request.removeAfterAnimation)
            {
                PlayMechanicAudio(
                    request,
                    animationName,
                    localPos,
                    MechanicAudioTrigger.AnimationStart);
                PlayStateChangeOverlayEffect(request, fromVisual, animationName, key, localPos, width, height, toVariant, CompleteWithVisualOverrideRelease);
                return;
            }

            DestroyIdleLayerSpineVisuals(key);
            if (request.action == MechanicAnimationAction.Relocate)
            {
                PlayMechanicAudio(
                    request,
                    animationName,
                    localPos,
                    MechanicAudioTrigger.AnimationStart);
                PlayRelocateAnimationRequest(request, fromBlock, fromVisual, animationName, key, localPos, width, height, CompleteWithVisualOverrideRelease);
                return;
            }

            var instance = GetOrCreateSpineVisual(
                key,
                request.x,
                request.y,
                fromBlock,
                fromVisual,
                $"{objectPrefix}_{request.x}_{request.y}_{request.type}",
                sortingOrder,
                zOffset,
                localPos,
                width,
                height);

            if (instance == null)
            {
                CompleteWithVisualOverrideRelease();
                return;
            }

            if (request.action == MechanicAnimationAction.Click && instance.isPlayingAction)
            {
                CompleteWithVisualOverrideRelease();
                return;
            }

            if (TryGetActionRenderPurpose(request.action, out MechanicRenderPurpose actionPurpose))
            {
                ApplyRenderPurpose(instance, fromBlock, actionPurpose);
            }

            instance.isPlayingAction = true;
            StopPreviewTipAudio(instance);
            instance.isPlayingPreviewTip = false;
            int actionToken = ++instance.actionToken;
            instance.variant = fromVariant;
            instance.hp = request.hp;
            instance.state = request.state;
            PlayMechanicAudio(
                request,
                animationName,
                localPos,
                MechanicAudioTrigger.AnimationStart);
            GameObject mailBoxBreadOverlayObject = null;
            MechanicSpinePlayer mailBoxBreadOverlayPlayer = null;
            Tween mailBoxBreadPromotionTween = null;
            bool useMailBoxBreadOverlay = request.type == MechanicBlockTypes.MailBox
                && (request.action == MechanicAnimationAction.Hit
                    || request.action == MechanicAnimationAction.DieNoDestroy);

            void StopMailBoxBreadOverlay()
            {
                mailBoxBreadPromotionTween?.Kill();
                mailBoxBreadPromotionTween = null;
                if (mailBoxBreadOverlayPlayers.TryGetValue(key, out var registeredPlayer)
                    && registeredPlayer == mailBoxBreadOverlayPlayer)
                {
                    mailBoxBreadOverlayPlayers.Remove(key);
                }

                if (mailBoxBreadOverlayObject != null)
                {
                    Destroy(mailBoxBreadOverlayObject);
                    mailBoxBreadOverlayObject = null;
                }

                mailBoxBreadOverlayPlayer = null;
            }

            if (useMailBoxBreadOverlay)
            {
                if (mailBoxBreadOverlayPlayers.TryGetValue(key, out var oldOverlayPlayer)
                    && oldOverlayPlayer != null)
                {
                    Destroy(oldOverlayPlayer.gameObject);
                }

                mailBoxBreadOverlayObject = Instantiate(
                    fromVisual.spinePrefab,
                    gridView.transform,
                    false);
                mailBoxBreadOverlayObject.name =
                    $"MechanicMailBoxBreadOverlay_{request.x}_{request.y}";
                mailBoxBreadOverlayObject.transform.localPosition =
                    instance.gameObject.transform.localPosition;
                mailBoxBreadOverlayObject.transform.localRotation =
                    instance.gameObject.transform.localRotation;
                mailBoxBreadOverlayObject.transform.localScale =
                    instance.gameObject.transform.localScale;
                mailBoxBreadOverlayPlayer =
                    mailBoxBreadOverlayObject.GetComponent<MechanicSpinePlayer>();
                if (mailBoxBreadOverlayPlayer == null)
                {
                    mailBoxBreadOverlayPlayer =
                        mailBoxBreadOverlayObject.AddComponent<MechanicSpinePlayer>();
                }

                mailBoxBreadOverlayPlayer.SetSortingOrder(GameplaySortingOrders.Fly);
                mailBoxBreadOverlayPlayer.SetVisibleSlotsOnly(MailBoxBreadSlotName);
                Renderer[] breadRenderers =
                    mailBoxBreadOverlayObject.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < breadRenderers.Length; i++)
                {
                    breadRenderers[i].enabled = false;
                }

                mailBoxBreadOverlayPlayers[key] = mailBoxBreadOverlayPlayer;
                mailBoxBreadOverlayPlayer.PlayOnce(animationName);
                mailBoxBreadPromotionTween = DOVirtual
                    .DelayedCall(MailBoxBreadOverlayStartTime, () =>
                    {
                        if (mailBoxBreadOverlayObject == null
                            || instance.gameObject == null
                            || instance.actionToken != actionToken)
                        {
                            return;
                        }

                        instance.player.SetHiddenSlots(MailBoxBreadSlotName);
                        for (int i = 0; i < breadRenderers.Length; i++)
                        {
                            if (breadRenderers[i] != null)
                            {
                                breadRenderers[i].enabled = true;
                            }
                        }
                    })
                    .SetTarget(mailBoxBreadOverlayObject);
            }

            bool deathEventParticlePlayed = false;
            GameObject deathEventParticleInstance = null;
            void StopDeathEventParticle()
            {
                if (deathEventParticleInstance == null)
                {
                    return;
                }

                RemoveUiParticleBoneFollow(deathEventParticleInstance);
                ParticleSystem[] particleSystems =
                    deathEventParticleInstance.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < particleSystems.Length; i++)
                {
                    if (particleSystems[i] != null)
                    {
                        particleSystems[i].Stop(
                            true,
                            ParticleSystemStopBehavior.StopEmittingAndClear);
                    }
                }

                Destroy(deathEventParticleInstance);
                deathEventParticleInstance = null;
            }

            Action<string> animationEventHandler = CreateMechanicAudioEventHandler(
                request,
                animationName,
                localPos,
                onEvent);
            if (useMailBoxBreadOverlay)
            {
                Action<string> previousEventHandler = animationEventHandler;
                animationEventHandler = eventName =>
                {
                    previousEventHandler?.Invoke(eventName);
                    if (string.Equals(
                            eventName,
                            MailBoxBreadFlyEventName,
                            StringComparison.Ordinal))
                    {
                        StopMailBoxBreadOverlay();
                    }
                };
            }

            if (request.action == MechanicAnimationAction.Die
                && request.removeAfterAnimation
                && fromVisual.deathEventParticlePrefab != null
                && !string.IsNullOrEmpty(fromVisual.deathParticleEventName))
            {
                Action<string> previousEventHandler = animationEventHandler;
                animationEventHandler = eventName =>
                {
                    previousEventHandler?.Invoke(eventName);
                    if (deathEventParticlePlayed
                        || !string.Equals(eventName, fromVisual.deathParticleEventName, StringComparison.Ordinal))
                    {
                        return;
                    }

                    deathEventParticlePlayed = true;
                    Vector3 particleLocalPosition = localPos;
                    if (!string.IsNullOrEmpty(fromVisual.particleAnchorBoneName)
                        && instance.player.TryGetFirstExistingBoneWorldPosition(
                            new[] { fromVisual.particleAnchorBoneName },
                            out Vector3 boneWorldPosition))
                    {
                        particleLocalPosition = gridView.transform.InverseTransformPoint(boneWorldPosition);
                    }

                    deathEventParticleInstance = SpawnConfiguredUiParticle(
                        fromVisual.deathEventParticlePrefab,
                        fromVisual,
                        particleLocalPosition,
                        $"MechanicDeathEventParticle_{request.type}_{request.x}_{request.y}",
                        request.type);
                    if (deathEventParticleInstance != null
                        && !string.IsNullOrEmpty(fromVisual.particleAnchorBoneName))
                    {
                        uiParticleBoneFollows.Add(new UiParticleBoneFollow
                        {
                            particle = deathEventParticleInstance,
                            player = instance.player,
                            boneName = fromVisual.particleAnchorBoneName,
                            offset = fromVisual.particleOffset
                        });
                    }
                };
            }

            bool targetBoxFinalStagePlayed = false;
            Action finishAction = null;
            finishAction = () =>
            {
                StopMailBoxBreadOverlay();
                instance.player.ClearSlotVisibilityFilter();
                StopDeathEventParticle();
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    CompleteWithVisualOverrideRelease();
                    return;
                }

                if (request.type == MechanicBlockTypes.TargetBox
                    && request.action == MechanicAnimationAction.Die
                    && request.removeAfterAnimation
                    && !targetBoxFinalStagePlayed)
                {
                    targetBoxFinalStagePlayed = true;
                    instance.player.PlayOnce("dead1", finishAction);
                    return;
                }

                instance.isPlayingAction = false;
                if (request.removeAfterAnimation)
                {
                    DestroySpineVisual(key);
                    CompleteWithVisualOverrideRelease();
                    return;
                }

                int idleHp = request.toHp > 0 ? request.toHp : request.hp;
                int idleState = request.toState > 0 ? request.toState : request.state;
                if (!RestoreLayeredIdleIfNeeded(request, key, localPos, width, height, toVariant, idleHp, idleState))
                {
                    var idleBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, toVariant);
                    idleBlock.hp = idleHp;
                    idleBlock.state = idleState;
                    idleBlock.visualVariant = toVariant;
                    idleBlock.color = request.color;
                    RestoreBoardRenderLayer(instance, idleBlock);
                    PlayIdle(instance, toVariant, idleHp, idleState);
                }
                CompleteWithVisualOverrideRelease();
            };

            PlayOnceWithMechanicAudioTimeline(
                instance.player,
                request,
                animationName,
                localPos,
                animationEventHandler,
                finishAction,
            timedEventName,
            timedEventTime,
            mixDurationOverride: request.type == MechanicBlockTypes.Ice
                && request.action == MechanicAnimationAction.Click
                    ? 0f
                    : -1f);
        }

        private void PlayGiftBoxHpChangeAnimationRequest(
            MechanicAnimationRequest request,
            string key,
            Vector3 localPos,
            int width,
            int height,
            int toVariant,
            Action onComplete,
            Action<string> onEvent)
        {
            int targetHp = Mathf.Max(0, request.toHp);
            int currentHp = Mathf.Max(1, request.hp);

            void Finish(MechanicSpineVisualInstance finalInstance)
            {
                if (request.removeAfterAnimation)
                {
                    onEvent?.Invoke(GiftBoxBearFlyEventName);
                    finalInstance?.player?.ClearSlotAttachment(GiftBoxBearFreeSlotName);
                    DestroySpineVisual(key);
                    onComplete?.Invoke();
                    return;
                }

                int idleHp = targetHp > 0 ? targetHp : 1;
                if (finalInstance != null && finalInstance.gameObject != null)
                {
                    finalInstance.isPlayingAction = false;
                    PlayIdle(finalInstance, toVariant, idleHp, idleHp);
                }

                onComplete?.Invoke();
            }

            void PlayStep()
            {
                if (currentHp <= targetHp)
                {
                    Finish(spineVisuals.TryGetValue(key, out var existing) ? existing : null);
                    return;
                }

                var stepBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, currentHp);
                stepBlock.hp = currentHp;
                stepBlock.state = currentHp;
                stepBlock.visualVariant = currentHp;
                var stepVisual = MechanicVisualResolver.Resolve(visualRegistry, stepBlock, MechanicVisualPurpose.Board);
                string animationName = ResolveGiftBoxStepAnimation(stepVisual.stateChangeAnimation, currentHp);
                if (stepVisual.spinePrefab == null || string.IsNullOrEmpty(animationName))
                {
                    Finish(spineVisuals.TryGetValue(key, out var fallback) ? fallback : null);
                    return;
                }

                var instance = GetOrCreateSpineVisual(
                    key,
                    request.x,
                    request.y,
                    stepBlock,
                    stepVisual,
                    $"MechanicBaseSpine_{request.x}_{request.y}_{request.type}",
                    8,
                    -0.2f,
                    localPos,
                    width,
                    height);

                if (instance == null)
                {
                    Finish(null);
                    return;
                }

                string effectAnimation = ResolveGiftBoxStepEffect(stepVisual.stateChangeAnimation, currentHp);
                if (!string.IsNullOrEmpty(effectAnimation))
                {
                    ResolveRenderLayer(stepBlock, MechanicRenderPurpose.StateEffect, out int effectSortingOrder, out float effectZOffset, out _);
                    PlayTemporarySpineEffect(
                        stepVisual,
                        effectAnimation,
                        $"MechanicGiftBoxEffect_{request.x}_{request.y}_{currentHp}",
                        localPos,
                        width,
                        height,
                        effectSortingOrder,
                        effectZOffset,
                        null);
                }

                instance.isPlayingAction = true;
                instance.isPlayingPreviewTip = false;
                int actionToken = ++instance.actionToken;
                instance.variant = currentHp;
                instance.hp = currentHp;
                instance.state = currentHp;
                MechanicAnimationRequest stepRequest = request;
                stepRequest.fromVariant = currentHp;
                stepRequest.toVariant = Mathf.Max(1, currentHp - 1);
                stepRequest.hp = currentHp;
                stepRequest.toHp = Mathf.Max(0, currentHp - 1);
                PlayMechanicAudio(
                    stepRequest,
                    animationName,
                    localPos,
                    MechanicAudioTrigger.AnimationStart);
                PlayOnceWithMechanicAudioTimeline(
                    instance.player,
                    stepRequest,
                    animationName,
                    localPos,
                    CreateMechanicAudioEventHandler(
                        stepRequest,
                        animationName,
                        localPos,
                        onEvent),
                    () =>
                {
                    if (instance.gameObject == null || instance.actionToken != actionToken)
                    {
                        return;
                    }

                    instance.isPlayingAction = false;
                    currentHp--;
                    PlayStep();
                });
            }

            PlayStep();
        }

        private void PlayPipeTapHitAnimationRequest(
            MechanicAnimationRequest request,
            MechanicBlock fromBlock,
            MechanicResolvedVisual fromVisual,
            string animationName,
            Vector3 localPos,
            int width,
            int height,
            Action onComplete)
        {
            string key = MakeSpineKey(request.x, request.y, request.type);
            ResolveRenderLayer(
                fromBlock,
                MechanicRenderPurpose.InteractionEffect,
                out int sortingOrder,
                out float zOffset,
                out string objectPrefix);
            var instance = GetOrCreateSpineVisual(
                key,
                request.x,
                request.y,
                fromBlock,
                fromVisual,
                $"{objectPrefix}_{request.x}_{request.y}_{request.type}",
                sortingOrder,
                zOffset,
                localPos,
                width,
                height);

            if (instance == null)
            {
                onComplete?.Invoke();
                return;
            }

            PlayMechanicAudio(
                request,
                animationName,
                localPos,
                MechanicAudioTrigger.AnimationStart);

            GameObject steamObj = CreateTemporarySpineObject(
                fromVisual,
                $"MechanicPipeTapSteam_{request.x}_{request.y}",
                localPos,
                GameplaySortingOrders.StateEffect,
                StateEffectZOffset,
                "Tap_show2",
                false,
                width,
                height);
            if (steamObj != null)
            {
                steamObj.transform.localScale *= 1.2f;
                ApplyPipeRotation(steamObj.transform, fromBlock);
                var steamPlayer = steamObj.GetComponent<MechanicSpinePlayer>();
                if (steamPlayer != null)
                {
                    steamPlayer.PlayOnce("Tap_show2", () =>
                    {
                        if (steamObj != null)
                        {
                            Destroy(steamObj);
                        }
                    });
                }
            }

            instance.isPlayingAction = true;
            instance.isPlayingPreviewTip = false;
            int actionToken = ++instance.actionToken;
            PlayOnceWithMechanicAudioTimeline(
                instance.player,
                request,
                animationName,
                localPos,
                CreateMechanicAudioEventHandler(request, animationName, localPos),
                () =>
            {
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    return;
                }

                instance.isPlayingAction = false;
                RestoreBoardRenderLayer(instance, fromBlock);
                PlayIdle(instance, instance.variant, instance.hp, instance.state);
                onComplete?.Invoke();
            });
        }

        private void PlayMechanicAudio(
            MechanicAnimationRequest request,
            string animationName,
            Vector3 localPosition,
            MechanicAudioTrigger trigger,
            string eventName = null,
            float triggerTime = -1f)
        {
            if (MechanicAudioPlayer.Instance == null)
            {
                return;
            }

            Vector3 worldPosition = gridView != null
                ? gridView.transform.TransformPoint(localPosition)
                : transform.TransformPoint(localPosition);
            MechanicAudioPlayer.Instance.Play(
                request,
                animationName,
                trigger,
                worldPosition,
                eventName,
                triggerTime);
        }

        private Action<string> CreateMechanicAudioEventHandler(
            MechanicAnimationRequest request,
            string animationName,
            Vector3 localPosition,
            Action<string> next = null)
        {
            return eventName =>
            {
                PlayMechanicAudio(
                    request,
                    animationName,
                    localPosition,
                    MechanicAudioTrigger.SpineEvent,
                    eventName);
                next?.Invoke(eventName);
            };
        }

        private void StartPreviewTipAudio(
            MechanicSpineVisualInstance instance,
            string animationName)
        {
            if (instance == null
                || instance.gameObject == null
                || instance.type != MechanicBlockTypes.Pointer
                || string.IsNullOrEmpty(animationName)
                || MechanicAudioPlayer.Instance == null)
            {
                return;
            }

            var request = new MechanicAnimationRequest
            {
                type = instance.type,
                variant = instance.variant,
                fromVariant = instance.variant,
                toVariant = instance.variant,
                hp = instance.hp,
                toHp = instance.hp,
                state = instance.state,
                toState = instance.state,
                x = instance.x,
                y = instance.y,
                position = new Vector2Int(instance.x, instance.y),
                width = 1,
                height = 1,
                action = MechanicAnimationAction.PreviewTip
            };
            MechanicAudioPlayer.Instance.SetLoopActive(
                MakePreviewTipAudioOwnerKey(instance),
                request,
                animationName,
                instance.gameObject.transform.position,
                true);
        }

        private void StopPreviewTipAudio(MechanicSpineVisualInstance instance)
        {
            if (instance == null || instance.type != MechanicBlockTypes.Pointer)
            {
                return;
            }

            MechanicAudioPlayer.Instance?.SetLoopActive(
                MakePreviewTipAudioOwnerKey(instance),
                default,
                null,
                Vector3.zero,
                false);
        }

        private static string MakePreviewTipAudioOwnerKey(MechanicSpineVisualInstance instance)
        {
            return instance != null
                ? $"PointerPreviewTip:{instance.x}:{instance.y}"
                : null;
        }

        private void PlayOnceWithMechanicAudioTimeline(
            MechanicSpinePlayer player,
            MechanicAnimationRequest request,
            string animationName,
            Vector3 localPosition,
            Action<string> onEvent,
            Action onComplete,
            string timedEventName = null,
            float timedEventTime = -1f,
            float mixDurationOverride = -1f)
        {
            if (player == null)
            {
                onComplete?.Invoke();
                return;
            }

            IReadOnlyList<float> timedCueTimes =
                MechanicAudioPlayer.Instance?.GetTimedCueTimes(request, animationName);
            player.PlayOnceWithEvents(
                animationName,
                onEvent,
                onComplete,
                timedEventName,
                timedEventTime,
                timedCueTimes,
                triggerTime => PlayMechanicAudio(
                    request,
                    animationName,
                    localPosition,
                    MechanicAudioTrigger.AnimationTime,
                    triggerTime: triggerTime),
                completedNaturally =>
                {
                    if (completedNaturally)
                    {
                        PlayMechanicAudio(
                            request,
                            animationName,
                            localPosition,
                            MechanicAudioTrigger.AnimationComplete);
                    }
                },
                mixDurationOverride);
        }

        private void PlayConfiguredUiParticle(
            MechanicAnimationRequest request,
            MechanicResolvedVisual visual,
            Vector3 localPosition)
        {
            ApplyDefaultParticleBinding(request.type, ref visual);

            GameObject prefab = null;
            if (request.action == MechanicAnimationAction.StateChanged && request.hp > request.toHp)
            {
                prefab = visual.stateChangeParticlePrefab;
            }
            else if (request.action == MechanicAnimationAction.Die && request.removeAfterAnimation)
            {
                prefab = visual.dieParticlePrefab;
            }

            if (prefab == null)
            {
                return;
            }

            if (request.type == MechanicBlockTypes.CupHolder
                && request.action == MechanicAnimationAction.Die
                && request.removeAfterAnimation)
            {
                int width = Mathf.Max(1, request.width);
                int height = Mathf.Max(1, request.height);
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        Vector3 cellPosition = ResolveMechanicLocalPosition(
                            request.x + x,
                            request.y + y,
                            1,
                            1);
                        SpawnConfiguredUiParticle(
                            prefab,
                            visual,
                            cellPosition,
                            $"MechanicUiParticle_{request.type}_{request.x + x}_{request.y + y}_{request.action}",
                            request.type);
                    }
                }

                return;
            }

            SpawnConfiguredUiParticle(
                prefab,
                visual,
                localPosition,
                $"MechanicUiParticle_{request.type}_{request.x}_{request.y}_{request.action}",
                request.type);
        }

        private GameObject SpawnConfiguredUiParticle(
            GameObject prefab,
            MechanicResolvedVisual visual,
            Vector3 localPosition,
            string objectName,
            int mechanicType,
            bool primeInitialBurst = false)
        {
            if (prefab == null)
            {
                return null;
            }

            EnsureUiParticleCanvas();
            if (uiParticleRoot == null || gridView == null)
            {
                return null;
            }

            GameObject instance = Instantiate(prefab, uiParticleRoot, false);
            instance.name = objectName;

            SetUiParticlePosition(instance, localPosition, visual.particleOffset);
            float particleScale = visual.particleScale;
#if UNITY_LUNA
            // Detect imported Coffee UIParticle prefabs (RectTransform root
            // authored in 100-pixel-per-cell canvas units). Native ParticleSystem
            // prefabs already use Unity units and keep their authored scaling.
            MonoBehaviour[] particleAdapters = instance.GetComponentsInChildren<MonoBehaviour>(true);
            bool usesCoffeeUiParticle = false;
            for (int i = 0; i < particleAdapters.Length; i++)
            {
                MonoBehaviour adapter = particleAdapters[i];
                if (IsCoffeeUiParticleAdapter(adapter))
                {
                    usesCoffeeUiParticle = true;
                    break;
                }
            }

            // The exported prefab may lose the Coffee component's managed type
            // during Luna decompilation, even though its authored hierarchy is
            // still the 100-pixel UI-particle form (RectTransform root with one
            // or more ParticleSystems).
            if (!usesCoffeeUiParticle
                && instance.GetComponent<RectTransform>() != null
                && instance.GetComponentsInChildren<ParticleSystem>(true).Length > 0)
            {
                usesCoffeeUiParticle = true;
            }

            bool restoreImportedCoffeeScale = usesCoffeeUiParticle
                && (mechanicType == MechanicBlockTypes.Penguin
                    || mechanicType == MechanicBlockTypes.CupHolder);
#endif
            if (instance.transform is RectTransform rectTransform)
            {
                rectTransform.localScale = Vector3.one * particleScale;
            }
            else
            {
                instance.transform.localScale = Vector3.one * particleScale;
            }

            instance.SetActive(true);
#if UNITY_LUNA
            // Coffee UIParticle is present in the Luna export and continuously
            // disables ParticleSystemRenderer components so it can bake them into
            // a Canvas mesh. That renderer path is not reliable in Luna WebGL.
            // Disable the UI adapter first; its OnDisable restores the authored
            // native renderers, which are then sorted and played below.
            for (int i = 0; i < particleAdapters.Length; i++)
            {
                MonoBehaviour adapter = particleAdapters[i];
                if (IsCoffeeUiParticleAdapter(adapter))
                {
                    adapter.enabled = false;
                }
            }

            // Disabling UIParticle restores the authored native renderers, but
            // its CanvasRenderer can still retain the mesh produced during
            // OnEnable. Clear that stale UI mesh or Luna keeps drawing the
            // InternalErrorShader rectangle over the bulb.
            if (usesCoffeeUiParticle)
            {
                CanvasRenderer[] staleCanvasRenderers =
                    instance.GetComponentsInChildren<CanvasRenderer>(true);
                for (int i = 0; i < staleCanvasRenderers.Length; i++)
                {
                    if (staleCanvasRenderers[i] != null)
                    {
                        staleCanvasRenderers[i].Clear();
                    }
                }
            }
#endif
            ParticleSystem[] particleSystems = instance.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particleSystems.Length; i++)
            {
                ParticleSystem particleSystem = particleSystems[i];
                if (particleSystem == null)
                {
                    continue;
                }

#if UNITY_LUNA
                // Several imported UIParticle child systems are authored with
                // Local scaling. Native ParticleSystemRenderer then ignores the
                // canvas/root correction and emits multi-cell or full-screen
                // fragments (most visible on the penguin landing burst). For
                // Coffee-style prefabs only, force the native Luna fallback to
                // inherit the complete hierarchy so the emitted size matches
                // the Editor's Canvas rendering. Native unit-sized prefabs keep
                // their authored scaling mode.
                if (usesCoffeeUiParticle)
                {
                    ParticleSystem.MainModule main = particleSystem.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }

                if (restoreImportedCoffeeScale
                    && particleSystem.transform != instance.transform)
                {
                    // Restore Coffee's persisted m_Scale3D on each child system,
                    // not on the prefab root. Scaling the root would also multiply
                    // the authored +/-25 emitter offsets and push the burst away
                    // from the penguin; child-local scaling restores particle size
                    // while keeping those emitter positions unchanged.
                    particleSystem.transform.localScale *= LunaCoffeeUiParticleScale;
                }

                ParticleSystemRenderer particleRenderer = particleSystem.GetComponent<ParticleSystemRenderer>();
                if (particleRenderer != null)
                {
                    // Coffee UIParticle prefabs keep a root ParticleSystem as an
                    // emitter/controller. Its native renderer is intentionally
                    // authored without a material and must stay disabled. Enabling
                    // it in the Luna fallback makes Unity use the InternalErrorShader,
                    // which is the magenta rectangle seen around the light bulb.
                    Material[] particleMaterials = particleRenderer.sharedMaterials;
                    bool hasUsableParticleMaterial = false;
                    if (particleMaterials != null)
                    {
                        for (int materialIndex = 0; materialIndex < particleMaterials.Length; materialIndex++)
                        {
                            if (particleMaterials[materialIndex] != null)
                            {
                                hasUsableParticleMaterial = true;
                                break;
                            }
                        }
                    }

                    if (!hasUsableParticleMaterial)
                    {
                        particleRenderer.enabled = false;
                        continue;
                    }

                    particleRenderer.enabled = true;
                    // light_dead is authored as several independent systems:
                    // glass shards use order 0 while the two glow systems use
                    // order 100. Flattening all of them to 500 made equal-order
                    // native renderers race in Luna, so a bright glow could be
                    // drawn without the shards. Offset the authored order into
                    // the destroy-effect band instead of erasing it.
                    particleRenderer.sortingOrder = GameplaySortingOrders.DestroyEffect
                        + particleRenderer.sortingOrder;
                }
#endif
#if UNITY_LUNA
                // We already iterate every ParticleSystem explicitly. Do not
                // recursively clear/play descendants here: doing so restarts
                // the same child systems multiple times and makes independent
                // light_dead shard/glow systems race in Luna.
                // Luna only exposes the parameterless Clear bridge. Its native
                // implementation clears this system itself (not descendants),
                // which is exactly what this explicit loop needs.
                particleSystem.Clear();
                particleSystem.Play(false);

                if (primeInitialBurst)
                {
                    // Luna evaluates a time-zero burst only from ParticleSystem
                    // update. On a slow WebGL frame, a one-second non-looping
                    // system can cross its duration before that evaluation and
                    // emit zero shards. Advance this authored burst by a tiny,
                    // deterministic step now, then resume without resetting it.
                    particleSystem.Simulate(0.001f, false, false, true);
                    particleSystem.Play(false);
                }
#else
                particleSystem.Clear(true);
                particleSystem.Play(true);
#endif
            }

            Destroy(instance, Mathf.Max(0.1f, visual.particleDuration));
            return instance;
        }

#if UNITY_LUNA
        private void HandleCupHolderLightRemoved(Vector2Int position, int variant)
        {
            if (clearedForWin || gridView == null || visualRegistry == null)
            {
                return;
            }

            var lightBlock = MechanicBlockDefs.CreateRuntimeBlock(
                MechanicBlockTypes.CupHolder,
                Mathf.Max(1, variant));
            lightBlock.visualVariant = Mathf.Max(1, variant);
            MechanicResolvedVisual particleVisual = MechanicVisualResolver.Resolve(
                visualRegistry,
                lightBlock,
                MechanicVisualPurpose.Board);
            ApplyDefaultParticleBinding(MechanicBlockTypes.CupHolder, ref particleVisual);
            if (particleVisual.itemDieParticlePrefab == null)
            {
                return;
            }

            SpawnConfiguredUiParticle(
                particleVisual.itemDieParticlePrefab,
                particleVisual,
                ResolveMechanicLocalPosition(position.x, position.y, 1, 1),
                $"MechanicCupHolderLightParticle_{position.x}_{position.y}",
                MechanicBlockTypes.CupHolder,
                true);
        }
#endif

        private void SetUiParticlePosition(
            GameObject instance,
            Vector3 localPosition,
            Vector2 particleOffset)
        {
            if (instance == null || gridView == null)
            {
                return;
            }

            float canvasScale = Mathf.Max(0.0001f, gridView.CellSize / 100f);
            Vector3 offset = new Vector3(
                particleOffset.x * gridView.CellSize,
                particleOffset.y * gridView.CellSize,
                0f);
            Vector3 canvasPosition = (localPosition + offset) / canvasScale;
            if (instance.transform is RectTransform rectTransform)
            {
                rectTransform.anchoredPosition3D = canvasPosition;
            }
            else
            {
                instance.transform.localPosition = canvasPosition;
            }
        }

        private void RemoveUiParticleBoneFollow(GameObject particle)
        {
            for (int i = uiParticleBoneFollows.Count - 1; i >= 0; i--)
            {
                UiParticleBoneFollow follow = uiParticleBoneFollows[i];
                if (follow == null || follow.particle == null || follow.particle == particle)
                {
                    uiParticleBoneFollows.RemoveAt(i);
                }
            }
        }

        private void ApplyDefaultParticleBinding(int type, ref MechanicResolvedVisual visual)
        {
            if (visualRegistry == null
                || !visualRegistry.TryGetBinding(type, 1, out MechanicVisualBinding defaultBinding)
                || defaultBinding == null)
            {
                return;
            }

            if (visual.stateChangeParticlePrefab == null)
            {
                visual.stateChangeParticlePrefab = defaultBinding.stateChangeParticlePrefab;
            }

            if (visual.dieParticlePrefab == null)
            {
                visual.dieParticlePrefab = defaultBinding.dieParticlePrefab;
            }

            if (visual.itemDieParticlePrefab == null)
            {
                visual.itemDieParticlePrefab = defaultBinding.itemDieParticlePrefab;
            }

            if (visual.collectionGetParticlePrefab == null)
            {
                visual.collectionGetParticlePrefab = defaultBinding.collectionGetParticlePrefab;
            }

            if (visual.deathEventParticlePrefab == null)
            {
                visual.deathEventParticlePrefab = defaultBinding.deathEventParticlePrefab;
            }

            if (string.IsNullOrEmpty(visual.deathParticleEventName))
            {
                visual.deathParticleEventName = defaultBinding.deathParticleEventName;
            }

            if (string.IsNullOrEmpty(visual.particleAnchorBoneName))
            {
                visual.particleAnchorBoneName = defaultBinding.particleAnchorBoneName;
            }

            if (visual.particleDuration <= 0f)
            {
                visual.particleDuration = defaultBinding.particleDuration > 0f
                    ? defaultBinding.particleDuration
                    : 2f;
            }

            if (visual.particleScale <= 0f)
            {
                visual.particleScale = defaultBinding.particleScale > 0f
                    ? defaultBinding.particleScale
                    : 1f;
            }
        }

        private void EnsureUiParticleCanvas()
        {
            if (uiParticleRoot != null || gridView == null)
            {
                return;
            }

#if UNITY_LUNA
            // Native ParticleSystemRenderer children must not sit below a Canvas
            // in Luna. Keep the same 100-pixel authoring coordinate system with a
            // plain RectTransform root.
            var canvasObject = new GameObject(
                "MechanicLunaParticleRoot",
                typeof(RectTransform));
#else
            var canvasObject = new GameObject(
                "MechanicUiParticleCanvas",
                typeof(RectTransform),
                typeof(Canvas));
#endif
            uiParticleRoot = canvasObject.GetComponent<RectTransform>();
            uiParticleRoot.SetParent(transform, false);
            uiParticleRoot.anchorMin = new Vector2(0.5f, 0.5f);
            uiParticleRoot.anchorMax = new Vector2(0.5f, 0.5f);
            uiParticleRoot.pivot = new Vector2(0.5f, 0.5f);
            uiParticleRoot.sizeDelta = new Vector2(
                Mathf.Max(1, gridView.Chessboard?.Config?.Width ?? 1) * 100f,
                Mathf.Max(1, gridView.Chessboard?.Config?.Height ?? 1) * 100f);
            uiParticleRoot.localPosition = new Vector3(0f, 0f, DestroyEffectZOffset);
            uiParticleRoot.localRotation = Quaternion.identity;
            uiParticleRoot.localScale = Vector3.one * Mathf.Max(0.0001f, gridView.CellSize / 100f);

            uiParticleCanvas = canvasObject.GetComponent<Canvas>();
#if !UNITY_LUNA
            uiParticleCanvas.renderMode = RenderMode.WorldSpace;
            uiParticleCanvas.overrideSorting = true;
            uiParticleCanvas.sortingOrder = GameplaySortingOrders.DestroyEffect;
            uiParticleCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            uiParticleCanvas.worldCamera = Camera.main;
#endif
        }

        private static string ResolveGiftBoxStepAnimation(string config, int hp)
        {
            string entry = FindGiftBoxHpEntry(config, hp);
            if (string.IsNullOrEmpty(entry))
            {
                return $"dead{hp}";
            }

            int separator = entry.IndexOf('|');
            string animationName = separator >= 0 ? entry.Substring(0, separator) : entry;
            return string.IsNullOrWhiteSpace(animationName) ? $"dead{hp}" : animationName.Trim();
        }

        private static string ResolveGiftBoxStepEffect(string config, int hp)
        {
            string entry = FindGiftBoxHpEntry(config, hp);
            if (string.IsNullOrEmpty(entry))
            {
                return null;
            }

            string[] parts = entry.Split('|');
            for (int i = 1; i < parts.Length; i++)
            {
                string part = parts[i];
                if (string.IsNullOrWhiteSpace(part))
                {
                    continue;
                }

                string trimmed = part.Trim();
                if (!trimmed.StartsWith("effect=", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return ChooseSlashSeparatedCandidate(trimmed.Substring("effect=".Length));
            }

            return null;
        }

        private static string FindGiftBoxHpEntry(string config, int hp)
        {
            if (string.IsNullOrWhiteSpace(config))
            {
                return null;
            }

            string prefix = hp.ToString() + ":";
            int start = config.IndexOf(prefix, StringComparison.Ordinal);
            while (start >= 0)
            {
                if (start == 0 || config[start - 1] == ';')
                {
                    start += prefix.Length;
                    int end = config.IndexOf(';', start);
                    string entry = end >= 0 ? config.Substring(start, end - start) : config.Substring(start);
                    return string.IsNullOrWhiteSpace(entry) ? null : entry.Trim();
                }

                start = config.IndexOf(prefix, start + prefix.Length, StringComparison.Ordinal);
            }

            return null;
        }

        private static string ChooseSlashSeparatedCandidate(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            string[] parts = value.Split('/');
            int validCount = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(parts[i]))
                {
                    validCount++;
                }
            }

            if (validCount == 0)
            {
                return null;
            }

            int selected = UnityEngine.Random.Range(0, validCount);
            for (int i = 0; i < parts.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(parts[i]))
                {
                    continue;
                }

                if (selected == 0)
                {
                    string candidate = parts[i].Trim();
                    int entrySeparator = candidate.IndexOf(';');
                    if (entrySeparator >= 0)
                    {
                        candidate = candidate.Substring(0, entrySeparator).Trim();
                    }

                    return string.IsNullOrWhiteSpace(candidate) ? null : candidate;
                }

                selected--;
            }

            return null;
        }

        private void PlayLayeredClickAnimationRequest(
            MechanicAnimationRequest request,
            MechanicResolvedVisual fromVisual,
            string animationName,
            string key,
            Vector3 localPos,
            int width,
            int height,
            Action onComplete)
        {
            if (IsSpineActionPlaying(key))
            {
                onComplete?.Invoke();
                return;
            }

            int pending = 0;
            bool completed = false;
            void CompleteOne()
            {
                pending--;
                if (pending <= 0 && !completed)
                {
                    completed = true;
                    onComplete?.Invoke();
                }
            }

            void AddTemporaryEffect(
                string effectAnimation,
                string objectName,
                Vector3 effectLocalPos,
                int effectWidth,
                int effectHeight,
                int sortingOrder,
                float zOffset)
            {
                if (string.IsNullOrEmpty(effectAnimation))
                {
                    return;
                }

                PlayTemporarySpineEffect(
                    fromVisual,
                    effectAnimation,
                    objectName,
                    effectLocalPos,
                    effectWidth,
                    effectHeight,
                    sortingOrder,
                    zOffset,
                    CompleteOne,
                    CreateMechanicAudioEventHandler(
                        request,
                        effectAnimation,
                        effectLocalPos),
                    request);
            }

            string overlayEffectAnimation = fromVisual.clickOverlayEffectAnimation;
            bool playClickOnTargetBoxItem = request.type == MechanicBlockTypes.TargetBox && request.hp == 1;
            string clickEffectAnimation = playClickOnTargetBoxItem ? null : animationName;
            var requestBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, request.variant);
            ResolveRenderLayer(requestBlock, MechanicRenderPurpose.StateEffect, out int effectSortingOrder, out float effectZOffset, out _);
            if (!string.IsNullOrEmpty(overlayEffectAnimation))
            {
                pending++;
            }

            if (!string.IsNullOrEmpty(clickEffectAnimation))
            {
                pending++;
            }

            if (playClickOnTargetBoxItem)
            {
                pending++;
                if (!TryPlayTargetBoxItemClick(request, animationName, CompleteOne))
                {
                    pending--;
                }
            }

            if (pending == 0)
            {
                onComplete?.Invoke();
                return;
            }

            AddTemporaryEffect(
                overlayEffectAnimation,
                $"MechanicClickOverlayEffect_{request.x}_{request.y}_{request.type}",
                localPos,
                width,
                height,
                effectSortingOrder,
                effectZOffset);

            AddTemporaryEffect(
                clickEffectAnimation,
                $"MechanicClickEffect_{request.position.x}_{request.position.y}_{request.type}",
                localPos,
                width,
                height,
                effectSortingOrder + 1,
                effectZOffset - 0.01f);

        }

        private bool TryPlayTargetBoxItemClick(MechanicAnimationRequest request, string animationName, Action onComplete)
        {
            if (request.ownerId <= 0
                || request.position.x < 0
                || request.position.y < 0
                || string.IsNullOrEmpty(animationName))
            {
                return false;
            }

            string itemKey = MakeTargetBoxItemSpineKey(request.ownerId, request.position.x, request.position.y);
            if (!spineVisuals.TryGetValue(itemKey, out var instance)
                || instance == null
                || instance.gameObject == null
                || instance.isPlayingAction)
            {
                return false;
            }

            instance.sortingOrder = GameplaySortingOrders.CoveredContentDestroyEffect;
            instance.zOffset = DestroyEffectZOffset - 0.005f;
            instance.player.SetSortingOrder(instance.sortingOrder);
            Vector3 actionPosition = instance.gameObject.transform.localPosition;
            actionPosition.z = instance.zOffset;
            instance.gameObject.transform.localPosition = actionPosition;

            instance.isPlayingAction = true;
            instance.isPlayingPreviewTip = false;
            int actionToken = ++instance.actionToken;
            Vector3 itemLocalPosition = ResolveMechanicLocalPosition(
                request.position.x,
                request.position.y,
                1,
                1);
            PlayOnceWithMechanicAudioTimeline(
                instance.player,
                request,
                animationName,
                itemLocalPosition,
                CreateMechanicAudioEventHandler(
                    request,
                    animationName,
                    itemLocalPosition),
                () =>
            {
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    return;
                }

                instance.isPlayingAction = false;
                if (!IsTargetBoxItemStillPresent(request.ownerId, request.position.x, request.position.y))
                {
                    DestroySpineVisual(itemKey);
                    onComplete?.Invoke();
                    return;
                }

                instance.sortingOrder = GameplaySortingOrders.MechanicContent;
                instance.zOffset = ContentZOffset;
                instance.player.SetSortingOrder(instance.sortingOrder);
                Vector3 idlePosition = instance.gameObject.transform.localPosition;
                idlePosition.z = instance.zOffset;
                instance.gameObject.transform.localPosition = idlePosition;
                instance.player.Play(TargetBoxItemIdleAnimation, true);
                onComplete?.Invoke();
            });
            return true;
        }

        private bool TryPlayCupHolderLightClick(MechanicAnimationRequest request, Action onComplete)
        {
            if (request.ownerId <= 0
                || request.position.x < 0
                || request.position.y < 0)
            {
                return false;
            }

            string itemKey = MakeCupHolderLightSpineKey(request.ownerId, request.position.x, request.position.y);
            if (!spineVisuals.TryGetValue(itemKey, out var instance)
                || instance == null
                || instance.gameObject == null
                || instance.isPlayingAction)
            {
                return false;
            }

            instance.isPlayingAction = true;
            instance.isPlayingPreviewTip = false;
            int actionToken = ++instance.actionToken;
            Vector3 lightLocalPosition = ResolveMechanicLocalPosition(
                request.position.x,
                request.position.y,
                1,
                1);
            PlayOnceWithMechanicAudioTimeline(
                instance.player,
                request,
                CupHolderLightClickAnimation,
                lightLocalPosition,
                CreateMechanicAudioEventHandler(
                    request,
                    CupHolderLightClickAnimation,
                    lightLocalPosition),
                () =>
            {
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    return;
                }

                instance.isPlayingAction = false;
                if (!IsCupHolderLightStillPresent(request.ownerId, request.position.x, request.position.y))
                {
                    DestroySpineVisual(itemKey);
                    onComplete?.Invoke();
                    return;
                }

                instance.player.Play(CupHolderLightIdleAnimation, true);
                onComplete?.Invoke();
            });
            return true;
        }

        private bool IsTargetBoxItemStillPresent(int ownerId, int cellX, int cellY)
        {
            if (runtime == null || ownerId <= 0)
            {
                return false;
            }

            foreach (var entity in runtime.MultiCellEntities)
            {
                if (entity == null || entity.id != ownerId || entity.targetBoxItems == null)
                {
                    continue;
                }

                int localX = cellX - entity.anchorX;
                int localY = cellY - entity.anchorY;
                return localX >= 0
                    && localX < entity.width
                    && localY >= 0
                    && localY < entity.height
                    && entity.targetBoxItems[localX, localY];
            }

            return false;
        }

        private bool IsCupHolderLightStillPresent(int ownerId, int cellX, int cellY)
        {
            if (runtime == null || ownerId <= 0)
            {
                return false;
            }

            foreach (var entity in runtime.MultiCellEntities)
            {
                if (entity == null || entity.id != ownerId || entity.cupHolderCups == null)
                {
                    continue;
                }

                int localX = cellX - entity.anchorX;
                int localY = cellY - entity.anchorY;
                return localX >= 0
                    && localX < entity.width
                    && localY >= 0
                    && localY < entity.height
                    && entity.cupHolderCups[localX, localY];
            }

            return false;
        }

        private void PlayRelocateAnimationRequest(
            MechanicAnimationRequest request,
            MechanicBlock fromBlock,
            MechanicResolvedVisual fromVisual,
            string animationName,
            string fromKey,
            Vector3 fromLocalPos,
            int width,
            int height,
            Action onComplete)
        {
            if (request.targetX < 0 || request.targetY < 0)
            {
                onComplete?.Invoke();
                return;
            }

            int resolvedTargetX = request.targetX;
            int resolvedTargetY = request.targetY;
            Vector3 targetLocalPos = ResolveMechanicLocalPosition(resolvedTargetX, resolvedTargetY, width, height);
            string targetKey = MakeSpineKey(resolvedTargetX, resolvedTargetY, request.type);
            if (targetKey != fromKey)
            {
                DestroySpineVisual(targetKey);
            }
            ResolveRenderLayer(
                fromBlock,
                MechanicRenderPurpose.Movement,
                out int sortingOrder,
                out float zOffset,
                out string objectPrefix);

            var instance = GetOrCreateSpineVisual(
                fromKey,
                request.x,
                request.y,
                fromBlock,
                fromVisual,
                $"{objectPrefix}_{request.x}_{request.y}_{request.type}",
                sortingOrder,
                zOffset,
                fromLocalPos,
                width,
                height);

            if (instance == null)
            {
                if (request.type == MechanicBlockTypes.Gopher && request.ownerId > 0)
                {
                    runtime?.CommitGopherRelocation(
                        request.ownerId,
                        new Vector2Int(resolvedTargetX, resolvedTargetY),
                        out _);
                }

                onComplete?.Invoke();
                return;
            }

            bool switched = false;
            void SwitchToTarget()
            {
                if (switched || instance.gameObject == null)
                {
                    return;
                }

                if (request.type == MechanicBlockTypes.Gopher
                    && request.ownerId > 0
                    && runtime != null
                    && runtime.CommitGopherRelocation(
                        request.ownerId,
                        new Vector2Int(resolvedTargetX, resolvedTargetY),
                        out Vector2Int committedTarget))
                {
                    resolvedTargetX = committedTarget.x;
                    resolvedTargetY = committedTarget.y;
                    targetLocalPos = ResolveMechanicLocalPosition(
                        resolvedTargetX,
                        resolvedTargetY,
                        width,
                        height);
                    string committedTargetKey = MakeSpineKey(
                        resolvedTargetX,
                        resolvedTargetY,
                        request.type);
                    if (committedTargetKey != targetKey)
                    {
                        DestroySpineVisual(committedTargetKey);
                        targetKey = committedTargetKey;
                    }
                }

                switched = true;
                spineVisuals.Remove(fromKey);
                spineVisuals[targetKey] = instance;
                instance.key = targetKey;
                instance.x = resolvedTargetX;
                instance.y = resolvedTargetY;
                instance.gameObject.name = $"{objectPrefix}_{resolvedTargetX}_{resolvedTargetY}_{request.type}";
                instance.gameObject.transform.localPosition = targetLocalPos + new Vector3(0f, 0f, instance.zOffset);
            }

            instance.isPlayingAction = true;
            instance.isPlayingPreviewTip = false;
            int actionToken = ++instance.actionToken;
            instance.variant = request.variant;
            instance.hp = request.hp;
            instance.state = request.state;
            string switchEvent = string.IsNullOrEmpty(fromVisual.relocateSwitchEvent) ? "fly" : fromVisual.relocateSwitchEvent;
            PlayOnceWithMechanicAudioTimeline(
                instance.player,
                request,
                animationName,
                fromLocalPos,
                eventName =>
                {
                    PlayMechanicAudio(
                        request,
                        animationName,
                        fromLocalPos,
                        MechanicAudioTrigger.SpineEvent,
                        eventName);
                    if (eventName == switchEvent)
                    {
                        SwitchToTarget();
                    }
                },
                () =>
            {
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    if (!switched
                        && request.type == MechanicBlockTypes.Gopher
                        && request.ownerId > 0)
                    {
                        runtime?.CommitGopherRelocation(
                            request.ownerId,
                            new Vector2Int(resolvedTargetX, resolvedTargetY),
                            out _);
                    }

                    onComplete?.Invoke();
                    return;
                }

                SwitchToTarget();
                instance.isPlayingAction = false;
                int idleHp = request.toHp > 0 ? request.toHp : request.hp;
                int idleState = request.toState > 0 ? request.toState : request.state;
                int idleVariant = request.toVariant > 0 ? request.toVariant : request.variant;
                if (!RestoreLayeredIdleIfNeeded(request, targetKey, targetLocalPos, width, height, idleVariant, idleHp, idleState))
                {
                    var idleBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, idleVariant);
                    idleBlock.hp = idleHp;
                    idleBlock.state = idleState;
                    idleBlock.visualVariant = idleVariant;
                    idleBlock.color = request.color;
                    RestoreBoardRenderLayer(instance, idleBlock);
                    PlayIdle(instance, idleVariant, idleHp, idleState);
                }
                onComplete?.Invoke();
            });
        }

        private void PlayStateChangeOverlayEffect(
            MechanicAnimationRequest request,
            MechanicResolvedVisual fromVisual,
            string animationName,
            string key,
            Vector3 localPos,
            int width,
            int height,
            int toVariant,
            Action onComplete)
        {
            var toBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, toVariant);
            toBlock.hp = request.toHp > 0 ? request.toHp : request.hp;
            toBlock.state = request.toState > 0 ? request.toState : request.state;
            toBlock.visualVariant = toVariant;
            ResolveRenderLayer(
                toBlock,
                MechanicRenderPurpose.StateEffect,
                out int sortingOrder,
                out float zOffset,
                out _);

            PlayTemporarySpineEffect(
                fromVisual,
                animationName,
                $"MechanicStateEffect_{request.x}_{request.y}_{request.type}",
                localPos,
                width,
                height,
                sortingOrder,
                zOffset,
                onComplete,
                CreateMechanicAudioEventHandler(
                    request,
                    animationName,
                    localPos),
                request);
        }

        private bool RestoreLayeredIdleIfNeeded(
            MechanicAnimationRequest request,
            string actionKey,
            Vector3 localPos,
            int width,
            int height,
            int idleVariant,
            int idleHp,
            int idleState)
        {
            var idleBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, idleVariant);
            idleBlock.hp = idleHp;
            idleBlock.state = idleState;
            idleBlock.visualVariant = idleVariant;
            ResolveRenderLayer(idleBlock, out int sortingOrder, out float zOffset, out string objectPrefix);
            var idleVisual = MechanicVisualResolver.Resolve(visualRegistry, idleBlock, MechanicVisualPurpose.Board);
            if (idleVisual.spinePrefab == null || !TryGetIdleLayerAnimations(idleVisual, out string[] layerAnimations))
            {
                return false;
            }

            DestroySpineVisual(actionKey);
            DrawSpineVisualLayers(
                actionKey,
                request.x,
                request.y,
                idleBlock,
                idleVisual,
                $"{objectPrefix}_{request.x}_{request.y}_{request.type}",
                sortingOrder,
                zOffset,
                localPos,
                width,
                height,
                layerAnimations);
            return true;
        }

        private void PlayTemporarySpineEffect(
            MechanicResolvedVisual visual,
            string animationName,
            string objectName,
            Vector3 localPos,
            int width,
            int height,
            int sortingOrder,
            float zOffset,
            Action onComplete,
            Action<string> onEvent = null,
            MechanicAnimationRequest? audioRequest = null)
        {
            if (visual.spinePrefab == null || string.IsNullOrEmpty(animationName))
            {
                onComplete?.Invoke();
                return;
            }

            var effectObj = Instantiate(visual.spinePrefab, gridView.transform, false);
            effectObj.name = objectName;
            effectObj.transform.localPosition = localPos + new Vector3(visual.spineOffset.x, visual.spineOffset.y, zOffset);
            transientSpineObjects.Add(effectObj);

            var player = effectObj.GetComponent<MechanicSpinePlayer>();
            if (player == null)
            {
                player = effectObj.AddComponent<MechanicSpinePlayer>();
            }

            player.SetSortingOrder(sortingOrder);
            // Effects can change their bounds in the first animation frame.
            // Measure that pose instead of the authored setup pose so the
            // effect remains constrained to the same board cell as the
            // special element that triggered it.
            player.Play(animationName, false);
            Vector2 fitSize = ResolveMechanicFitSize(width, height);
            player.FitToSize(
                fitSize.x,
                fitSize.y,
                visual.preserveSpineAspect,
                MechanicSpineFitBoundsSource.CurrentPose);
            ApplyConfiguredSpineScale(effectObj.transform, visual.spineScale);
            bool effectFinished = false;
            void FinishEffect()
            {
                if (effectFinished)
                {
                    return;
                }

                effectFinished = true;
                DestroyTransientSpineObject(effectObj);
                onComplete?.Invoke();
            }

            StartCoroutine(CompleteTransientSpineAfterDelay(
                effectObj,
                TransientSpineSafetyTimeout,
                FinishEffect));

            if (audioRequest.HasValue)
            {
                PlayOnceWithMechanicAudioTimeline(
                    player,
                    audioRequest.Value,
                    animationName,
                    localPos,
                    onEvent,
                    FinishEffect);
            }
            else
            {
                player.PlayOnceWithEvents(animationName, onEvent, FinishEffect);
            }

            AlignSpinePlayerBoneToLocalPosition(
                player,
                effectObj,
                visual.anchorBoneName,
                localPos + new Vector3(visual.spineOffset.x, visual.spineOffset.y, zOffset));
        }

        private static bool ShouldReleaseVisualStateOverrideAtAnimationStart(MechanicAnimationRequest request)
        {
            return (request.type == MechanicBlockTypes.FruitBasket
                    || request.type == MechanicBlockTypes.TargetBox)
                && request.action == MechanicAnimationAction.StateChanged
                && !request.removeAfterAnimation;
        }

        public void PlayBoardScatterSpines(
            int sourceX,
            int sourceY,
            int sourceWidth,
            int sourceHeight,
            IReadOnlyList<Vector2Int> targetCells,
            MechanicBlock visualBlock,
            string targetAnimation,
            string flyAnimation,
            string boardLandAnimation,
            string sizeReferenceAnimation,
            Action<IReadOnlyList<Vector2Int>> onLanded,
            Action onComplete)
        {
            if (gridView == null || visualRegistry == null || targetCells == null || targetCells.Count == 0 || visualBlock == null)
            {
                onLanded?.Invoke(targetCells);
                onComplete?.Invoke();
                return;
            }

            var visual = MechanicVisualResolver.Resolve(visualRegistry, visualBlock, MechanicVisualPurpose.Board);
            if (visual.spinePrefab == null)
            {
                onLanded?.Invoke(targetCells);
                onComplete?.Invoke();
                return;
            }

            Vector3 sourceLocalPos = ResolveMechanicLocalPosition(
                sourceX,
                sourceY,
                Mathf.Max(1, sourceWidth),
                Mathf.Max(1, sourceHeight));
            var spawnedObjects = new List<GameObject>();
            int pending = targetCells.Count;
            bool landed = false;

            void FinishOne()
            {
                pending--;
                if (pending > 0)
                {
                    return;
                }

                if (!landed)
                {
                    landed = true;
                    onLanded?.Invoke(targetCells);
                }

                for (int i = 0; i < spawnedObjects.Count; i++)
                {
                    if (spawnedObjects[i] != null)
                    {
                        Destroy(spawnedObjects[i]);
                    }
                }

                onComplete?.Invoke();
            }

            for (int i = 0; i < targetCells.Count; i++)
            {
                Vector2Int target = targetCells[i];
                Vector3 targetLocalPos = gridView.GetCellWorldPosition(target.x, target.y);
                ResolveRenderLayer(visualBlock, MechanicRenderPurpose.StateEffect, out int targetSortingOrder, out float targetZOffset, out _);
                ResolveRenderLayer(visualBlock, MechanicRenderPurpose.Fly, out int flySortingOrder, out float flyZOffset, out _);
                GameObject targetObj = CreateTemporarySpineObject(
                    visual,
                    $"MechanicScatterTarget_{target.x}_{target.y}",
                    targetLocalPos,
                    targetSortingOrder,
                    targetZOffset,
                    targetAnimation,
                    true,
                    1,
                    1,
                    MechanicSpineFitBoundsSource.CurrentPose,
                    true);
                if (targetObj != null)
                {
                    spawnedObjects.Add(targetObj);
                }

                GameObject catObj = CreateTemporarySpineObject(
                    visual,
                    $"MechanicScatterFly_{sourceX}_{sourceY}_{i}",
                    sourceLocalPos,
                    flySortingOrder,
                    flyZOffset,
                    flyAnimation,
                    true,
                    1,
                    1,
                    MechanicSpineFitBoundsSource.CurrentPose,
                    true,
                    sizeReferenceAnimation);
                if (catObj == null)
                {
                    FinishOne();
                    continue;
                }

                spawnedObjects.Add(catObj);
                var player = catObj.GetComponent<MechanicSpinePlayer>();
                float distance = Vector3.Distance(sourceLocalPos, targetLocalPos);
                float duration = Mathf.Clamp(distance * 0.08f, 0.18f, 0.55f);
                catObj.transform
                    .DOLocalMove(targetLocalPos + new Vector3(0f, 0f, flyZOffset), duration)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() =>
                    {
                        if (targetObj != null)
                        {
                            Destroy(targetObj);
                        }

                        if (player != null && !string.IsNullOrEmpty(boardLandAnimation))
                        {
                            player.PlayOnce(boardLandAnimation, FinishOne);
                        }
                        else
                        {
                            FinishOne();
                        }
                    });
            }
        }

        public void PlayBlockGroupScatter(
            int sourceX,
            int sourceY,
            int sourceWidth,
            int sourceHeight,
            IReadOnlyList<Vector2Int> targetCells,
            IReadOnlyList<int> blockVariants,
            string targetAnimation,
            string flyAnimation,
            bool clockwise,
            Action<IReadOnlyList<Vector2Int>> onLanded,
            Action onComplete)
        {
            if (gridView == null || visualRegistry == null || targetCells == null || targetCells.Count == 0 || blockVariants == null)
            {
                onLanded?.Invoke(targetCells);
                onComplete?.Invoke();
                return;
            }

            Vector3 sourceLocalPos = ResolveMechanicLocalPosition(
                sourceX,
                sourceY,
                Mathf.Max(1, sourceWidth),
                Mathf.Max(1, sourceHeight));
            var blockGroup = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.BlockGroup, 1);
            var blockGroupVisual = MechanicVisualResolver.Resolve(visualRegistry, blockGroup, MechanicVisualPurpose.Board);
            var spawnedObjects = new List<GameObject>();
            int count = Mathf.Min(targetCells.Count, blockVariants.Count);
            int pending = count;
            bool landed = false;

            if (count <= 0)
            {
                onLanded?.Invoke(targetCells);
                onComplete?.Invoke();
                return;
            }

            void FinishOne()
            {
                pending--;
                if (pending > 0)
                {
                    return;
                }

                if (!landed)
                {
                    landed = true;
                    onLanded?.Invoke(targetCells);
                }

                for (int i = 0; i < spawnedObjects.Count; i++)
                {
                    if (spawnedObjects[i] != null)
                    {
                        Destroy(spawnedObjects[i]);
                    }
                }

                onComplete?.Invoke();
            }

            for (int i = 0; i < count; i++)
            {
                Vector2Int target = targetCells[i];
                Vector3 targetLocalPos = gridView.GetCellWorldPosition(target.x, target.y);
                ResolveRenderLayer(blockGroup, MechanicRenderPurpose.StateEffect, out int targetSortingOrder, out float targetZOffset, out _);
                ResolveRenderLayer(blockGroup, MechanicRenderPurpose.Fly, out int flySortingOrder, out float flyZOffset, out _);
                GameObject targetObj = CreateTemporarySpineObject(
                    blockGroupVisual,
                    $"MechanicBlockGroupTarget_{target.x}_{target.y}",
                    targetLocalPos,
                    targetSortingOrder,
                    targetZOffset,
                    targetAnimation,
                    true,
                    1,
                    1);
                if (targetObj != null)
                {
                    spawnedObjects.Add(targetObj);
                }

                var normalBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.Normal, blockVariants[i]);
                GameObject flyObj = CreateTemporaryBlockGroupFlyObject(
                    normalBlock,
                    $"MechanicBlockGroupFly_{sourceX}_{sourceY}_{i}",
                    sourceLocalPos,
                    flyAnimation,
                    flySortingOrder,
                    flyZOffset);
                if (flyObj == null)
                {
                    if (targetObj != null)
                    {
                        Destroy(targetObj);
                    }

                    FinishOne();
                    continue;
                }

                spawnedObjects.Add(flyObj);
                float distance = Vector3.Distance(sourceLocalPos, targetLocalPos);
                float duration = Mathf.Clamp(distance * 0.08f, 0.22f, 0.62f);
                float spinAngle = clockwise ? -360f : 360f;
                Tween rotateTween = flyObj.transform
                    .DORotate(new Vector3(0f, 0f, spinAngle), 0.36f, RotateMode.FastBeyond360)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1, LoopType.Restart);

                Sequence sequence = DOTween.Sequence();
                Vector3 baseScale = flyObj.transform.localScale;
                flyObj.transform.localScale = Vector3.zero;
                sequence.Append(flyObj.transform.DOScale(baseScale * 1.15f, 0.14f).SetEase(Ease.OutBack));
                sequence.Append(flyObj.transform.DOScale(baseScale, 0.06f).SetEase(Ease.OutSine));
                sequence.Append(flyObj.transform
                    .DOLocalMove(targetLocalPos + new Vector3(0f, 0f, flyZOffset), duration)
                    .SetEase(Ease.InOutSine));
                sequence.OnComplete(() =>
                {
                    rotateTween.Kill();
                    flyObj.transform.localRotation = Quaternion.identity;
                    if (targetObj != null)
                    {
                        Destroy(targetObj);
                    }

                    FinishOne();
                });
            }
        }

        private GameObject CreateTemporaryBlockGroupFlyObject(
            MechanicBlock block,
            string objectName,
            Vector3 localPos,
            string flyAnimation,
            int sortingOrder,
            float zOffset)
        {
            var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
            if (visual.spinePrefab != null && !string.IsNullOrEmpty(flyAnimation))
            {
                return CreateTemporarySpineObject(
                    visual,
                    objectName,
                    localPos,
                    sortingOrder,
                    zOffset,
                    flyAnimation,
                    true,
                    1,
                    1);
            }

            Sprite sprite = visual.sprite != null ? visual.sprite : MechanicVisualFactory.GetSprite(visualRegistry, block);
            if (sprite == null)
            {
                Debug.LogWarning($"[MechanicOverlayView] BlockGroup fly '{objectName}' skipped because no visual was found for {block.type}_{block.variant}.");
                return null;
            }

            var obj = new GameObject(objectName);
            obj.transform.SetParent(gridView.transform, false);
            obj.transform.localPosition = localPos + new Vector3(0f, 0f, zOffset);

            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            Vector2 spriteSize = sprite.bounds.size;
            if (spriteSize.x > 0f && spriteSize.y > 0f)
            {
                Vector2 fitSize = ResolveSingleCellVisualSize();
                obj.transform.localScale = new Vector3(fitSize.x / spriteSize.x, fitSize.y / spriteSize.y, 1f);
            }

            return obj;
        }

        private GameObject CreateTemporarySpineObject(
            MechanicResolvedVisual visual,
            string objectName,
            Vector3 localPos,
            int sortingOrder,
            float zOffset,
            string animationName,
            bool loop,
            int width,
            int height,
            MechanicSpineFitBoundsSource fitBoundsSource = MechanicSpineFitBoundsSource.SetupPose,
            bool? preserveAspectOverride = null,
            string sizeReferenceAnimation = null)
        {
            if (visual.spinePrefab == null || string.IsNullOrEmpty(animationName))
            {
                Debug.LogWarning($"[MechanicOverlayView] Temporary Spine '{objectName}' skipped. prefab={(visual.spinePrefab == null ? "null" : visual.spinePrefab.name)}, animation='{animationName}'.");
                return null;
            }

            var obj = Instantiate(visual.spinePrefab, gridView.transform, false);
            obj.name = objectName;
            obj.transform.localPosition = localPos + new Vector3(visual.spineOffset.x, visual.spineOffset.y, zOffset);
            transientSpineObjects.Add(obj);

            var player = obj.GetComponent<MechanicSpinePlayer>();
            if (player == null)
            {
                player = obj.AddComponent<MechanicSpinePlayer>();
            }

            player.SetSortingOrder(sortingOrder);
            bool useSizeReference = !string.IsNullOrEmpty(sizeReferenceAnimation)
                && sizeReferenceAnimation != animationName;
            player.Play(useSizeReference ? sizeReferenceAnimation : animationName, useSizeReference ? false : loop);
            Vector2 fitSize = ResolveMechanicFitSize(width, height);
            player.FitToSize(
                fitSize.x,
                fitSize.y,
                preserveAspectOverride ?? visual.preserveSpineAspect,
                fitBoundsSource);
            ApplyConfiguredSpineScale(obj.transform, visual.spineScale);
            if (useSizeReference)
            {
                player.Play(animationName, loop);
            }

            AlignSpinePlayerBoneToLocalPosition(
                player,
                obj,
                visual.anchorBoneName,
                localPos + new Vector3(visual.spineOffset.x, visual.spineOffset.y, zOffset));
            return obj;
        }

        private bool IsSpineActionPlaying(string baseKey)
        {
            if (spineVisuals.TryGetValue(baseKey, out var baseInstance)
                && baseInstance != null
                && baseInstance.gameObject != null
                && baseInstance.isPlayingAction)
            {
                return true;
            }

            string layerPrefix = $"{baseKey}:layer:";
            foreach (var pair in spineVisuals)
            {
                var instance = pair.Value;
                if (!pair.Key.StartsWith(layerPrefix, StringComparison.Ordinal)
                    || instance == null
                    || instance.gameObject == null)
                {
                    continue;
                }

                if (instance.isPlayingAction)
                {
                    return true;
                }
            }

            return false;
        }

        private void AlignSpineBoneToLocalPosition(MechanicSpineVisualInstance instance, string boneName, Vector3 targetLocalPosition)
        {
            if (instance == null
                || instance.gameObject == null
                || instance.player == null
                || gridView == null
                || string.IsNullOrEmpty(boneName)
                || !instance.player.TryGetBoneWorldPosition(boneName, out Vector3 boneWorldPosition))
            {
                return;
            }

            Vector3 boneLocalPosition = gridView.transform.InverseTransformPoint(boneWorldPosition);
            Vector3 offset = targetLocalPosition - boneLocalPosition;
            offset.z = 0f;
            instance.gameObject.transform.localPosition += offset;
        }

        private void AlignSpinePlayerBoneToLocalPosition(
            MechanicSpinePlayer player,
            GameObject target,
            string boneName,
            Vector3 targetLocalPosition)
        {
            if (player == null
                || target == null
                || gridView == null
                || string.IsNullOrEmpty(boneName)
                || !player.TryGetBoneWorldPosition(boneName, out Vector3 boneWorldPosition))
            {
                return;
            }

            Vector3 boneLocalPosition = gridView.transform.InverseTransformPoint(boneWorldPosition);
            Vector3 offset = targetLocalPosition - boneLocalPosition;
            offset.z = 0f;
            target.transform.localPosition += offset;
        }

        public bool TryGetSpineVisualScale(int x, int y, int type, out Vector3 scale)
        {
            scale = Vector3.one;
            string key = MakeSpineKey(x, y, type);
            if (!spineVisuals.TryGetValue(key, out var instance) || instance?.gameObject == null)
            {
                if (type == MechanicBlockTypes.TargetBox)
                {
                    return TryGetTargetBoxItemSpineVisualScale(x, y, out scale);
                }

                return false;
            }

            scale = instance.gameObject.transform.localScale;
            return true;
        }

        public bool TryGetSpineBoneWorldPosition(
            int x,
            int y,
            int type,
            string boneName,
            out Vector3 worldPosition)
        {
            worldPosition = Vector3.zero;
            string key = MakeSpineKey(x, y, type);
            if (type == MechanicBlockTypes.MailBox
                && mailBoxBreadOverlayPlayers.TryGetValue(key, out var breadOverlayPlayer)
                && breadOverlayPlayer != null
                && breadOverlayPlayer.TryGetBoneWorldPosition(boneName, out worldPosition))
            {
                return true;
            }

            return spineVisuals.TryGetValue(key, out var instance)
                && instance?.gameObject != null
                && instance.player != null
                && instance.player.TryGetBoneWorldPosition(boneName, out worldPosition);
        }

        public bool PlayGravityFall(
            int fromX,
            int fromY,
            int toX,
            int toY,
            MechanicBlock block,
            float duration,
            bool playLandAnimation,
            bool playDeathAnimation,
            Action<Vector3> onComplete,
            Action onCancelled = null)
        {
            if (gridView == null || visualRegistry == null || block == null || fromY == toY)
            {
                return false;
            }

            int variant = block.visualVariant > 0 ? block.visualVariant : block.variant;
            var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
            ApplyDefaultParticleBinding(block.type, ref visual);
            if (visual.spinePrefab == null
                || string.IsNullOrEmpty(visual.fallStartAnimation)
                || string.IsNullOrEmpty(visual.fallLoopAnimation)
                || (playLandAnimation && string.IsNullOrEmpty(visual.fallLandAnimation))
                || (playDeathAnimation && string.IsNullOrEmpty(visual.dieAnimation)))
            {
                return false;
            }

            string fromKey = MakeSpineKey(fromX, fromY, block.type);
            string targetKey = MakeSpineKey(toX, toY, block.type);
            string gravityKey = MakeGravitySpineKey(fromX, fromY, toX, toY, block.type);
            bool completedSuccessfully = false;
            bool detachedSourceVisual = false;
            MechanicSpineVisualInstance instance = null;
            try
            {
                DestroyIdleLayerSpineVisuals(fromKey);
                if (targetKey != fromKey)
                {
                    suppressedSpineKeys.Add(targetKey);
                    DestroySpineVisual(targetKey);
                }

                Vector3 fromLocalPos = ResolveMechanicLocalPosition(fromX, fromY, 1, 1);
                Vector3 targetLocalPos = ResolveMechanicLocalPosition(toX, toY, 1, 1);
                ResolveRenderLayer(block, MechanicRenderPurpose.Movement, out int gravitySortingOrder, out float gravityZOffset, out string gravityObjectPrefix);
                instance = DetachSpineVisualForGravity(fromKey, gravityKey);
                detachedSourceVisual = instance != null;
                instance ??= GetOrCreateSpineVisual(
                    gravityKey,
                    fromX,
                    fromY,
                    block,
                    visual,
                    $"{gravityObjectPrefix}_{fromX}_{fromY}_{block.type}",
                    gravitySortingOrder,
                    gravityZOffset,
                    fromLocalPos,
                    1,
                    1);

                if (instance == null || instance.gameObject == null)
                {
                    return false;
                }

            instance.isPlayingAction = true;
            instance.isPlayingPreviewTip = false;
            int actionToken = ++instance.actionToken;
            instance.variant = variant;
            instance.hp = block.hp;
            instance.state = block.state;
            bool completionSent = false;
            Action cancelAction = null;

            void CompleteGravityFall(Vector3 completedScale, bool cancelled)
            {
                if (completionSent)
                {
                    return;
                }

                completionSent = true;
                if (instance.gravityFallCancellation == cancelAction)
                {
                    instance.gravityFallCancellation = null;
                }
                if (cancelled)
                {
                    onCancelled?.Invoke();
                }
                else
                {
                    onComplete?.Invoke(completedScale);
                }
            }

            void CancelGravityFall()
            {
                suppressedSpineKeys.Remove(targetKey);
                Vector3 completedScale = instance?.gameObject != null
                    ? instance.gameObject.transform.localScale
                    : Vector3.one;
                CompleteGravityFall(completedScale, true);
            }

            cancelAction = CancelGravityFall;
            instance.gravityFallCancellation = cancelAction;

            void FinishCollected()
            {
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    CancelGravityFall();
                    return;
                }

                Vector3 completedScale = instance.gameObject.transform.localScale;
                instance.isPlayingAction = false;
                if (spineVisuals.TryGetValue(gravityKey, out var current)
                    && ReferenceEquals(current, instance))
                {
                    spineVisuals.Remove(gravityKey);
                }

                suppressedSpineKeys.Remove(targetKey);
                Destroy(instance.gameObject);
                CompleteGravityFall(completedScale, false);
            }

            void Finish()
            {
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    CancelGravityFall();
                    return;
                }

                instance.isPlayingAction = false;
                spineVisuals.Remove(gravityKey);
                suppressedSpineKeys.Remove(targetKey);
                spineVisuals[targetKey] = instance;
                instance.key = targetKey;
                instance.x = toX;
                instance.y = toY;
                ResolveRenderLayer(block, out int boardSortingOrder, out float boardZOffset, out string boardObjectPrefix);
                instance.sortingOrder = boardSortingOrder;
                instance.zOffset = boardZOffset;
                instance.player.SetSortingOrder(boardSortingOrder);
                instance.gameObject.name = $"{boardObjectPrefix}_{toX}_{toY}_{block.type}";
                instance.gameObject.transform.localPosition = targetLocalPos + new Vector3(0f, 0f, instance.zOffset);
                PlayIdle(instance, variant, block.hp, block.state);
                CompleteGravityFall(instance.gameObject.transform.localScale, false);
            }

                instance.player.PlayOnce(visual.fallStartAnimation, () =>
                {
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    CancelGravityFall();
                    return;
                }

                instance.player.Play(visual.fallLoopAnimation, true);
                instance.gameObject.transform
                    .DOLocalMove(targetLocalPos + new Vector3(0f, 0f, instance.zOffset), Mathf.Max(0.01f, duration))
                    .SetEase(Ease.Linear)
                    .OnComplete(() =>
                    {
                        if (instance.gameObject == null || instance.actionToken != actionToken)
                        {
                            CancelGravityFall();
                            return;
                        }

                        if (playLandAnimation)
                        {
                            var landRequest = new MechanicAnimationRequest
                            {
                                type = block.type,
                                variant = variant,
                                fromVariant = variant,
                                toVariant = variant,
                                hp = block.hp,
                                toHp = block.hp,
                                state = block.state,
                                toState = block.state,
                                x = toX,
                                y = toY,
                                position = new Vector2Int(toX, toY),
                                width = 1,
                                height = 1,
                                action = MechanicAnimationAction.Land
                            };
                            PlayMechanicAudio(
                                landRequest,
                                visual.fallLandAnimation,
                                targetLocalPos,
                                MechanicAudioTrigger.AnimationStart);
                            PlayOnceWithMechanicAudioTimeline(
                                instance.player,
                                landRequest,
                                visual.fallLandAnimation,
                                targetLocalPos,
                                null,
                                Finish);
                        }
                        else if (playDeathAnimation)
                        {
                            if (visual.dieParticlePrefab != null)
                            {
                                SpawnConfiguredUiParticle(
                                    visual.dieParticlePrefab,
                                    visual,
                                    targetLocalPos,
                                    $"MechanicGravityDeathParticle_{block.type}_{fromX}_{fromY}",
                                    block.type);
                            }

                            // The penguin break/death clip expands after its first
                            // frame. Fit against the sampled bounds of the complete
                            // clip so Luna and the Editor use the same one-cell
                            // envelope instead of measuring only the setup pose.
                            Vector2 deathFitSize = ResolveMechanicFitSize(1, 1);
                            instance.player.FitAnimationToSize(
                                visual.dieAnimation,
                                deathFitSize.x,
                                deathFitSize.y,
                                visual.preserveSpineAspect);
                            ApplyConfiguredSpineScale(instance.gameObject.transform, visual.spineScale);
                            instance.player.PlayOnce(visual.dieAnimation, FinishCollected);
                        }
                        else
                        {
                            Finish();
                        }
                    });
                });

                completedSuccessfully = true;
                return true;
            }
            finally
            {
                if (!completedSuccessfully)
                {
                    CleanupFailedGravityFall(fromKey, targetKey, gravityKey, instance, detachedSourceVisual);
                }
            }
        }

        private void CleanupFailedGravityFall(
            string fromKey,
            string targetKey,
            string gravityKey,
            MechanicSpineVisualInstance instance,
            bool detachedSourceVisual)
        {
            try
            {
                if (detachedSourceVisual && instance?.gameObject != null)
                {
                    if (spineVisuals.TryGetValue(gravityKey, out var current)
                        && ReferenceEquals(current, instance))
                    {
                        spineVisuals.Remove(gravityKey);
                    }

                    Action cancelGravityFall = instance.gravityFallCancellation;
                    instance.gravityFallCancellation = null;
                    instance.actionToken++;
                    instance.isPlayingAction = false;
                    instance.isPlayingPreviewTip = false;
                    instance.key = fromKey;
                    spineVisuals[fromKey] = instance;
                    cancelGravityFall?.Invoke();
                    PlayIdle(instance, instance.variant, instance.hp, instance.state);
                }
                else
                {
                    bool hasRegisteredGravityVisual = spineVisuals.ContainsKey(gravityKey);
                    if (hasRegisteredGravityVisual)
                    {
                        DestroySpineVisual(gravityKey);
                    }
                    else if (instance?.gameObject != null)
                    {
                        Action cancelGravityFall = instance.gravityFallCancellation;
                        instance.gravityFallCancellation = null;
                        instance.actionToken++;
                        cancelGravityFall?.Invoke();
                        Renderer[] renderers = instance.gameObject.GetComponentsInChildren<Renderer>(true);
                        for (int i = 0; i < renderers.Length; i++)
                        {
                            if (renderers[i] != null)
                            {
                                renderers[i].enabled = false;
                            }
                        }
                        instance.gameObject.SetActive(false);
                        Destroy(instance.gameObject);
                    }
                }
            }
            finally
            {
                suppressedSpineKeys.Remove(targetKey);
            }
        }

        private MechanicSpineVisualInstance DetachSpineVisualForGravity(string sourceKey, string gravityKey)
        {
            if (string.IsNullOrEmpty(sourceKey)
                || string.IsNullOrEmpty(gravityKey)
                || !spineVisuals.TryGetValue(sourceKey, out var instance)
                || instance?.gameObject == null)
            {
                return null;
            }

            spineVisuals.Remove(sourceKey);
            spineVisuals[gravityKey] = instance;
            instance.key = gravityKey;
            return instance;
        }

        public bool HasBlockingCrystalPathAnimationInColumns(HashSet<int> columns)
        {
            if (columns == null || columns.Count == 0)
            {
                return false;
            }

            PruneCompletedBlockingCrystalPathAnimations();
            foreach (var pair in crystalPathVisuals)
            {
                if (pair.Value != null && pair.Value.IsBlockingGravityForColumns(columns))
                {
                    return true;
                }
            }

            for (int i = 0; i < blockingCrystalPathAnimations.Count; i++)
            {
                var animator = blockingCrystalPathAnimations[i];
                if (animator != null && animator.IsBlockingGravityForColumns(columns))
                {
                    return true;
                }
            }

            return false;
        }

        private void PruneCompletedBlockingCrystalPathAnimations()
        {
            for (int i = blockingCrystalPathAnimations.Count - 1; i >= 0; i--)
            {
                var animator = blockingCrystalPathAnimations[i];
                if (animator == null || animator.DestroyCompleted || !animator.IsBlockingGravity)
                {
                    blockingCrystalPathAnimations.RemoveAt(i);
                }
            }
        }

        private bool TryGetTargetBoxItemSpineVisualScale(int x, int y, out Vector3 scale)
        {
            scale = Vector3.one;
            string suffix = $":{x}:{y}";
            foreach (var pair in spineVisuals)
            {
                if (!pair.Key.StartsWith("targetbox-item:", StringComparison.Ordinal)
                    || !pair.Key.EndsWith(suffix, StringComparison.Ordinal))
                {
                    continue;
                }

                var instance = pair.Value;
                if (instance?.gameObject == null)
                {
                    continue;
                }

                scale = instance.gameObject.transform.localScale;
                return true;
            }

            return false;
        }

        public void PlayPreviewTipAnimations(ICollection<int> previewRows, ICollection<int> previewColumns)
        {
            if (gridView == null || runtime?.cells == null || visualRegistry == null)
            {
                ClearPreviewTipAnimations();
                return;
            }

            var rows = previewRows != null ? new HashSet<int>(previewRows) : new HashSet<int>();
            var columns = previewColumns != null ? new HashSet<int>(previewColumns) : new HashSet<int>();
            if (rows.Count == 0 && columns.Count == 0)
            {
                ClearPreviewTipAnimations();
                return;
            }

            var activeTipKeys = new HashSet<string>();
            for (int y = 0; y < MechanicBoardFactory.BoardHeight; y++)
            {
                for (int x = 0; x < MechanicBoardFactory.BoardWidth; x++)
                {
                    MechanicBlock block = runtime.cells[x, y]?.baseBlock;
                    if (block == null || block.type != MechanicBlockTypes.Pointer
                        || runtime.IsBaseInteractionBlocked(x, y))
                    {
                        continue;
                    }

                    int variant = block.visualVariant > 0 ? block.visualVariant : block.variant;
                    bool canClear = (variant == 1 && columns.Contains(x)) || (variant == 2 && rows.Contains(y));
                    if (!canClear)
                    {
                        continue;
                    }

                    var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
                    if (visual.spinePrefab == null || string.IsNullOrEmpty(visual.previewTipAnimation))
                    {
                        continue;
                    }

                    string key = MakeSpineKey(x, y, block.type);
                    activeTipKeys.Add(key);
                    if (!spineVisuals.TryGetValue(key, out var instance) || instance?.gameObject == null)
                    {
                        ResolveRenderLayer(block, out int sortingOrder, out float zOffset, out string objectPrefix);
                        DrawMechanicVisual(x, y, block, $"{objectPrefix}_{x}_{y}_{block.type}_{block.variant}", sortingOrder, zOffset);
                        spineVisuals.TryGetValue(key, out instance);
                    }

                    if (instance == null || instance.gameObject == null || instance.isPlayingAction)
                    {
                        continue;
                    }

                    if (instance.isPlayingPreviewTip && instance.previewTipAnimation == visual.previewTipAnimation)
                    {
                        continue;
                    }

                    instance.isPlayingPreviewTip = true;
                    instance.previewTipAnimation = visual.previewTipAnimation;
                    StartPreviewTipAudio(instance, visual.previewTipAnimation);
                    instance.player.Play(visual.previewTipAnimation, true);
                }
            }

            StopPreviewTipAnimationsExcept(activeTipKeys);
        }

        public void ClearPreviewTipAnimations()
        {
            StopPreviewTipAnimationsExcept(null);
        }

        private void DrawSpineVisual(
            int x,
            int y,
            MechanicBlock block,
            MechanicResolvedVisual visual,
            string objectName,
            int sortingOrder,
            float zOffset,
            Vector3 localPos,
            int visualWidth,
            int visualHeight)
        {
            string key = MakeSpineKey(x, y, block.type);
            if (suppressedSpineKeys.Contains(key))
            {
                return;
            }

            if (TryGetIdleLayerAnimations(visual, out string[] layerAnimations))
            {
                DrawSpineVisualLayers(key, x, y, block, visual, objectName, sortingOrder, zOffset, localPos, visualWidth, visualHeight, layerAnimations);
                return;
            }

            currentSpineKeys.Add(key);
            var instance = GetOrCreateSpineVisual(key, x, y, block, visual, objectName, sortingOrder, zOffset, localPos, visualWidth, visualHeight);
        }

        private void DrawSpineVisualLayers(
            string baseKey,
            int x,
            int y,
            MechanicBlock block,
            MechanicResolvedVisual visual,
            string objectName,
            int sortingOrder,
            float zOffset,
            Vector3 localPos,
            int visualWidth,
            int visualHeight,
            string[] layerAnimations)
        {
            DestroySpineVisual(baseKey, preserveVisualStateOverride: true);
            for (int i = 0; i < layerAnimations.Length; i++)
            {
                string layerAnimation = layerAnimations[i];
                string layerKey = MakeSpineLayerKey(baseKey, i);
                currentSpineKeys.Add(layerKey);
                ResolveIdleLayerRenderLayer(
                    block,
                    sortingOrder,
                    zOffset,
                    i,
                    out int layerSortingOrder,
                    out float layerZOffset);
                var instance = GetOrCreateSpineVisual(
                    layerKey,
                    x,
                    y,
                    block,
                    visual,
                    $"{objectName}_Layer{i}",
                    layerSortingOrder,
                    layerZOffset,
                    localPos,
                    visualWidth,
                    visualHeight);

                if (instance == null)
                {
                    continue;
                }

                bool shouldPlayLayer = !instance.isIdleLayer
                    || instance.idleLayerIndex != i
                    || instance.idleLayerAnimation != layerAnimation;
                instance.isIdleLayer = true;
                instance.idleLayerIndex = i;
                instance.idleLayerAnimation = layerAnimation;
                if (!instance.isPlayingAction && !instance.isPlayingPreviewTip && shouldPlayLayer)
                {
                    instance.player.Play(layerAnimation, visual.loopIdle);
                }
            }
        }

        private static void ResolveIdleLayerRenderLayer(
            MechanicBlock block,
            int defaultSortingOrder,
            float defaultZOffset,
            int layerIndex,
            out int sortingOrder,
            out float zOffset)
        {
            if (block != null && block.type == MechanicBlockTypes.TargetBox)
            {
                switch (layerIndex)
                {
                    case 0:
                        sortingOrder = GameplaySortingOrders.MechanicBase;
                        zOffset = BaseZOffset;
                        return;
                    case 1:
                        sortingOrder = GameplaySortingOrders.MechanicContent;
                        zOffset = ContentZOffset;
                        return;
                    default:
                        sortingOrder = GameplaySortingOrders.MechanicOverlay + layerIndex - 2;
                        zOffset = OverlayZOffset - (layerIndex - 2) * 0.001f;
                        return;
                }
            }

            sortingOrder = defaultSortingOrder + layerIndex;
            zOffset = defaultZOffset - layerIndex * 0.001f;
        }

        private MechanicSpineVisualInstance GetOrCreateSpineVisual(
            string key,
            int x,
            int y,
            MechanicBlock block,
            MechanicResolvedVisual visual,
            string objectName,
            int sortingOrder,
            float zOffset,
            Vector3 localPos,
            int visualWidth,
            int visualHeight)
        {
            bool created = false;
            if (!spineVisuals.TryGetValue(key, out var instance) || instance.gameObject == null)
            {
                var spineObj = Instantiate(visual.spinePrefab, gridView.transform, false);
                spineObj.name = objectName;

                var player = spineObj.GetComponent<MechanicSpinePlayer>();
                if (player == null)
                {
                    player = spineObj.AddComponent<MechanicSpinePlayer>();
                }

                instance = new MechanicSpineVisualInstance
                {
                    key = key,
                    gameObject = spineObj,
                    player = player
                };
                spineVisuals[key] = instance;
                created = true;
            }

#if UNITY_LUNA
            // CupHolder's light_click reveals the Spine glow attachments, which
            // use Additive/Screen blend materials. Luna's WebGL renderer can turn
            // those material slots into a solid magenta quad. Keep the original
            // Spine animation and texture, but use its normal material only for
            // this mechanic's blend slots.
            if (block.type == MechanicBlockTypes.CupHolder)
            {
                instance.player.SetLunaBlendModeFallback(true);
            }
#endif

            int variant = block.visualVariant > 0 ? block.visualVariant : block.variant;
            bool shouldPlayIdle = created
                || instance.variant != variant
                || instance.hp != block.hp
                || instance.state != block.state
                || instance.idleAnimation != visual.idleAnimation;
            string skinName = ResolveSpineSkinName(block);
            bool skinChanged = instance.skinName != skinName;
            shouldPlayIdle = shouldPlayIdle || skinChanged;
            instance.type = block.type;
            instance.variant = variant;
            instance.hp = block.hp;
            instance.state = block.state;
            instance.color = block.color;
            instance.x = x;
            instance.y = y;
            instance.width = visualWidth;
            instance.height = visualHeight;
            instance.sortingOrder = sortingOrder;
            instance.zOffset = zOffset;
            instance.isIdleLayer = instance.isIdleLayer && key.Contains(":layer:");
            Vector2 visualOffset = visual.spineOffset;
            instance.gameObject.transform.localPosition = localPos + new Vector3(visualOffset.x, visualOffset.y, zOffset);
            instance.alignBoneEveryFrame = !string.IsNullOrEmpty(visual.anchorBoneName);
            instance.alignBoneName = visual.anchorBoneName;
            instance.alignTargetLocalPosition = localPos + new Vector3(visualOffset.x, visualOffset.y, zOffset);
            if (instance.alignBoneEveryFrame)
            {
                spineBoneAlignmentVisuals.Add(instance);
            }
            ApplyPipeRotation(instance.gameObject.transform, block);
            instance.player.SetSortingOrder(sortingOrder);
            UpdateCurtainCountText(instance, block.hp);
            if (skinChanged)
            {
                instance.skinName = skinName;
                instance.player.SetSkin(skinName);
            }

            if (!instance.isPlayingAction && !instance.isPlayingPreviewTip && shouldPlayIdle)
            {
                instance.idleAnimation = visual.idleAnimation;
                instance.player.Play(visual.idleAnimation, visual.loopIdle);
            }

            bool preserveSpineAspect = ResolvePreserveSpineAspect(block, visual.preserveSpineAspect);
            MechanicSpineFitBoundsSource desiredFitBoundsSource = block.type == MechanicBlockTypes.CupHolder
                || block.type == MechanicBlockTypes.FruitBasket
                ? MechanicSpineFitBoundsSource.CurrentPose
                : ResolveFitBoundsSource(block);
            if (!instance.hasFittedSize
                || instance.fittedWidth != visualWidth
                || instance.fittedHeight != visualHeight
                || instance.fittedVariant != variant
                || instance.fittedPreserveSpineAspect != preserveSpineAspect
                || instance.fittedBoundsSource != desiredFitBoundsSource
                || instance.fittedScale != visual.spineScale)
            {
                if (block.type == MechanicBlockTypes.Curtain)
                {
                    // Curtains are authored as multi-cell board covers. Fit
                    // their X/Y span from the actual occupied cells (including
                    // grid spacing) instead of fitting the ordinary inset
                    // block bounds; otherwise the underlying row/column shows
                    // through at the edges.
                    ApplyCurtainFitScale(instance.gameObject.transform, visualWidth, visualHeight);
                    ApplyConfiguredSpineScale(instance.gameObject.transform, visual.spineScale);
                }
                else
                {
                    Vector2 fitSize;
                    if (block.type == MechanicBlockTypes.CupHolder)
                    {
                        fitSize = ResolveCupHolderFitSize(visualWidth, visualHeight);
                    }
                    else if (block.type == MechanicBlockTypes.FruitBasket)
                    {
                        // FruitBasket is the client's one-cell wooden crate.
                        // It is a special element, not an ordinary coloured
                        // block, so it must occupy the whole grid cell rather
                        // than inheriting GridConfig.BlockFillRatio (0.9).
                        fitSize = ResolveFullCellVisualSize();
                    }
                    else
                    {
                        fitSize = ResolveMechanicFitSize(visualWidth, visualHeight);
                    }
                    float fitWidth = fitSize.x;
                    float fitHeight = fitSize.y;
                    MechanicSpineFitBoundsSource fitBoundsSource = MechanicSpineFitBoundsSource.SetupPose;
                    if (block.type == MechanicBlockTypes.CupHolder)
                    {
                        fitBoundsSource = MechanicSpineFitBoundsSource.CurrentPose;
                        if (visualWidth > 1 || visualHeight > 1)
                        {
                            if (visualWidth >= visualHeight)
                            {
                                fitWidth *= CupHolderRackLengthScale;
                            }
                            else
                            {
                                fitHeight *= CupHolderRackLengthScale;
                            }
                        }
                    }
                    else if (block.type == MechanicBlockTypes.FruitBasket)
                    {
                        // The crate's setup pose contains the full skeleton
                        // bounds, while its idle attachment is the actual
                        // board image. Fit against that pose so transparent
                        // setup padding cannot make the crate look undersized.
                        fitBoundsSource = MechanicSpineFitBoundsSource.CurrentPose;
                    }
                    else if (block.type == MechanicBlockTypes.Pipe)
                    {
                        ApplyPipeFitScale(block.variant, ref fitWidth, ref fitHeight);
                    }

                    instance.player.FitToSize(
                        fitWidth,
                        fitHeight,
                        preserveSpineAspect,
                        ResolveFitBoundsSource(block, fitBoundsSource));
                    ApplyConfiguredSpineScale(instance.gameObject.transform, visual.spineScale);
                }

                instance.hasFittedSize = true;
                instance.fittedWidth = visualWidth;
                instance.fittedHeight = visualHeight;
                instance.fittedVariant = variant;
                instance.fittedPreserveSpineAspect = preserveSpineAspect;
                instance.fittedBoundsSource = desiredFitBoundsSource;
                instance.fittedScale = visual.spineScale;
            }

            if (instance.alignBoneEveryFrame)
            {
                AlignSpineBoneToLocalPosition(instance, instance.alignBoneName, instance.alignTargetLocalPosition);
            }

            return instance;
        }

        private void UpdateCurtainCountText(MechanicSpineVisualInstance instance, int fallbackCount)
        {
            if (instance == null
                || instance.type != MechanicBlockTypes.Curtain
                || instance.gameObject == null)
            {
                return;
            }

            if (instance.curtainCountText == null)
            {
                Transform textTransform = instance.gameObject.transform.Find("NumAnchor/NumText");
                instance.curtainCountText = textTransform != null
                    ? textTransform.GetComponent<TMP_Text>()
                    : null;
            }

            if (instance.curtainCountText == null)
            {
                return;
            }

            int remainingCount = Mathf.Max(0, fallbackCount);
            if (runtime != null)
            {
                foreach (MechanicCurtainRuntimeEntity curtain in runtime.CurtainEntities)
                {
                    if (curtain != null
                        && curtain.anchorX == instance.x
                        && curtain.anchorY == instance.y)
                    {
                        remainingCount = Mathf.Max(0, curtain.remainingLayer);
                        break;
                    }
                }
            }

            instance.curtainCountText.text = remainingCount.ToString();
            Renderer textRenderer = instance.curtainCountText.GetComponent<Renderer>();
            if (textRenderer != null)
            {
                textRenderer.sortingOrder = GameplaySortingOrders.WorldUi;
            }
        }

        public void RefreshCurtainCount(int ownerId)
        {
            if (runtime == null || ownerId <= 0)
            {
                return;
            }

            foreach (MechanicCurtainRuntimeEntity curtain in runtime.CurtainEntities)
            {
                if (curtain == null || curtain.id != ownerId)
                {
                    continue;
                }

                string key = MakeSpineKey(
                    curtain.anchorX,
                    curtain.anchorY,
                    MechanicBlockTypes.Curtain);
                if (spineVisuals.TryGetValue(key, out MechanicSpineVisualInstance instance)
                    && instance != null)
                {
                    UpdateCurtainCountText(instance, curtain.remainingLayer);
                }

                return;
            }
        }

        private static MechanicSpineFitBoundsSource ResolveFitBoundsSource(
            MechanicBlock block,
            MechanicSpineFitBoundsSource fallback = MechanicSpineFitBoundsSource.SetupPose)
        {
            return block != null
                && block.type == MechanicBlockTypes.BirdNest
                && block.hp <= 0
                    ? MechanicSpineFitBoundsSource.CurrentPose
                    : fallback;
        }

        private static bool ResolvePreserveSpineAspect(MechanicBlock block, bool fallback)
        {
            return block != null
                && block.type == MechanicBlockTypes.BirdNest
                && block.hp <= 0
                    ? true
                    : fallback;
        }

        private static void ApplyConfiguredSpineScale(Transform target, Vector2 scale)
        {
            if (target == null)
            {
                return;
            }

            Vector2 resolvedScale = scale == Vector2.zero ? Vector2.one : scale;
            target.localScale = new Vector3(
                target.localScale.x * resolvedScale.x,
                target.localScale.y * resolvedScale.y,
                target.localScale.z);
        }

        public bool PlayCurtainGetFly(
            Vector2Int sourceCell,
            MechanicCurtainRuntimeEntity targetCurtain,
            int collectedColor,
            Action onReach,
            Action onArrive)
        {
            if (gridView == null || visualRegistry == null || targetCurtain?.block == null)
            {
                return false;
            }

            var visual = MechanicVisualResolver.Resolve(visualRegistry, targetCurtain.block, MechanicVisualPurpose.Board);
            ApplyDefaultParticleBinding(MechanicBlockTypes.Curtain, ref visual);
            if (visual.collectionEffectSpinePrefab == null)
            {
                return false;
            }

            Vector3 sourceLocalPos = gridView.GetCellWorldPosition(sourceCell);
            if (!TryResolveCurtainGetTargetLocalPosition(targetCurtain, out Vector3 targetLocalPos))
            {
                targetLocalPos = ResolveCurtainLocalPosition(
                    targetCurtain.anchorX,
                    targetCurtain.anchorY,
                    targetCurtain.width,
                    targetCurtain.height);
            }

            var obj = Instantiate(visual.collectionEffectSpinePrefab, gridView.transform, false);
            obj.name = $"CurtainGetFly_{sourceCell.x}_{sourceCell.y}_{targetCurtain.id}";
            ResolveRenderLayer(targetCurtain.block, MechanicRenderPurpose.Fly, out int flySortingOrder, out float flyZOffset, out _);
            obj.transform.localPosition = sourceLocalPos + new Vector3(0f, 0f, flyZOffset);
            transientSpineObjects.Add(obj);

            var player = obj.GetComponent<MechanicSpinePlayer>();
            if (player == null)
            {
                player = obj.AddComponent<MechanicSpinePlayer>();
            }

            player.SetSortingOrder(flySortingOrder);
            player.SetSkin(ResolveCurtainSkinName(collectedColor));
            Vector2 fitSize = ResolveSingleCellVisualSize();
            player.FitToSize(fitSize.x, fitSize.y, true);

            bool arrived = false;
            void DestroyAndArrive()
            {
                if (arrived)
                {
                    return;
                }

                arrived = true;
                DestroyTransientSpineObject(obj);
                onArrive?.Invoke();
            }

            // Both the original client and Luna normally finish this chain via
            // Spine callbacks. Keep a bounded completion path because an
            // interrupted/missed callback otherwise leaves the fly/get Spine
            // mesh on the board even after the curtain entity has been removed.
            StartCoroutine(CompleteTransientSpineAfterDelay(
                obj,
                TransientSpineSafetyTimeout,
                DestroyAndArrive));

            void PlayGet()
            {
                if (obj == null)
                {
                    onArrive?.Invoke();
                    return;
                }

                // The move tween has reached the curtain. Interaction feedback belongs
                // to this exact frame; completion/damage may still wait for the get clip.
                onReach?.Invoke();

                if (visual.collectionGetParticlePrefab != null)
                {
                    SpawnConfiguredUiParticle(
                        visual.collectionGetParticlePrefab,
                        visual,
                        targetLocalPos,
                        $"CurtainGetParticle_{sourceCell.x}_{sourceCell.y}_{targetCurtain.id}",
                        MechanicBlockTypes.Curtain);
                }

                if (!string.IsNullOrEmpty(visual.collectionGetAnimation))
                {
                    player.PlayOnce(visual.collectionGetAnimation, DestroyAndArrive);
                    return;
                }

                DestroyAndArrive();
            }

            void StartFly()
            {
                if (obj == null)
                {
                    onArrive?.Invoke();
                    return;
                }

                if (!string.IsNullOrEmpty(visual.collectionFlyAnimation))
                {
                    player.Play(visual.collectionFlyAnimation, true);
                }

                obj.transform
                    .DOLocalMove(targetLocalPos + new Vector3(0f, 0f, flyZOffset), CurtainGetFlyDuration)
                    .SetEase(Ease.InCubic)
                    .OnComplete(PlayGet);
            }

            if (!string.IsNullOrEmpty(visual.collectionShowAnimation))
            {
                player.PlayOnce(visual.collectionShowAnimation, StartFly);
            }
            else
            {
                StartFly();
            }

            return true;
        }

        private bool TryResolveCurtainGetTargetLocalPosition(MechanicCurtainRuntimeEntity targetCurtain, out Vector3 localPosition)
        {
            localPosition = Vector3.zero;
            if (targetCurtain == null || gridView == null)
            {
                return false;
            }

            string key = MakeSpineKey(targetCurtain.anchorX, targetCurtain.anchorY, MechanicBlockTypes.Curtain);
            if (spineVisuals.TryGetValue(key, out var instance)
                && instance?.player != null
                && instance.gameObject != null
                && instance.player.TryGetFirstExistingBoneWorldPosition(CurtainGetTargetBoneNames, out Vector3 worldPosition))
            {
                localPosition = gridView.transform.InverseTransformPoint(worldPosition);
                return true;
            }

            return false;
        }

        private void PlayIdle(MechanicSpineVisualInstance instance, int variant, int hp, int state)
        {
            if (instance == null || instance.gameObject == null)
            {
                return;
            }

            StopPreviewTipAudio(instance);
            var block = MechanicBlockDefs.CreateRuntimeBlock(instance.type, variant);
            block.hp = hp;
            block.state = state;
            block.visualVariant = variant;
            block.color = instance.color;

            // Curtain damage updates the runtime entity before the hit Spine
            // animation starts.  The animation reuses the existing visual
            // instance, so no full overlay rebuild is guaranteed afterwards.
            // Keep the in-world counter in sync with the idle state reached by
            // this animation instead of leaving the previous layer count on
            // screen (this is especially visible for purple curtains).
            UpdateCurtainCountText(instance, hp);

            var visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
            ApplyPipeVisualOverrides(instance.x, instance.y, block, ref visual);
            if (visual.spinePrefab == null)
            {
                return;
            }

            if (instance.isIdleLayer && !string.IsNullOrEmpty(instance.idleLayerAnimation))
            {
                instance.variant = variant;
                instance.hp = hp;
                instance.state = state;
                instance.isPlayingPreviewTip = false;
                instance.previewTipAnimation = null;
                instance.idleAnimation = instance.idleLayerAnimation;
                instance.player.Play(instance.idleLayerAnimation, visual.loopIdle);
                return;
            }

            instance.variant = variant;
            instance.hp = hp;
            instance.state = state;
            instance.isPlayingPreviewTip = false;
            instance.previewTipAnimation = null;
            ApplyPipeRotation(instance.gameObject.transform, block);
            string skinName = ResolveSpineSkinName(block);
            if (instance.skinName != skinName)
            {
                instance.skinName = skinName;
                instance.player.SetSkin(skinName);
            }

            instance.idleAnimation = visual.idleAnimation;
            instance.player.Play(visual.idleAnimation, visual.loopIdle);
        }

        private static string ResolveSpineSkinName(MechanicBlock block)
        {
            if (block == null || block.type != MechanicBlockTypes.Curtain)
            {
                return null;
            }

            return ResolveCurtainSkinName(block.color);
        }

        private static string ResolveCurtainSkinName(int color)
        {
            switch (color)
            {
                case 1:
                    return "red";
                case 2:
                    return "yellow";
                case 3:
                    return "blue";
                case 4:
                    return "green";
                case 5:
                    return "orange";
                case 6:
                    return "purple";
                case 7:
                    return "cyan";
                default:
                    return "blue";
            }
        }

        private void ApplyPipeVisualOverrides(int x, int y, MechanicBlock block, ref MechanicResolvedVisual visual)
        {
            if (block == null || block.type != MechanicBlockTypes.Pipe || runtime == null)
            {
                return;
            }

            if (!runtime.TryGetPipeVisualContext(x, y, out int pathIndex, out int pathLength, out int fromDirection, out int toDirection))
            {
                return;
            }

            string idleAnimation = MechanicVisualResolver.GetPipeIdleAnimation(
                visual,
                block.visualVariant > 0 ? block.visualVariant : block.variant,
                pathIndex,
                pathLength,
                fromDirection,
                toDirection);
            if (!string.IsNullOrEmpty(idleAnimation))
            {
                visual.idleAnimation = idleAnimation;
            }
        }

        private static void ApplyPipeRotation(Transform transform, MechanicBlock block)
        {
            if (transform == null || block == null || block.type != MechanicBlockTypes.Pipe)
            {
                return;
            }

            int variant = block.visualVariant > 0 ? block.visualVariant : block.variant;
            transform.localRotation = Quaternion.Euler(0f, 0f, MechanicVisualResolver.GetPipeRotationZ(variant));
        }

        private static void ApplyPipeFitScale(int variant, ref float fitWidth, ref float fitHeight)
        {
            if (variant >= 1 && variant <= 4)
            {
                fitWidth *= PipeTapFillScale;
                fitHeight *= PipeTapFillScale;
                return;
            }

            if (variant >= 5 && variant <= 8)
            {
                fitWidth *= PipeCornerFillScale;
                fitHeight *= PipeCornerFillScale;
                return;
            }

            if (variant == 9 || variant == 11)
            {
                fitHeight *= PipeStraightLengthScale;
                return;
            }

            if (variant == 10 || variant == 12)
            {
                fitWidth *= PipeStraightLengthScale;
            }
        }

        private void StopPreviewTipAnimationsExcept(HashSet<string> activeTipKeys)
        {
            foreach (var pair in spineVisuals)
            {
                var instance = pair.Value;
                if (instance == null || instance.gameObject == null || !instance.isPlayingPreviewTip)
                {
                    continue;
                }

                if (activeTipKeys != null && activeTipKeys.Contains(pair.Key))
                {
                    continue;
                }

                StopPreviewTipAudio(instance);
                instance.isPlayingPreviewTip = false;
                instance.previewTipAnimation = null;
                if (!instance.isPlayingAction)
                {
                    PlayIdle(instance, instance.variant, instance.hp, instance.state);
                }
            }
        }

        private Vector3 ResolveMechanicLocalPosition(int x, int y, int width, int height)
        {
            Vector3 localPos = gridView.GetCellWorldPosition(x, y);
            if (width > 1 || height > 1)
            {
                float pitchX = gridView.CellSize + gridView.CellSpacing;
                float pitchY = gridView.CellSize + gridView.CellSpacing;
                localPos += new Vector3((width - 1) * pitchX * 0.5f, (height - 1) * pitchY * 0.5f, 0f);
            }

            return localPos;
        }

        private Vector2 ResolveSingleCellVisualSize()
        {
            float cellPixelSize = gridView.CellSize * SpriteUtils.DefaultPixelsPerUnit;
            GridConfig config = gridView.Chessboard?.Config;
            Vector2 pixelSize = config != null
                ? config.GetResolvedBlockPixelSize(cellPixelSize)
                : new Vector2(cellPixelSize, cellPixelSize);
            return pixelSize / SpriteUtils.DefaultPixelsPerUnit * 0.9f;
        }

        private Vector2 ResolveFullCellVisualSize()
        {
            if (gridView == null)
            {
                return Vector2.zero;
            }

            // Special elements such as curtains and the wooden crate are
            // authored against the board cell, not the ordinary block's
            // inset fill size. Keep this separate from
            // ResolveSingleCellVisualSize so normal blocks retain their
            // existing 0.9 fill ratio.
            return new Vector2(gridView.CellSize, gridView.CellSize);
        }

        private Vector2 ResolveCoveredVisualSize(int width, int height)
        {
            if (gridView == null)
            {
                return Vector2.zero;
            }

            int resolvedWidth = Mathf.Max(1, width);
            int resolvedHeight = Mathf.Max(1, height);
            return new Vector2(
                gridView.CellSize * resolvedWidth + gridView.CellSpacing * (resolvedWidth - 1),
                gridView.CellSize * resolvedHeight + gridView.CellSpacing * (resolvedHeight - 1));
        }

        private Vector2 ResolveMechanicFitSize(int width, int height)
        {
            int resolvedWidth = Mathf.Max(1, width);
            int resolvedHeight = Mathf.Max(1, height);
            Vector2 singleCellSize = ResolveSingleCellVisualSize();
            float pitch = gridView.CellSize + gridView.CellSpacing;
            return new Vector2(
                singleCellSize.x + (resolvedWidth - 1) * pitch,
                singleCellSize.y + (resolvedHeight - 1) * pitch);
        }

        private Vector2 ResolveCupHolderFitSize(int width, int height)
        {
            return new Vector2(
                gridView.CellSize * Mathf.Max(1, width),
                gridView.CellSize * Mathf.Max(1, height));
        }

        private void ApplyCurtainFitScale(Transform target, int width, int height)
        {
            if (target == null || gridView == null || CurtainDesignCellWorldSize <= 0f)
            {
                return;
            }

            Vector2 visualSize = ResolveCoveredVisualSize(width, height);
            float authoredWidth = Mathf.Max(1, width) * CurtainDesignCellWorldSize;
            float authoredHeight = Mathf.Max(1, height) * CurtainDesignCellWorldSize;
            target.localScale = new Vector3(
                visualSize.x / authoredWidth * CurtainHorizontalScaleMultiplier,
                visualSize.y / authoredHeight * CurtainVerticalScaleMultiplier,
                1f);
        }

        private Vector3 ResolveCurtainLocalPosition(int anchorX, int anchorY, int width, int height)
        {
            Vector3 localPos = gridView.GetCellWorldPosition(anchorX, anchorY);
            float pitchX = gridView.CellSize + gridView.CellSpacing;
            float pitchY = gridView.CellSize + gridView.CellSpacing;
            localPos += new Vector3(
                (Mathf.Max(1, width) - 1) * pitchX * 0.5f,
                (Mathf.Max(1, height) - 1) * pitchY + gridView.CellSize * CurtainTopEdgeOffsetCells,
                0f);
            return localPos;
        }

        private void PruneStaleSpineVisuals()
        {
            staleSpineKeys.Clear();
            foreach (var pair in spineVisuals)
            {
                var instance = pair.Value;
                if (instance == null || instance.gameObject == null)
                {
                    staleSpineKeys.Add(pair.Key);
                    continue;
                }

                if (IsTargetBoxItemSpineKey(pair.Key) && !currentSpineKeys.Contains(pair.Key))
                {
                    staleSpineKeys.Add(pair.Key);
                    continue;
                }

                if (IsCupHolderLightSpineKey(pair.Key) && !currentSpineKeys.Contains(pair.Key))
                {
                    if (pendingCupHolderLightDeathKeys.Contains(pair.Key))
                    {
                        continue;
                    }

                    if (!instance.isPlayingAction)
                    {
                        PlayCupHolderLightDeath(pair.Key, instance);
                    }

                    continue;
                }

                // A TargetBox state change replaces the three closed-door idle
                // layers with the single opened-door layer. A pending animation
                // must not keep the stale stand3 layer above surviving items.
                bool staleTargetBoxLayer = instance.type == MechanicBlockTypes.TargetBox
                    && pair.Key.Contains(":layer:")
                    && instance.idleLayerIndex > 0;
                if (currentSpineKeys.Contains(pair.Key)
                    || instance.isPlayingAction
                    || visualStateOverrides.ContainsKey(pair.Key)
                    || (!staleTargetBoxLayer && runtime != null
                        && runtime.HasPendingAnimationRequest(instance.type, instance.x, instance.y)))
                {
                    continue;
                }

                staleSpineKeys.Add(pair.Key);
            }

            for (int i = 0; i < staleSpineKeys.Count; i++)
            {
                DestroySpineVisual(staleSpineKeys[i]);
            }
        }

        private void PruneStaleCrystalPathVisuals()
        {
            staleCrystalPathIds.Clear();
            foreach (var pair in crystalPathVisuals)
            {
                if (currentCrystalPathIds.Contains(pair.Key))
                {
                    continue;
                }

                staleCrystalPathIds.Add(pair.Key);
            }

            for (int i = 0; i < staleCrystalPathIds.Count; i++)
            {
                int id = staleCrystalPathIds[i];
                if (!crystalPathVisuals.TryGetValue(id, out CrystalPathAnimator animator))
                {
                    continue;
                }

                crystalPathVisuals.Remove(id);
                if (animator != null)
                {
                    animator.PlayDeathAndDestroy();
                    if (animator.IsBlockingGravity && !blockingCrystalPathAnimations.Contains(animator))
                    {
                        blockingCrystalPathAnimations.Add(animator);
                    }
                }
            }
        }

        public void CancelGravityFallVisuals()
        {
            var gravityVisualKeys = new List<string>();
            foreach (KeyValuePair<string, MechanicSpineVisualInstance> pair in spineVisuals)
            {
                if (pair.Value?.gravityFallCancellation != null)
                {
                    gravityVisualKeys.Add(pair.Key);
                }
            }

            for (int i = 0; i < gravityVisualKeys.Count; i++)
            {
                string key = gravityVisualKeys[i];
                if (spineVisuals.TryGetValue(key, out MechanicSpineVisualInstance instance))
                {
                    instance.actionToken++;
                    if (instance.gameObject != null)
                    {
                        instance.gameObject.transform.DOKill();
                    }
                }

                DestroySpineVisual(key);
            }
        }

        private void DestroySpineVisual(string key, bool preserveVisualStateOverride = false)
        {
            if (!preserveVisualStateOverride)
            {
                visualStateOverrides.Remove(key);
            }
            if (!spineVisuals.TryGetValue(key, out var instance))
            {
                return;
            }

            Action gravityFallCancellation = instance?.gravityFallCancellation;
            if (instance != null)
            {
                instance.gravityFallCancellation = null;
            }
            gravityFallCancellation?.Invoke();

            StopPreviewTipAudio(instance);
            if (instance?.gameObject != null)
            {
                // Unity destroys objects at the end of the frame. Disable the
                // renderer immediately so a removed special element cannot
                // remain visible for another WebGL frame.
                Renderer[] renderers = instance.gameObject.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        renderers[i].enabled = false;
                    }
                }
                instance.gameObject.SetActive(false);
                Destroy(instance.gameObject);
            }

            spineVisuals.Remove(key);
        }

        private System.Collections.IEnumerator CompleteTransientSpineAfterDelay(
            GameObject effectObject,
            float delay,
            Action onTimeout)
        {
            float elapsed = 0f;
            float resolvedDelay = Mathf.Max(0.1f, delay);
            while (effectObject != null && elapsed < resolvedDelay)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (effectObject != null)
            {
                onTimeout?.Invoke();
            }
        }

        private void DestroyTransientSpineObject(GameObject effectObject)
        {
            if (effectObject == null)
            {
                return;
            }

            transientSpineObjects.Remove(effectObject);
            Renderer[] renderers = effectObject.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = false;
                }
            }

            effectObject.SetActive(false);
            Destroy(effectObject);
        }

        private static string MakeSpineKey(int x, int y, int type)
        {
            return $"{x}:{y}:{type}";
        }

        private string MakeGravitySpineKey(int fromX, int fromY, int toX, int toY, int type)
        {
            gravityVisualSequence++;
            return $"gravity:{gravityVisualSequence}:{fromX}:{fromY}:{toX}:{toY}:{type}";
        }

        private static string MakeAnimationQueueKey(MechanicAnimationRequest request)
        {
            if (request.type == MechanicBlockTypes.Pipe && request.ownerId > 0)
            {
                return $"pipe-terminal:{request.ownerId}";
            }

            if (request.type == MechanicBlockTypes.Gopher && request.ownerId > 0)
            {
                return $"gopher:{request.ownerId}";
            }

            if (request.ownerId > 0 && request.position.x >= 0 && request.position.y >= 0)
            {
                return $"{request.type}:{request.ownerId}:{request.position.x}:{request.position.y}";
            }

            return $"{request.type}:{request.x}:{request.y}";
        }

        private static string MakeSpineLayerKey(string baseKey, int layerIndex)
        {
            return $"{baseKey}:layer:{layerIndex}";
        }

        private static string MakeTargetBoxItemSpineKey(int ownerId, int x, int y)
        {
            return $"targetbox-item:{ownerId}:{x}:{y}";
        }

        private static string MakeCupHolderLightSpineKey(int ownerId, int x, int y)
        {
            return $"cupholder-light:{ownerId}:{x}:{y}";
        }

        private static bool IsTargetBoxItemSpineKey(string key)
        {
            return key != null && key.StartsWith("targetbox-item:", StringComparison.Ordinal);
        }

        private static bool IsCupHolderLightSpineKey(string key)
        {
            return key != null && key.StartsWith("cupholder-light:", StringComparison.Ordinal);
        }

        private static bool IsCupHolderLightDeathRequest(MechanicAnimationRequest request)
        {
            return request.type == MechanicBlockTypes.CupHolder
                && request.isSubItem
                && request.action == MechanicAnimationAction.DieNoDestroy
                && request.ownerId > 0;
        }

        private void PlayCupHolderLightDeathRequest(MechanicAnimationRequest request, Action onComplete)
        {
            string key = MakeCupHolderLightSpineKey(
                request.ownerId,
                request.position.x,
                request.position.y);
            pendingCupHolderLightDeathKeys.Remove(key);
            if (!spineVisuals.TryGetValue(key, out MechanicSpineVisualInstance instance)
                || instance == null
                || instance.gameObject == null)
            {
                onComplete?.Invoke();
                return;
            }

            PlayMechanicAudio(
                request,
                CupHolderLightDieAnimation,
                ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1),
                MechanicAudioTrigger.AnimationStart);
            PlayCupHolderLightDeath(
                key,
                instance,
                onComplete,
                CreateMechanicAudioEventHandler(
                    request,
                    CupHolderLightDieAnimation,
                    ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1)),
                request,
                ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1));
        }

        private void PlayCupHolderLightDeath(
            string key,
            MechanicSpineVisualInstance instance,
            Action onComplete = null,
            Action<string> onEvent = null,
            MechanicAnimationRequest? audioRequest = null,
            Vector3? audioLocalPosition = null)
        {
            if (string.IsNullOrEmpty(key)
                || instance == null
                || instance.gameObject == null
                || instance.player == null)
            {
                onComplete?.Invoke();
                return;
            }

            var lightBlock = MechanicBlockDefs.CreateRuntimeBlock(
                MechanicBlockTypes.CupHolder,
                Mathf.Max(1, instance.variant));
            lightBlock.hp = instance.hp;
            lightBlock.state = instance.state;
            lightBlock.visualVariant = Mathf.Max(1, instance.variant);
            MechanicResolvedVisual particleVisual = MechanicVisualResolver.Resolve(
                visualRegistry,
                lightBlock,
                MechanicVisualPurpose.Board);
            ApplyDefaultParticleBinding(MechanicBlockTypes.CupHolder, ref particleVisual);
            if (particleVisual.itemDieParticlePrefab != null)
            {
#if !UNITY_LUNA
                SpawnConfiguredUiParticle(
                    particleVisual.itemDieParticlePrefab,
                    particleVisual,
                    ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1),
                    $"MechanicCupHolderLightParticle_{instance.x}_{instance.y}",
                    MechanicBlockTypes.CupHolder);
#endif
            }

            instance.isPlayingAction = true;
            instance.isPlayingPreviewTip = false;
            int actionToken = ++instance.actionToken;
            void FinishDeath()
            {
                if (instance.gameObject == null || instance.actionToken != actionToken)
                {
                    return;
                }

                DestroySpineVisual(key);
                onComplete?.Invoke();
            }

            if (audioRequest.HasValue)
            {
                PlayOnceWithMechanicAudioTimeline(
                    instance.player,
                    audioRequest.Value,
                    CupHolderLightDieAnimation,
                    audioLocalPosition ?? ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1),
                    onEvent,
                    FinishDeath);
            }
            else
            {
                instance.player.PlayOnceWithEvents(
                    CupHolderLightDieAnimation,
                    onEvent,
                    FinishDeath);
            }
        }

        private static bool TryGetIdleLayerAnimations(MechanicResolvedVisual visual, out string[] layerAnimations)
        {
            layerAnimations = null;
            if (string.IsNullOrEmpty(visual.idleLayerAnimations))
            {
                return false;
            }

            string[] parts = visual.idleLayerAnimations.Split('/');
            var animations = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string animation = parts[i]?.Trim();
                if (!string.IsNullOrEmpty(animation))
                {
                    animations.Add(animation);
                }
            }

            if (animations.Count == 0)
            {
                return false;
            }

            layerAnimations = animations.ToArray();
            return true;
        }

        private void DestroyIdleLayerSpineVisuals(string baseKey)
        {
            var layerKeys = new List<string>();
            foreach (var pair in spineVisuals)
            {
                if (pair.Key.StartsWith($"{baseKey}:layer:", StringComparison.Ordinal))
                {
                    layerKeys.Add(pair.Key);
                }
            }

            foreach (string layerKey in layerKeys)
            {
                DestroySpineVisual(layerKey);
            }
        }

        private void DrawCupHolderCups(MechanicMultiCellEntity entity)
        {
            if (entity?.cupHolderCups == null)
            {
                return;
            }

            if (DrawCupHolderLightSpines(entity))
            {
                return;
            }

            Sprite cupSprite = ResolveCupHolderCupSprite(entity.block);
            if (cupSprite == null)
            {
                return;
            }

            for (int y = 0; y < entity.height; y++)
            {
                for (int x = 0; x < entity.width; x++)
                {
                    if (!entity.cupHolderCups[x, y])
                    {
                        continue;
                    }

                    DrawSingleCellSprite(
                        entity.anchorX + x,
                        entity.anchorY + y,
                        cupSprite,
                        $"MechanicCup_{entity.id}_{x}_{y}",
                        GameplaySortingOrders.MechanicContent,
                        ContentZOffset);
                }
            }
        }

        private bool DrawCupHolderLightSpines(MechanicMultiCellEntity entity)
        {
            if (entity?.block == null)
            {
                return false;
            }

            var visual = MechanicVisualResolver.Resolve(visualRegistry, entity.block, MechanicVisualPurpose.Board);
            if (visual.spinePrefab == null)
            {
                return false;
            }

            visual.idleAnimation = CupHolderLightIdleAnimation;
            visual.idleLayerAnimations = null;
            visual.loopIdle = true;
            string rackKey = MakeSpineKey(entity.anchorX, entity.anchorY, entity.block.type);
            spineVisuals.TryGetValue(rackKey, out var rackInstance);
            bool isHorizontal = entity.width >= entity.height;

            for (int y = 0; y < entity.height; y++)
            {
                for (int x = 0; x < entity.width; x++)
                {
                    if (!entity.cupHolderCups[x, y])
                    {
                        continue;
                    }

                    int cellX = entity.anchorX + x;
                    int cellY = entity.anchorY + y;
                    string itemKey = MakeCupHolderLightSpineKey(entity.id, cellX, cellY);
                    currentSpineKeys.Add(itemKey);
                    Vector3 cellLocalPos = gridView.GetCellWorldPosition(cellX, cellY);
                    int boneIndex = isHorizontal ? x + 1 : entity.height - y;
                    string boneName = isHorizontal
                        ? $"light1_{boneIndex}"
                        : $"light2_{boneIndex}";
                    if (rackInstance?.player != null
                        && rackInstance.player.TryGetBoneWorldPosition(
                            boneName,
                            out Vector3 boneWorldPosition))
                    {
                        cellLocalPos = gridView.transform.InverseTransformPoint(boneWorldPosition);
                        cellLocalPos.z = 0f;
                    }

                    var instance = GetOrCreateSpineVisual(
                        itemKey,
                        cellX,
                        cellY,
                        entity.block,
                        visual,
                        $"MechanicCupHolderLight_{entity.id}_{x}_{y}",
                        GameplaySortingOrders.MechanicContent,
                        ContentZOffset,
                        cellLocalPos,
                        1,
                        1);

                    if (instance == null || instance.gameObject == null)
                    {
                        continue;
                    }

                    instance.alignBoneEveryFrame = false;
                    instance.alignBoneName = null;
                }
            }

            return true;
        }

        private Sprite ResolveCupHolderCupSprite(MechanicBlock block)
        {
            if (block == null)
            {
                return null;
            }

            if (visualRegistry != null && visualRegistry.TryGetBinding(block.type, block.visualVariant > 0 ? block.visualVariant : block.variant, out var binding))
            {
                if (binding.TryGetHpState(block.hp, out var currentHpState) && currentHpState.contentSprite != null)
                {
                    return currentHpState.contentSprite;
                }

                if (binding.contentSprite != null)
                {
                    return binding.contentSprite;
                }

                if (binding.TryGetHpState(1, out var hpState) && hpState.boardSprite != null)
                {
                    return hpState.boardSprite;
                }

                return binding.goalSprite != null ? binding.goalSprite : binding.boardSprite;
            }

            return null;
        }

        private void DrawTargetBoxItems(MechanicMultiCellEntity entity)
        {
            if (entity?.targetBoxItems == null || entity.block == null)
            {
                return;
            }

            // The runtime opens the container before the animation starts.
            // Respect the pre-animation door state so items stay hidden until
            // the opening effect begins, then draw each surviving item.
            MechanicBlock displayedDoor = ResolveVisualStateBlock(entity.anchorX, entity.anchorY, entity.block);
            if (displayedDoor.hp > 1)
            {
                return;
            }

            if (DrawTargetBoxItemSpines(entity))
            {
                return;
            }

            Sprite itemSprite = ResolveTargetBoxItemSprite(entity.block);
            if (itemSprite == null)
            {
                return;
            }

            for (int y = 0; y < entity.height; y++)
            {
                for (int x = 0; x < entity.width; x++)
                {
                    if (!entity.targetBoxItems[x, y])
                    {
                        continue;
                    }

                    DrawSingleCellSprite(
                        entity.anchorX + x,
                        entity.anchorY + y,
                        itemSprite,
                        $"MechanicTargetItem_{entity.id}_{x}_{y}",
                        GameplaySortingOrders.MechanicContent,
                        ContentZOffset);
                }
            }
        }

        private bool DrawTargetBoxItemSpines(MechanicMultiCellEntity entity)
        {
            var itemBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.TargetBox, 1);
            itemBlock.hp = 1;
            itemBlock.state = 1;
            itemBlock.variant = 1;
            itemBlock.visualVariant = 1;
            var visual = MechanicVisualResolver.Resolve(visualRegistry, itemBlock, MechanicVisualPurpose.Board);
            if (visual.spinePrefab == null)
            {
                return false;
            }
            // The loose bear/item inside the box uses stand2. Feed that state
            // into GetOrCreateSpineVisual so Refresh does not first restart the
            // registry idle and then restart stand2 again for every item.
            visual.idleAnimation = TargetBoxItemIdleAnimation;
            visual.loopIdle = true;
            Sprite fallbackSprite = ResolveTargetBoxItemSprite(entity.block);

            for (int y = 0; y < entity.height; y++)
            {
                for (int x = 0; x < entity.width; x++)
                {
                    if (!entity.targetBoxItems[x, y])
                    {
                        continue;
                    }
                    
                    int cellX = entity.anchorX + x ;
                    int cellY = entity.anchorY + y ;
                    string itemKey = MakeTargetBoxItemSpineKey(entity.id, cellX, cellY);
                    Vector3 cellLocalPos = gridView.GetCellWorldPosition(cellX, cellY);
                    var instance = GetOrCreateSpineVisual(
                        itemKey,
                        cellX,
                        cellY,
                        itemBlock,
                        visual,
                        $"MechanicTargetItem_{entity.id}_{x}_{y}",
                        GameplaySortingOrders.MechanicContent,
                        ContentZOffset,
                        cellLocalPos,
                        // Each bear/item is one board cell. The containing
                        // TargetBox is 2x2, but using that size here scales
                        // every individual item to the full box.
                        1,
                        1);

                    if (instance == null || instance.gameObject == null)
                    {
                        if (fallbackSprite != null)
                        {
                            DrawSingleCellSprite(
                                cellX,
                                cellY,
                                fallbackSprite,
                                $"MechanicTargetItem_{entity.id}_{x}_{y}",
                                GameplaySortingOrders.MechanicContent,
                                ContentZOffset);
                        }
                        continue;
                    }
                    currentSpineKeys.Add(itemKey);
                    //人工修改一波偏移
                    if (!instance.isPlayingAction)
                    {
                        if (string.IsNullOrEmpty(visual.anchorBoneName))
                        {
                            Vector2 itemOffset = Vector2.zero;
                            if(x == 0 && y == 0) itemOffset = new Vector2(0.13f,-0.22f);
                            if(x == 0 && y == 1) itemOffset = new Vector2(0.13f,-0.4f);
                            if(x == 1 && y == 0) itemOffset = new Vector2(-0.09f,-0.22f);
                            if(x == 1 && y == 1) itemOffset = new Vector2(-0.09f, -0.4f);

                            instance.alignBoneEveryFrame = true;
                            instance.alignBoneName = TargetBoxItemAnchorBoneName;
                            instance.alignTargetLocalPosition = cellLocalPos + new Vector3(itemOffset.x, itemOffset.y, instance.zOffset);
                            if (!spineBoneAlignmentVisuals.Contains(instance))
                            {
                                spineBoneAlignmentVisuals.Add(instance);
                            }
                        }

                        AlignSpineBoneToLocalPosition(instance, instance.alignBoneName, instance.alignTargetLocalPosition);
                    }
                }
            }

            return true;
        }

        private Sprite ResolveTargetBoxItemSprite(MechanicBlock block)
        {
            if (block == null)
            {
                return null;
            }

            var itemBlock = MechanicBlockDefs.CreateRuntimeBlock(MechanicBlockTypes.TargetBox, 1);
            itemBlock.hp = 1;
            itemBlock.state = 1;
            itemBlock.variant = 1;
            itemBlock.visualVariant = 1;
            var visual = MechanicVisualResolver.Resolve(visualRegistry, itemBlock, MechanicVisualPurpose.Board);
            if (visual.contentSprite != null)
            {
                return visual.contentSprite;
            }

            return MechanicVisualResolver.GetSprite(visualRegistry, itemBlock, MechanicVisualPurpose.Goal);
        }
        private void DrawSingleCellSprite(int x, int y, Sprite sprite, string objectName, int sortingOrder, float zOffset)
        {
            if (sprite == null)
            {
                return;
            }

            GameObject obj = RentSpawnedSpriteObject(objectName);
            obj.transform.localPosition = gridView.GetCellWorldPosition(x, y) + new Vector3(0f, 0f, zOffset);

            var renderer = obj.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;

            Vector2 spriteSize = sprite.bounds.size;
            Vector2 fitSize = ResolveSingleCellVisualSize();
            obj.transform.localScale = new Vector3(fitSize.x / spriteSize.x, fitSize.y / spriteSize.y, 1f);
        }

        private GameObject RentSpawnedSpriteObject(string objectName)
        {
            GameObject obj = null;
            while (spawnedSpritePool.Count > 0 && obj == null)
            {
                obj = spawnedSpritePool.Pop();
            }

            if (obj == null)
            {
                obj = new GameObject(objectName);
                obj.AddComponent<SpriteRenderer>();
            }
            else
            {
                obj.name = objectName;
            }

            obj.transform.SetParent(gridView.transform, false);
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localRotation = Quaternion.identity;
            obj.transform.localScale = Vector3.one;

            SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = obj.AddComponent<SpriteRenderer>();
            }
            renderer.sprite = null;
            renderer.color = Color.white;
            renderer.sortingOrder = 0;
            obj.SetActive(true);
            spawned.Add(obj);
            return obj;
        }

        private void ClearSpawnedSprites()
        {
            foreach (var obj in spawned)
            {
                if (obj != null)
                {
                    obj.SetActive(false);
                    spawnedSpritePool.Push(obj);
                }
            }

            spawned.Clear();
        }

        public void ClearForWin()
        {
            clearedForWin = true;
            ClearAllMechanicVisuals();
        }

        public void ClearForLevelReload()
        {
            clearedForWin = false;
            hasRuntimeVisualSignature = false;
            lastRuntimeVisualSignature = 0;
            ClearAllMechanicVisuals();
        }

        public void RemoveCurtainVisuals(int anchorX, int anchorY, int ownerId)
        {
            DestroySpineVisual(MakeSpineKey(anchorX, anchorY, MechanicBlockTypes.Curtain));
            string ownerSuffix = "_" + ownerId;
            foreach (GameObject transientObject in new List<GameObject>(transientSpineObjects))
            {
                if (transientObject != null
                    && transientObject.name.StartsWith("CurtainGetFly_", StringComparison.Ordinal)
                    && transientObject.name.EndsWith(ownerSuffix, StringComparison.Ordinal))
                {
                    DestroyTransientSpineObject(transientObject);
                }
            }
        }

        private void ClearAllMechanicVisuals()
        {
            animationQueues.Clear();
            visualStateOverrides.Clear();
            suppressedSpineKeys.Clear();
            pendingCupHolderLightDeathKeys.Clear();
            currentSpineKeys.Clear();
            currentCrystalPathIds.Clear();
            spineBoneAlignmentVisuals.Clear();
            foreach (GameObject transientObject in new List<GameObject>(transientSpineObjects))
            {
                DestroyTransientSpineObject(transientObject);
            }
            transientSpineObjects.Clear();
            foreach (var pair in mailBoxBreadOverlayPlayers)
            {
                if (pair.Value != null)
                {
                    pair.Value.gameObject.SetActive(false);
                    Destroy(pair.Value.gameObject);
                }
            }
            mailBoxBreadOverlayPlayers.Clear();
            uiParticleBoneFollows.Clear();
            activeAnimationQueues.Clear();
            ClearSpawnedSprites();
            foreach (var pair in new List<KeyValuePair<string, MechanicSpineVisualInstance>>(spineVisuals))
            {
                DestroySpineVisual(pair.Key);
            }

            foreach (CrystalPathAnimator animator in blockingCrystalPathAnimations)
            {
                if (animator != null)
                {
                    animator.gameObject.SetActive(false);
                    Destroy(animator.gameObject);
                }
            }
            blockingCrystalPathAnimations.Clear();

            foreach (var pair in new List<KeyValuePair<int, CrystalPathAnimator>>(crystalPathVisuals))
            {
                if (pair.Value != null)
                {
                    pair.Value.gameObject.SetActive(false);
                    Destroy(pair.Value.gameObject);
                }
            }

            crystalPathVisuals.Clear();

            if (uiParticleRoot != null)
            {
                uiParticleRoot.gameObject.SetActive(false);
                Destroy(uiParticleRoot.gameObject);
                uiParticleRoot = null;
                uiParticleCanvas = null;
            }

            // Temporary mechanic Spine effects are intentionally not kept in
            // spineVisuals. Sweep the board hierarchy so a win cannot leave one
            // of those siblings visible after the overlay controller is disabled.
            if (gridView != null)
            {
                MechanicSpinePlayer[] remainingPlayers =
                    gridView.GetComponentsInChildren<MechanicSpinePlayer>(true);
                for (int i = 0; i < remainingPlayers.Length; i++)
                {
                    MechanicSpinePlayer remainingPlayer = remainingPlayers[i];
                    if (remainingPlayer != null && remainingPlayer.gameObject != gameObject)
                    {
                        remainingPlayer.gameObject.SetActive(false);
                        Destroy(remainingPlayer.gameObject);
                    }
                }
            }
        }

        private void OnDestroy()
        {
#if UNITY_LUNA
            if (runtime != null)
            {
                runtime.CupHolderLightRemoved -= HandleCupHolderLightRemoved;
            }
#endif
            ClearAllMechanicVisuals();
        }
    }
}
