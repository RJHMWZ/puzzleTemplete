using System;
using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Views;
using DG.Tweening;
using MechanicPuzzle.Shared;
using TMPro;
using UnityEngine;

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

		private static readonly string[] CurtainGetTargetBoneNames = new string[3] { "num_color", "color", "target_shadow" };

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

		private const float CurtainHorizontalScaleMultiplier = 1f;

		private const float CurtainVerticalScaleMultiplier = 1f;

		private const float CurtainTopEdgeOffsetCells = 0.56f;

		private const float CurtainGetFlyDuration = 0.38f;

		private const float TransientSpineSafetyTimeout = 4f;

		private const float RuntimeVisualSafetyPollInterval = 0.25f;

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

		private const float LunaCoffeeUiParticleScale = 20f;

		private const int LunaIdleBoneAlignmentInterval = 4;

		private GridView gridView;

		private MechanicBoardRuntime runtime;

		private MechanicVisualRegistry visualRegistry;

		private Canvas uiParticleCanvas;

		private RectTransform uiParticleRoot;

		private bool clearedForWin;

		private bool hasRuntimeVisualSignature;

		private int lastRuntimeVisualSignature;

		private float nextRuntimeVisualSafetyPollTime;

		private static bool IsCoffeeUiParticleAdapter(MonoBehaviour adapter)
		{
			if (adapter == null)
			{
				return false;
			}
			string typeName = adapter.GetType().Name;
			return typeName == "UIParticle" || typeName == "Coffee.UIExtensions.UIParticle";
		}

		public void Bind(GridView targetGridView, MechanicBoardRuntime boardRuntime, MechanicVisualRegistry registry = null)
		{
			bool runtimeChanged = runtime != boardRuntime;
			bool bindingChanged = gridView != targetGridView || runtimeChanged || visualRegistry != registry;
			if (runtimeChanged && runtime != null)
			{
				runtime.CupHolderLightRemoved -= HandleCupHolderLightRemoved;
			}
			if (bindingChanged)
			{
				ClearAllMechanicVisuals();
			}
			clearedForWin = false;
			hasRuntimeVisualSignature = false;
			lastRuntimeVisualSignature = 0;
			nextRuntimeVisualSafetyPollTime = 0f;
			gridView = targetGridView;
			runtime = boardRuntime;
			visualRegistry = registry;
			if (runtimeChanged && runtime != null)
			{
				runtime.CupHolderLightRemoved += HandleCupHolderLightRemoved;
			}
			Refresh();
		}

		private void LateUpdate()
		{
			if (gridView == null)
			{
				return;
			}
			bool updateIdleBoneAlignment = Time.frameCount % 4 == 0;
			for (int i = 0; i < spineBoneAlignmentVisuals.Count; i++)
			{
				MechanicSpineVisualInstance instance = spineBoneAlignmentVisuals[i];
				if (instance != null && !(instance.gameObject == null) && instance.alignBoneEveryFrame && (updateIdleBoneAlignment || instance.isPlayingAction || instance.isPlayingPreviewTip))
				{
					AlignSpineBoneToLocalPosition(instance, instance.alignBoneName, instance.alignTargetLocalPosition);
				}
			}
			for (int j = uiParticleBoneFollows.Count - 1; j >= 0; j--)
			{
				UiParticleBoneFollow follow = uiParticleBoneFollows[j];
				Vector3 boneWorldPosition;
				if (follow == null || follow.particle == null || follow.player == null)
				{
					uiParticleBoneFollows.RemoveAt(j);
				}
				else if (follow.player.TryGetBoneWorldPosition(follow.boneName, out boneWorldPosition))
				{
					Vector3 particleLocalPosition = gridView.transform.InverseTransformPoint(boneWorldPosition);
					SetUiParticlePosition(follow.particle, particleLocalPosition, follow.offset);
				}
			}
			if (!clearedForWin && runtime != null && gridView != null && !(Time.unscaledTime < nextRuntimeVisualSafetyPollTime))
			{
				nextRuntimeVisualSafetyPollTime = Time.unscaledTime + 0.25f;
				int visualSignature = ComputeRuntimeVisualSignature();
				if (!hasRuntimeVisualSignature || visualSignature != lastRuntimeVisualSignature)
				{
					Refresh();
					return;
				}
				PruneStaleSpineVisuals();
				PruneStaleCrystalPathVisuals();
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
			foreach (MechanicMultiCellEntity entity in runtime.MultiCellEntities)
			{
				if (entity?.block != null && !entity.isOverlay)
				{
					MechanicBlock drawBlock2 = ResolveVisualStateBlock(entity.anchorX, entity.anchorY, entity.block);
					ResolveRenderLayer(drawBlock2, out var sortingOrder2, out var zOffset2, out var _);
					DrawMechanicVisual(entity.anchorX, entity.anchorY, drawBlock2, $"MechanicMultiCell_{entity.id}_{drawBlock2.type}_{drawBlock2.variant}", sortingOrder2, zOffset2);
					if (entity.block.type == 8)
					{
						DrawCupHolderCups(entity);
					}
					else if (entity.block.type == 6)
					{
						DrawTargetBoxItems(entity);
					}
				}
			}
			foreach (MechanicCrystalPathEntity entity3 in runtime.CrystalPathEntities)
			{
				DrawCrystalPath(entity3);
			}
			foreach (MechanicCurtainRuntimeEntity entity2 in runtime.CurtainEntities)
			{
				DrawCurtain(entity2);
			}
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					MechanicCell cell = runtime.cells[x, y];
					if (cell?.baseBlock != null && !cell.HasMultiCell && (!cell.HasCrystalPath || !MechanicBlockTypes.IsCrystal(cell.baseBlock.type)) && MechanicVisualResolver.HasBoardSpineVisual(visualRegistry, cell.baseBlock))
					{
						MechanicBlock drawBlock = ResolveVisualStateBlock(x, y, cell.baseBlock);
						ResolveRenderLayer(drawBlock, out var sortingOrder, out var zOffset, out var objectPrefix);
						DrawMechanicVisual(x, y, drawBlock, $"{objectPrefix}_{x}_{y}_{drawBlock.type}_{drawBlock.variant}", sortingOrder, zOffset);
					}
					if (cell?.overlayBlock != null && cell.overlayBlock.type != 20)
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
			int hash = 17;
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					MechanicCell cell = runtime.cells[x, y];
					hash = MixRuntimeVisualSignature(hash, cell?.multiCellOwnerId ?? 0);
					hash = MixRuntimeVisualSignature(hash, cell?.crystalPathOwnerId ?? 0);
					hash = MixRuntimeVisualSignature(hash, cell?.crystalPathIndex ?? 0);
					hash = MixRuntimeVisualSignature(hash, cell?.pipePathOwnerId ?? 0);
					hash = MixRuntimeVisualSignature(hash, cell?.pipePathIndex ?? 0);
					hash = MixRuntimeVisualSignature(hash, cell?.curtainOwnerId ?? 0);
					hash = MixRuntimeVisualSignature(hash, (cell != null && cell.isMultiCellAnchor) ? 1 : 0);
					hash = MixRuntimeVisualSignature(hash, cell?.baseBlock);
					hash = MixRuntimeVisualSignature(hash, cell?.overlayBlock);
				}
			}
			foreach (MechanicMultiCellEntity entity4 in runtime.MultiCellEntities)
			{
				if (entity4 == null)
				{
					hash = MixRuntimeVisualSignature(hash, 0);
					continue;
				}
				hash = MixRuntimeVisualSignature(hash, entity4.id);
				hash = MixRuntimeVisualSignature(hash, entity4.anchorX);
				hash = MixRuntimeVisualSignature(hash, entity4.anchorY);
				hash = MixRuntimeVisualSignature(hash, entity4.width);
				hash = MixRuntimeVisualSignature(hash, entity4.height);
				hash = MixRuntimeVisualSignature(hash, entity4.isOverlay ? 1 : 0);
				hash = MixRuntimeVisualSignature(hash, entity4.block);
				hash = MixRuntimeVisualSignature(hash, entity4.cupHolderCups);
				hash = MixRuntimeVisualSignature(hash, entity4.targetBoxItems);
			}
			foreach (MechanicCrystalPathEntity entity3 in runtime.CrystalPathEntities)
			{
				hash = MixRuntimeVisualSignature(hash, entity3?.id ?? 0);
				hash = MixRuntimeVisualSignature(hash, entity3?.direction ?? 0);
				if (entity3?.cells == null)
				{
					continue;
				}
				foreach (Vector2Int cell3 in entity3.cells)
				{
					hash = MixRuntimeVisualSignature(hash, cell3.x);
					hash = MixRuntimeVisualSignature(hash, cell3.y);
				}
			}
			foreach (MechanicPipePathEntity entity2 in runtime.PipePathEntities)
			{
				hash = MixRuntimeVisualSignature(hash, entity2?.id ?? 0);
				hash = MixRuntimeVisualSignature(hash, entity2?.startDirection ?? 0);
				if (entity2?.cells == null)
				{
					continue;
				}
				foreach (Vector2Int cell2 in entity2.cells)
				{
					hash = MixRuntimeVisualSignature(hash, cell2.x);
					hash = MixRuntimeVisualSignature(hash, cell2.y);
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

		private static int MixRuntimeVisualSignature(int hash, int value)
		{
			return hash * 31 + value;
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
			hash = MixRuntimeVisualSignature(hash, (block != null && block.isOverlay) ? 1 : 0);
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
			ResolveRenderLayer(drawBlock, out var sortingOrder, out var zOffset, out var objectPrefix);
			DrawMechanicVisual(x, y, drawBlock, $"{objectPrefix}_{x}_{y}_{drawBlock.type}_{drawBlock.variant}", sortingOrder, zOffset);
		}

		private void DrawCurtain(MechanicCurtainRuntimeEntity entity)
		{
			if (entity?.block != null)
			{
				MechanicBlock drawBlock = ResolveVisualStateBlock(entity.anchorX, entity.anchorY, entity.block);
				ResolveRenderLayer(drawBlock, out var sortingOrder, out var zOffset, out var objectPrefix);
				DrawMechanicVisual(entity.anchorX, entity.anchorY, drawBlock, $"{objectPrefix}_{entity.id}_{drawBlock.variant}", sortingOrder, zOffset);
			}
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
				sortingOrder = (isOverlay ? 300 : 100);
				zOffset = (isOverlay ? (-0.23f) : (-0.2f));
				objectPrefix = ((!isOverlay) ? "MechanicBaseSpine" : ((block != null && block.type == 20) ? "MechanicCurtain" : "MechanicOverlay"));
				break;
			case MechanicRenderPurpose.Content:
				sortingOrder = 200;
				zOffset = -0.24f;
				objectPrefix = "MechanicContent";
				break;
			case MechanicRenderPurpose.StateEffect:
				sortingOrder = 400;
				zOffset = -0.25f;
				objectPrefix = "MechanicStateEffect";
				break;
			case MechanicRenderPurpose.InteractionEffect:
				sortingOrder = 410;
				zOffset = -0.255f;
				objectPrefix = "MechanicInteractionEffect";
				break;
			case MechanicRenderPurpose.DestroyEffect:
				sortingOrder = 500;
				zOffset = -0.26f;
				objectPrefix = "MechanicDestroyEffect";
				break;
			case MechanicRenderPurpose.BoardEffect:
				sortingOrder = 600;
				zOffset = -0.27f;
				objectPrefix = "MechanicBoardEffect";
				break;
			case MechanicRenderPurpose.Fly:
				sortingOrder = 800;
				zOffset = -0.26f;
				objectPrefix = "MechanicFly";
				break;
			case MechanicRenderPurpose.Text:
				sortingOrder = 1000;
				zOffset = -0.27f;
				objectPrefix = "MechanicText";
				break;
			case MechanicRenderPurpose.Movement:
				sortingOrder = 700;
				zOffset = -0.3f;
				objectPrefix = "MechanicMovement";
				break;
			default:
				sortingOrder = 100;
				zOffset = -0.2f;
				objectPrefix = "MechanicBaseSpine";
				break;
			}
		}

		private static bool TryGetActionRenderPurpose(MechanicAnimationAction action, out MechanicRenderPurpose purpose)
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

		private void ApplyRenderPurpose(MechanicSpineVisualInstance instance, MechanicBlock block, MechanicRenderPurpose purpose)
		{
			if (instance != null && !(instance.gameObject == null) && block != null)
			{
				ResolveRenderLayer(block, purpose, out var sortingOrder, out var zOffset, out var _);
				instance.sortingOrder = sortingOrder;
				instance.zOffset = zOffset;
				instance.player.SetSortingOrder(sortingOrder);
				Vector3 position = instance.gameObject.transform.localPosition;
				position.z = zOffset;
				instance.gameObject.transform.localPosition = position;
			}
		}

		private void RestoreBoardRenderLayer(MechanicSpineVisualInstance instance, MechanicBlock block)
		{
			if (instance != null && !(instance.gameObject == null) && block != null)
			{
				ResolveRenderLayer(block, out var sortingOrder, out var zOffset, out var _);
				instance.sortingOrder = sortingOrder;
				instance.zOffset = zOffset;
				instance.player.SetSortingOrder(sortingOrder);
				Vector3 position = instance.gameObject.transform.localPosition;
				position.z = zOffset;
				instance.gameObject.transform.localPosition = position;
			}
		}

		private void DrawCrystalPath(MechanicCrystalPathEntity entity)
		{
			if (entity == null || entity.cells.Count == 0)
			{
				return;
			}
			Vector2Int headCell = entity.cells[0];
			MechanicBlock headBlock = runtime.cells[headCell.x, headCell.y]?.baseBlock;
			if (headBlock == null || headBlock.variant < 1 || headBlock.variant > 4)
			{
				return;
			}
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, headBlock, MechanicVisualPurpose.Board);
			if (visual.spinePrefab == null)
			{
				DrawLegacyCrystalPath(entity, headBlock);
				return;
			}
			currentCrystalPathIds.Add(entity.id);
			if (!crystalPathVisuals.TryGetValue(entity.id, out var animator) || animator == null)
			{
				GameObject obj = new GameObject($"MechanicCrystalPath_{entity.id}");
				obj.transform.SetParent(gridView.transform, false);
				obj.transform.localPosition = Vector3.zero;
				animator = obj.AddComponent<CrystalPathAnimator>();
				crystalPathVisuals[entity.id] = animator;
			}
			MechanicAnimationRequest cutAudioRequest = new MechanicAnimationRequest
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
			Vector3 cutAudioLocalPosition = gridView.GetCellWorldPosition(headCell.x, headCell.y);
			ResolveCrystalPencilSprites(headBlock.type, entity.direction, out var completePencilSprite, out var pencilBodySprite, out var pencilPointSprite);
			animator.SetDirection(entity.direction);
			animator.Configure(gridView.transform, visual.spinePrefab, completePencilSprite, pencilBodySprite, pencilPointSprite, visual, entity.cells, gridView.GetCellWorldPosition, gridView.CellSize, ResolveSingleCellVisualSize().x, gridView.CellSpacing, entity.id, headBlock.type, delegate(string animationName)
			{
				PlayMechanicAudio(cutAudioRequest, animationName, cutAudioLocalPosition, MechanicAudioTrigger.AnimationStart);
			}, delegate(string animationName)
			{
				PlayMechanicAudio(cutAudioRequest, animationName, cutAudioLocalPosition, MechanicAudioTrigger.AnimationComplete);
			});
		}

		private void DrawLegacyCrystalPath(MechanicCrystalPathEntity entity, MechanicBlock headBlock)
		{
			ResolveRenderLayer(headBlock, out var sortingOrder, out var zOffset, out var _);
			DrawMechanicVisual(entity.cells[0].x, entity.cells[0].y, headBlock, $"MechanicCrystalBase_{entity.id}", sortingOrder, zOffset - 0.01f);
			if (entity.cells.Count > 1)
			{
				Vector2Int first = entity.cells[1];
				Vector2Int last = entity.cells[entity.cells.Count - 1];
				Vector3 firstPos = gridView.GetCellWorldPosition(first.x, first.y);
				Vector3 lastPos = gridView.GetCellWorldPosition(last.x, last.y);
				Vector3 center = (firstPos + lastPos) * 0.5f;
				GameObject obj = RentSpawnedSpriteObject($"MechanicCrystalColumn_{entity.id}");
				obj.transform.localPosition = center + new Vector3(0f, 0f, -0.215f);
				SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>();
				MechanicBlock extensionBlock = MechanicBlockDefs.CreateRuntimeBlock(headBlock.type, entity.direction + 4);
				renderer.sprite = MechanicVisualFactory.GetSprite(visualRegistry, extensionBlock);
				renderer.color = Color.white;
				renderer.sortingOrder = sortingOrder;
				if (renderer.sprite != null)
				{
					int extensionCount = entity.cells.Count - 1;
					Vector2 extensionSize = ResolveMechanicFitSize((entity.direction != 2 && entity.direction != 4) ? 1 : extensionCount, (entity.direction != 1 && entity.direction != 3) ? 1 : extensionCount);
					float width = extensionSize.x;
					float height = extensionSize.y;
					Vector2 spriteSize = renderer.sprite.bounds.size;
					obj.transform.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
				}
			}
		}

		private void ResolveCrystalPencilSprites(int type, int direction, out Sprite completeSprite, out Sprite bodySprite, out Sprite pointSprite)
		{
			completeSprite = null;
			bodySprite = null;
			pointSprite = null;
			int completeVariant = Mathf.Clamp(direction, 1, 4) + 4;
			if (visualRegistry != null && visualRegistry.TryGetBinding(type, completeVariant, out var binding) && binding != null && binding.boardSprite != null)
			{
				completeSprite = binding.boardSprite;
				bodySprite = binding.contentSprite;
				pointSprite = binding.flySprite;
				if (bodySprite != null && pointSprite != null)
				{
					return;
				}
			}
			Debug.LogError($"[MechanicOverlayView] Missing serialized pencil pieces for Crystal variant {completeVariant}.");
		}

		private void DrawMechanicVisual(int x, int y, MechanicBlock block, string objectName, int sortingOrder, float zOffset)
		{
			MechanicBlockDef def = MechanicBlockDefs.Get(block.type, block.variant);
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
			ApplyPipeVisualOverrides(x, y, block, ref visual);
			bool isMultiCell = visual.isMultiCell || def.isMultiCellVisual;
			int visualWidth = ((visual.isMultiCell && visual.width > 0) ? visual.width : def.width);
			int visualHeight = ((visual.isMultiCell && visual.height > 0) ? visual.height : def.height);
			Vector3 localPos = ((block.type == 20) ? ResolveCurtainLocalPosition(x, y, visualWidth, visualHeight) : ResolveMechanicLocalPosition(x, y, (!isMultiCell) ? 1 : visualWidth, (!isMultiCell) ? 1 : visualHeight));
			if (visual.spinePrefab != null)
			{
				DrawSpineVisual(x, y, block, visual, objectName, sortingOrder, zOffset, localPos, visualWidth, visualHeight);
				return;
			}
			GameObject obj = RentSpawnedSpriteObject(objectName);
			obj.transform.localPosition = localPos + new Vector3(0f, 0f, zOffset);
			SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>();
			renderer.sprite = MechanicVisualFactory.GetSprite(visualRegistry, block);
			if (block.type == 20)
			{
				renderer.color = MechanicVisualFactory.GetTint(block);
			}
			renderer.sortingOrder = sortingOrder;
			if (!(renderer.sprite == null))
			{
				Vector2 spriteSize = renderer.sprite.bounds.size;
				Vector2 fitSize = ((block.type == 3) ? ResolveFullCellVisualSize() : ((block.type == 20) ? ResolveCoveredVisualSize(visualWidth, visualHeight) : ResolveMechanicFitSize(visualWidth, visualHeight)));
				float width = fitSize.x;
				float height = fitSize.y;
				obj.transform.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
			}
		}

		private MechanicBlock ResolveVisualStateBlock(int x, int y, MechanicBlock block)
		{
			if (block == null)
			{
				return null;
			}
			string key = MakeSpineKey(x, y, block.type);
			VisualStateOverride stateOverride;
			return (visualStateOverrides.TryGetValue(key, out stateOverride) && stateOverride?.block != null) ? stateOverride.block : block;
		}

		private int BeginVisualStateOverride(MechanicAnimationRequest request, bool isPreview = false)
		{
			if (!ShouldUseVisualStateOverride(request, isPreview))
			{
				return 0;
			}
			int fromVariant = ((request.fromVariant > 0) ? request.fromVariant : request.variant);
			MechanicBlock block = MechanicBlockDefs.CreateRuntimeBlock(request.type, fromVariant);
			block.hp = request.hp;
			block.state = request.state;
			block.visualVariant = fromVariant;
			block.color = request.color;
			string key = MakeSpineKey(request.x, request.y, request.type);
			VisualStateOverride existing;
			int token = ((!visualStateOverrides.TryGetValue(key, out existing) || existing == null) ? 1 : (existing.token + 1));
			visualStateOverrides[key] = new VisualStateOverride
			{
				block = block,
				token = token
			};
			return token;
		}

		private void EndVisualStateOverride(MechanicAnimationRequest request, int token)
		{
			if (token != 0)
			{
				string key = MakeSpineKey(request.x, request.y, request.type);
				if (visualStateOverrides.TryGetValue(key, out var stateOverride) && stateOverride != null && stateOverride.token == token)
				{
					visualStateOverrides.Remove(key);
				}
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
			if (isPreview && request.type == 3)
			{
				return true;
			}
			if (request.type == 6)
			{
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
			int fromVariant = ((request.fromVariant > 0) ? request.fromVariant : request.variant);
			MechanicBlock block = MechanicBlockDefs.CreateRuntimeBlock(request.type, fromVariant);
			block.hp = request.hp;
			block.state = request.state;
			block.visualVariant = fromVariant;
			block.color = request.color;
			return MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board).stateChangeAsOverlayEffect;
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
					pendingCupHolderLightDeathKeys.Add(MakeCupHolderLightSpineKey(request.ownerId, request.position.x, request.position.y));
				}
			}
		}

		public void PlayAnimationRequest(MechanicAnimationRequest request, Action onComplete = null, Action<string> onEvent = null, string timedEventName = null, float timedEventTime = -1f)
		{
			if (clearedForWin)
			{
				onComplete?.Invoke();
				return;
			}
			if (ShouldBypassAnimationQueue(request))
			{
				PlayAnimationRequestNow(request, onComplete, onEvent, timedEventName, timedEventTime);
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
			return request.type == 3 && request.action == MechanicAnimationAction.StateChanged && !request.removeAfterAnimation;
		}

		private void TryPlayNextQueuedAnimation(string queueKey)
		{
			QueuedMechanicAnimation item;
			bool completed;
			if (!string.IsNullOrEmpty(queueKey) && !activeAnimationQueues.Contains(queueKey))
			{
				if (!animationQueues.TryGetValue(queueKey, out var queue) || queue.Count == 0)
				{
					animationQueues.Remove(queueKey);
					return;
				}
				item = queue.Dequeue();
				activeAnimationQueues.Add(queueKey);
				completed = false;
				PlayAnimationRequestNow(item.request, CompleteQueuedAnimation, item.onEvent, item.timedEventName, item.timedEventTime);
			}
			void CompleteQueuedAnimation()
			{
				if (!completed)
				{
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
			}
		}

		private void PlayAnimationRequestNow(MechanicAnimationRequest request, Action onComplete = null, Action<string> onEvent = null, string timedEventName = null, float timedEventTime = -1f)
		{
			if (runtime != null && runtime.IsInside(request.x, request.y) && runtime.IsBaseInteractionBlocked(request.x, request.y) && runtime.cells[request.x, request.y]?.baseBlock?.type == request.type)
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
			if (gridView == null || visualRegistry == null)
			{
				CompleteWithVisualOverrideRelease();
				return;
			}
			if (IsCupHolderLightDeathRequest(request))
			{
				PlayCupHolderLightDeathRequest(request, CompleteWithVisualOverrideRelease);
				return;
			}
			int fromVariant = ((request.fromVariant > 0) ? request.fromVariant : request.variant);
			int toVariant = ((request.toVariant > 0) ? request.toVariant : request.variant);
			MechanicBlock fromBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, fromVariant);
			fromBlock.hp = request.hp;
			fromBlock.state = request.state;
			fromBlock.visualVariant = fromVariant;
			fromBlock.color = request.color;
			ResolveRenderLayer(fromBlock, out var sortingOrder, out var zOffset, out var objectPrefix);
			MechanicResolvedVisual fromVisual = MechanicVisualResolver.Resolve(visualRegistry, fromBlock, MechanicVisualPurpose.Board);
			ApplyDefaultParticleBinding(request.type, ref fromVisual);
			if (fromVisual.spinePrefab == null)
			{
				CompleteWithVisualOverrideRelease();
				return;
			}
			int width = Mathf.Max(1, request.width);
			int height = Mathf.Max(1, request.height);
			Vector3 localPos = ((request.type == 20) ? ResolveCurtainLocalPosition(request.x, request.y, width, height) : ResolveMechanicLocalPosition(request.x, request.y, width, height));
			string key = MakeSpineKey(request.x, request.y, request.type);
			PlayConfiguredUiParticle(request, fromVisual, localPos);
			if (request.type == 5 && (request.action == MechanicAnimationAction.StateChanged || request.action == MechanicAnimationAction.Die) && request.hp > request.toHp)
			{
				PlayGiftBoxHpChangeAnimationRequest(request, key, localPos, width, height, toVariant, CompleteWithVisualOverrideRelease, onEvent);
				return;
			}
			string animationName = MechanicVisualResolver.GetAnimationName(fromVisual, request);
			if (string.IsNullOrEmpty(animationName) && request.action == MechanicAnimationAction.Click && request.type == 8)
			{
				animationName = "light_click";
			}
			if (string.IsNullOrEmpty(animationName))
			{
				CompleteWithVisualOverrideRelease();
				return;
			}
			if (request.type == 13 && request.action == MechanicAnimationAction.Hit)
			{
				PlayPipeTapHitAnimationRequest(request, fromBlock, fromVisual, animationName, localPos, width, height, CompleteWithVisualOverrideRelease);
				return;
			}
			if (request.action == MechanicAnimationAction.Click && request.type == 8)
			{
				if (TryPlayCupHolderLightClick(request, CompleteWithVisualOverrideRelease))
				{
					PlayMechanicAudio(request, animationName, localPos, MechanicAudioTrigger.AnimationStart);
				}
				else
				{
					CompleteWithVisualOverrideRelease();
				}
				return;
			}
			if (request.action == MechanicAnimationAction.Click && TryGetIdleLayerAnimations(fromVisual, out var _))
			{
				PlayMechanicAudio(request, animationName, localPos, MechanicAudioTrigger.AnimationStart);
				PlayLayeredClickAnimationRequest(request, fromVisual, animationName, key, localPos, width, height, CompleteWithVisualOverrideRelease);
				return;
			}
			if (request.action == MechanicAnimationAction.StateChanged && (fromVisual.stateChangeAsOverlayEffect || request.type == 6) && !request.removeAfterAnimation)
			{
				PlayMechanicAudio(request, animationName, localPos, MechanicAudioTrigger.AnimationStart);
				PlayStateChangeOverlayEffect(request, fromVisual, animationName, key, localPos, width, height, toVariant, CompleteWithVisualOverrideRelease);
				return;
			}
			DestroyIdleLayerSpineVisuals(key);
			if (request.action == MechanicAnimationAction.Relocate)
			{
				PlayMechanicAudio(request, animationName, localPos, MechanicAudioTrigger.AnimationStart);
				PlayRelocateAnimationRequest(request, fromBlock, fromVisual, animationName, key, localPos, width, height, CompleteWithVisualOverrideRelease);
				return;
			}
			MechanicSpineVisualInstance instance = GetOrCreateSpineVisual(key, request.x, request.y, fromBlock, fromVisual, $"{objectPrefix}_{request.x}_{request.y}_{request.type}", sortingOrder, zOffset, localPos, width, height);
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
			if (TryGetActionRenderPurpose(request.action, out var actionPurpose))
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
			PlayMechanicAudio(request, animationName, localPos, MechanicAudioTrigger.AnimationStart);
			GameObject mailBoxBreadOverlayObject = null;
			MechanicSpinePlayer mailBoxBreadOverlayPlayer = null;
			Tween mailBoxBreadPromotionTween = null;
			bool useMailBoxBreadOverlay = request.type == 4 && (request.action == MechanicAnimationAction.Hit || request.action == MechanicAnimationAction.DieNoDestroy);
			if (useMailBoxBreadOverlay)
			{
				if (mailBoxBreadOverlayPlayers.TryGetValue(key, out var oldOverlayPlayer) && oldOverlayPlayer != null)
				{
					UnityEngine.Object.Destroy(oldOverlayPlayer.gameObject);
				}
				mailBoxBreadOverlayObject = UnityEngine.Object.Instantiate(fromVisual.spinePrefab, gridView.transform, false);
				mailBoxBreadOverlayObject.name = $"MechanicMailBoxBreadOverlay_{request.x}_{request.y}";
				mailBoxBreadOverlayObject.transform.localPosition = instance.gameObject.transform.localPosition;
				mailBoxBreadOverlayObject.transform.localRotation = instance.gameObject.transform.localRotation;
				mailBoxBreadOverlayObject.transform.localScale = instance.gameObject.transform.localScale;
				mailBoxBreadOverlayPlayer = mailBoxBreadOverlayObject.GetComponent<MechanicSpinePlayer>();
				if (mailBoxBreadOverlayPlayer == null)
				{
					mailBoxBreadOverlayPlayer = mailBoxBreadOverlayObject.AddComponent<MechanicSpinePlayer>();
				}
				mailBoxBreadOverlayPlayer.SetSortingOrder(800);
				mailBoxBreadOverlayPlayer.SetVisibleSlotsOnly("mianbao_tanchu");
				Renderer[] breadRenderers = mailBoxBreadOverlayObject.GetComponentsInChildren<Renderer>(true);
				for (int i = 0; i < breadRenderers.Length; i++)
				{
					breadRenderers[i].enabled = false;
				}
				mailBoxBreadOverlayPlayers[key] = mailBoxBreadOverlayPlayer;
				mailBoxBreadOverlayPlayer.PlayOnce(animationName);
				mailBoxBreadPromotionTween = DOVirtual.DelayedCall(0.2f, delegate
				{
					if (!(mailBoxBreadOverlayObject == null) && !(instance.gameObject == null) && instance.actionToken == actionToken)
					{
						instance.player.SetHiddenSlots("mianbao_tanchu");
						for (int k = 0; k < breadRenderers.Length; k++)
						{
							if (breadRenderers[k] != null)
							{
								breadRenderers[k].enabled = true;
							}
						}
					}
				}).SetTarget(mailBoxBreadOverlayObject);
			}
			bool deathEventParticlePlayed = false;
			GameObject deathEventParticleInstance = null;
			Action<string> animationEventHandler = CreateMechanicAudioEventHandler(request, animationName, localPos, onEvent);
			if (useMailBoxBreadOverlay)
			{
				Action<string> previousEventHandler2 = animationEventHandler;
				animationEventHandler = delegate(string eventName)
				{
					previousEventHandler2?.Invoke(eventName);
					if (string.Equals(eventName, "bread_fly", StringComparison.Ordinal))
					{
						StopMailBoxBreadOverlay();
					}
				};
			}
			if (request.action == MechanicAnimationAction.Die && request.removeAfterAnimation && fromVisual.deathEventParticlePrefab != null && !string.IsNullOrEmpty(fromVisual.deathParticleEventName))
			{
				Action<string> previousEventHandler = animationEventHandler;
				animationEventHandler = delegate(string eventName)
				{
					previousEventHandler?.Invoke(eventName);
					if (!deathEventParticlePlayed && string.Equals(eventName, fromVisual.deathParticleEventName, StringComparison.Ordinal))
					{
						deathEventParticlePlayed = true;
						Vector3 localPosition = localPos;
						if (!string.IsNullOrEmpty(fromVisual.particleAnchorBoneName) && instance.player.TryGetFirstExistingBoneWorldPosition(new string[1] { fromVisual.particleAnchorBoneName }, out var worldPosition))
						{
							localPosition = gridView.transform.InverseTransformPoint(worldPosition);
						}
						deathEventParticleInstance = SpawnConfiguredUiParticle(fromVisual.deathEventParticlePrefab, fromVisual, localPosition, $"MechanicDeathEventParticle_{request.type}_{request.x}_{request.y}", request.type);
						if (deathEventParticleInstance != null && !string.IsNullOrEmpty(fromVisual.particleAnchorBoneName))
						{
							uiParticleBoneFollows.Add(new UiParticleBoneFollow
							{
								particle = deathEventParticleInstance,
								player = instance.player,
								boneName = fromVisual.particleAnchorBoneName,
								offset = fromVisual.particleOffset
							});
						}
					}
				};
			}
			bool targetBoxFinalStagePlayed = false;
			Action finishAction = null;
			finishAction = delegate
			{
				StopMailBoxBreadOverlay();
				instance.player.ClearSlotVisibilityFilter();
				StopDeathEventParticle();
				if (instance.gameObject == null || instance.actionToken != actionToken)
				{
					CompleteWithVisualOverrideRelease();
				}
				else if (request.type == 6 && request.action == MechanicAnimationAction.Die && request.removeAfterAnimation && !targetBoxFinalStagePlayed)
				{
					targetBoxFinalStagePlayed = true;
					instance.player.PlayOnce("dead1", finishAction);
				}
				else
				{
					instance.isPlayingAction = false;
					if (request.removeAfterAnimation)
					{
						DestroySpineVisual(key);
						CompleteWithVisualOverrideRelease();
					}
					else
					{
						int num = ((request.toHp > 0) ? request.toHp : request.hp);
						int num2 = ((request.toState > 0) ? request.toState : request.state);
						if (!RestoreLayeredIdleIfNeeded(request, key, localPos, width, height, toVariant, num, num2))
						{
							MechanicBlock mechanicBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, toVariant);
							mechanicBlock.hp = num;
							mechanicBlock.state = num2;
							mechanicBlock.visualVariant = toVariant;
							mechanicBlock.color = request.color;
							RestoreBoardRenderLayer(instance, mechanicBlock);
							PlayIdle(instance, toVariant, num, num2);
						}
						CompleteWithVisualOverrideRelease();
					}
				}
			};
			PlayOnceWithMechanicAudioTimeline(instance.player, request, animationName, localPos, animationEventHandler, finishAction, timedEventName, timedEventTime, (request.type == 22 && request.action == MechanicAnimationAction.Click) ? 0f : (-1f));
			void CompleteWithVisualOverrideRelease()
			{
				EndVisualStateOverride(request, visualOverrideToken);
				if (visualOverrideToken != 0)
				{
					Refresh();
				}
				onComplete?.Invoke();
			}
			void StopDeathEventParticle()
			{
				if (!(deathEventParticleInstance == null))
				{
					RemoveUiParticleBoneFollow(deathEventParticleInstance);
					ParticleSystem[] particleSystems = deathEventParticleInstance.GetComponentsInChildren<ParticleSystem>(true);
					for (int j = 0; j < particleSystems.Length; j++)
					{
						if (particleSystems[j] != null)
						{
							particleSystems[j].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
						}
					}
					UnityEngine.Object.Destroy(deathEventParticleInstance);
					deathEventParticleInstance = null;
				}
			}
			void StopMailBoxBreadOverlay()
			{
				mailBoxBreadPromotionTween?.Kill();
				mailBoxBreadPromotionTween = null;
				if (mailBoxBreadOverlayPlayers.TryGetValue(key, out var registeredPlayer) && registeredPlayer == mailBoxBreadOverlayPlayer)
				{
					mailBoxBreadOverlayPlayers.Remove(key);
				}
				if (mailBoxBreadOverlayObject != null)
				{
					UnityEngine.Object.Destroy(mailBoxBreadOverlayObject);
					mailBoxBreadOverlayObject = null;
				}
				mailBoxBreadOverlayPlayer = null;
			}
		}

		private void PlayGiftBoxHpChangeAnimationRequest(MechanicAnimationRequest request, string key, Vector3 localPos, int width, int height, int toVariant, Action onComplete, Action<string> onEvent)
		{
			int targetHp = Mathf.Max(0, request.toHp);
			int currentHp = Mathf.Max(1, request.hp);
			PlayStep();
			void Finish(MechanicSpineVisualInstance finalInstance)
			{
				if (request.removeAfterAnimation)
				{
					onEvent?.Invoke("giftbox_bear_fly");
					finalInstance?.player?.ClearSlotAttachment("bear_free");
					DestroySpineVisual(key);
					onComplete?.Invoke();
				}
				else
				{
					int idleHp = ((targetHp <= 0) ? 1 : targetHp);
					if (finalInstance != null && finalInstance.gameObject != null)
					{
						finalInstance.isPlayingAction = false;
						PlayIdle(finalInstance, toVariant, idleHp, idleHp);
					}
					onComplete?.Invoke();
				}
			}
			void PlayStep()
			{
				if (currentHp <= targetHp)
				{
					Finish(spineVisuals.TryGetValue(key, out var existing) ? existing : null);
				}
				else
				{
					MechanicBlock stepBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, currentHp);
					stepBlock.hp = currentHp;
					stepBlock.state = currentHp;
					stepBlock.visualVariant = currentHp;
					MechanicResolvedVisual stepVisual = MechanicVisualResolver.Resolve(visualRegistry, stepBlock, MechanicVisualPurpose.Board);
					string animationName = ResolveGiftBoxStepAnimation(stepVisual.stateChangeAnimation, currentHp);
					if (stepVisual.spinePrefab == null || string.IsNullOrEmpty(animationName))
					{
						Finish(spineVisuals.TryGetValue(key, out var fallback) ? fallback : null);
					}
					else
					{
						MechanicSpineVisualInstance instance = GetOrCreateSpineVisual(key, request.x, request.y, stepBlock, stepVisual, $"MechanicBaseSpine_{request.x}_{request.y}_{request.type}", 8, -0.2f, localPos, width, height);
						if (instance == null)
						{
							Finish(null);
						}
						else
						{
							string effectAnimation = ResolveGiftBoxStepEffect(stepVisual.stateChangeAnimation, currentHp);
							if (!string.IsNullOrEmpty(effectAnimation))
							{
								ResolveRenderLayer(stepBlock, MechanicRenderPurpose.StateEffect, out var effectSortingOrder, out var effectZOffset, out var _);
								PlayTemporarySpineEffect(stepVisual, effectAnimation, $"MechanicGiftBoxEffect_{request.x}_{request.y}_{currentHp}", localPos, width, height, effectSortingOrder, effectZOffset, null);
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
							PlayMechanicAudio(stepRequest, animationName, localPos, MechanicAudioTrigger.AnimationStart);
							PlayOnceWithMechanicAudioTimeline(instance.player, stepRequest, animationName, localPos, CreateMechanicAudioEventHandler(stepRequest, animationName, localPos, onEvent), delegate
							{
								if (!(instance.gameObject == null) && instance.actionToken == actionToken)
								{
									instance.isPlayingAction = false;
									int num = currentHp;
									currentHp = num - 1;
									PlayStep();
								}
							});
						}
					}
				}
			}
		}

		private void PlayPipeTapHitAnimationRequest(MechanicAnimationRequest request, MechanicBlock fromBlock, MechanicResolvedVisual fromVisual, string animationName, Vector3 localPos, int width, int height, Action onComplete)
		{
			string key = MakeSpineKey(request.x, request.y, request.type);
			ResolveRenderLayer(fromBlock, MechanicRenderPurpose.InteractionEffect, out var sortingOrder, out var zOffset, out var objectPrefix);
			MechanicSpineVisualInstance instance = GetOrCreateSpineVisual(key, request.x, request.y, fromBlock, fromVisual, $"{objectPrefix}_{request.x}_{request.y}_{request.type}", sortingOrder, zOffset, localPos, width, height);
			if (instance == null)
			{
				onComplete?.Invoke();
				return;
			}
			PlayMechanicAudio(request, animationName, localPos, MechanicAudioTrigger.AnimationStart);
			GameObject steamObj = CreateTemporarySpineObject(fromVisual, $"MechanicPipeTapSteam_{request.x}_{request.y}", localPos, 400, -0.25f, "Tap_show2", false, width, height);
			if (steamObj != null)
			{
				steamObj.transform.localScale *= 1.2f;
				ApplyPipeRotation(steamObj.transform, fromBlock);
				MechanicSpinePlayer steamPlayer = steamObj.GetComponent<MechanicSpinePlayer>();
				if (steamPlayer != null)
				{
					steamPlayer.PlayOnce("Tap_show2", delegate
					{
						if (steamObj != null)
						{
							UnityEngine.Object.Destroy(steamObj);
						}
					});
				}
			}
			instance.isPlayingAction = true;
			instance.isPlayingPreviewTip = false;
			int actionToken = ++instance.actionToken;
			PlayOnceWithMechanicAudioTimeline(instance.player, request, animationName, localPos, CreateMechanicAudioEventHandler(request, animationName, localPos), delegate
			{
				if (!(instance.gameObject == null) && instance.actionToken == actionToken)
				{
					instance.isPlayingAction = false;
					RestoreBoardRenderLayer(instance, fromBlock);
					PlayIdle(instance, instance.variant, instance.hp, instance.state);
					onComplete?.Invoke();
				}
			});
		}

		private void PlayMechanicAudio(MechanicAnimationRequest request, string animationName, Vector3 localPosition, MechanicAudioTrigger trigger, string eventName = null, float triggerTime = -1f)
		{
			if (!(MechanicAudioPlayer.Instance == null))
			{
				Vector3 worldPosition = ((gridView != null) ? gridView.transform.TransformPoint(localPosition) : base.transform.TransformPoint(localPosition));
				MechanicAudioPlayer.Instance.Play(request, animationName, trigger, worldPosition, eventName, triggerTime);
			}
		}

		private Action<string> CreateMechanicAudioEventHandler(MechanicAnimationRequest request, string animationName, Vector3 localPosition, Action<string> next = null)
		{
			return delegate(string eventName)
			{
				PlayMechanicAudio(request, animationName, localPosition, MechanicAudioTrigger.SpineEvent, eventName);
				next?.Invoke(eventName);
			};
		}

		private void StartPreviewTipAudio(MechanicSpineVisualInstance instance, string animationName)
		{
			if (instance != null && !(instance.gameObject == null) && instance.type == 10 && !string.IsNullOrEmpty(animationName) && !(MechanicAudioPlayer.Instance == null))
			{
				MechanicAnimationRequest mechanicAnimationRequest = default(MechanicAnimationRequest);
				mechanicAnimationRequest.type = instance.type;
				mechanicAnimationRequest.variant = instance.variant;
				mechanicAnimationRequest.fromVariant = instance.variant;
				mechanicAnimationRequest.toVariant = instance.variant;
				mechanicAnimationRequest.hp = instance.hp;
				mechanicAnimationRequest.toHp = instance.hp;
				mechanicAnimationRequest.state = instance.state;
				mechanicAnimationRequest.toState = instance.state;
				mechanicAnimationRequest.x = instance.x;
				mechanicAnimationRequest.y = instance.y;
				mechanicAnimationRequest.position = new Vector2Int(instance.x, instance.y);
				mechanicAnimationRequest.width = 1;
				mechanicAnimationRequest.height = 1;
				mechanicAnimationRequest.action = MechanicAnimationAction.PreviewTip;
				MechanicAnimationRequest request = mechanicAnimationRequest;
				MechanicAudioPlayer.Instance.SetLoopActive(MakePreviewTipAudioOwnerKey(instance), request, animationName, instance.gameObject.transform.position, true);
			}
		}

		private void StopPreviewTipAudio(MechanicSpineVisualInstance instance)
		{
			if (instance != null && instance.type == 10)
			{
				MechanicAudioPlayer.Instance?.SetLoopActive(MakePreviewTipAudioOwnerKey(instance), default(MechanicAnimationRequest), null, Vector3.zero, false);
			}
		}

		private static string MakePreviewTipAudioOwnerKey(MechanicSpineVisualInstance instance)
		{
			return (instance != null) ? $"PointerPreviewTip:{instance.x}:{instance.y}" : null;
		}

		private void PlayOnceWithMechanicAudioTimeline(MechanicSpinePlayer player, MechanicAnimationRequest request, string animationName, Vector3 localPosition, Action<string> onEvent, Action onComplete, string timedEventName = null, float timedEventTime = -1f, float mixDurationOverride = -1f)
		{
			if (player == null)
			{
				onComplete?.Invoke();
				return;
			}
			IReadOnlyList<float> timedCueTimes = MechanicAudioPlayer.Instance?.GetTimedCueTimes(request, animationName);
			player.PlayOnceWithEvents(animationName, onEvent, onComplete, timedEventName, timedEventTime, timedCueTimes, delegate(float triggerTime)
			{
				PlayMechanicAudio(request, animationName, localPosition, MechanicAudioTrigger.AnimationTime, null, triggerTime);
			}, delegate(bool completedNaturally)
			{
				if (completedNaturally)
				{
					PlayMechanicAudio(request, animationName, localPosition, MechanicAudioTrigger.AnimationComplete);
				}
			}, mixDurationOverride);
		}

		private void PlayConfiguredUiParticle(MechanicAnimationRequest request, MechanicResolvedVisual visual, Vector3 localPosition)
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
			if (request.type == 8 && request.action == MechanicAnimationAction.Die && request.removeAfterAnimation)
			{
				int width = Mathf.Max(1, request.width);
				int height = Mathf.Max(1, request.height);
				for (int y = 0; y < height; y++)
				{
					for (int x = 0; x < width; x++)
					{
						Vector3 cellPosition = ResolveMechanicLocalPosition(request.x + x, request.y + y, 1, 1);
						SpawnConfiguredUiParticle(prefab, visual, cellPosition, $"MechanicUiParticle_{request.type}_{request.x + x}_{request.y + y}_{request.action}", request.type);
					}
				}
			}
			else
			{
				SpawnConfiguredUiParticle(prefab, visual, localPosition, $"MechanicUiParticle_{request.type}_{request.x}_{request.y}_{request.action}", request.type);
			}
		}

		private GameObject SpawnConfiguredUiParticle(GameObject prefab, MechanicResolvedVisual visual, Vector3 localPosition, string objectName, int mechanicType, bool primeInitialBurst = false)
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
			GameObject instance = UnityEngine.Object.Instantiate(prefab, uiParticleRoot, false);
			instance.name = objectName;
			SetUiParticlePosition(instance, localPosition, visual.particleOffset);
			float particleScale = visual.particleScale;
			MonoBehaviour[] particleAdapters = instance.GetComponentsInChildren<MonoBehaviour>(true);
			bool usesCoffeeUiParticle = false;
			foreach (MonoBehaviour adapter2 in particleAdapters)
			{
				if (IsCoffeeUiParticleAdapter(adapter2))
				{
					usesCoffeeUiParticle = true;
					break;
				}
			}
			if (!usesCoffeeUiParticle && instance.GetComponent<RectTransform>() != null && instance.GetComponentsInChildren<ParticleSystem>(true).Length != 0)
			{
				usesCoffeeUiParticle = true;
			}
			bool restoreImportedCoffeeScale = usesCoffeeUiParticle && (mechanicType == 12 || mechanicType == 8);
			if (instance.transform is RectTransform rectTransform)
			{
				rectTransform.localScale = Vector3.one * particleScale;
			}
			else
			{
				instance.transform.localScale = Vector3.one * particleScale;
			}
			instance.SetActive(true);
			foreach (MonoBehaviour adapter in particleAdapters)
			{
				if (IsCoffeeUiParticleAdapter(adapter))
				{
					adapter.enabled = false;
				}
			}
			if (usesCoffeeUiParticle)
			{
				CanvasRenderer[] staleCanvasRenderers = instance.GetComponentsInChildren<CanvasRenderer>(true);
				for (int k = 0; k < staleCanvasRenderers.Length; k++)
				{
					if (staleCanvasRenderers[k] != null)
					{
						staleCanvasRenderers[k].Clear();
					}
				}
			}
			ParticleSystem[] particleSystems = instance.GetComponentsInChildren<ParticleSystem>(true);
			foreach (ParticleSystem particleSystem in particleSystems)
			{
				if (particleSystem == null)
				{
					continue;
				}
				if (usesCoffeeUiParticle)
				{
					ParticleSystem.MainModule main = particleSystem.main;
					main.scalingMode = ParticleSystemScalingMode.Hierarchy;
				}
				if (restoreImportedCoffeeScale && particleSystem.transform != instance.transform)
				{
					particleSystem.transform.localScale *= 20f;
				}
				ParticleSystemRenderer particleRenderer = particleSystem.GetComponent<ParticleSystemRenderer>();
				if (particleRenderer != null)
				{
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
					particleRenderer.sortingOrder = 500 + particleRenderer.sortingOrder;
				}
				particleSystem.Clear();
				particleSystem.Play(false);
				if (primeInitialBurst)
				{
					particleSystem.Simulate(0.001f, false, false, true);
					particleSystem.Play(false);
				}
			}
			UnityEngine.Object.Destroy(instance, Mathf.Max(0.1f, visual.particleDuration));
			return instance;
		}

		private void HandleCupHolderLightRemoved(Vector2Int position, int variant)
		{
			if (!clearedForWin && !(gridView == null) && !(visualRegistry == null))
			{
				MechanicBlock lightBlock = MechanicBlockDefs.CreateRuntimeBlock(8, Mathf.Max(1, variant));
				lightBlock.visualVariant = Mathf.Max(1, variant);
				MechanicResolvedVisual particleVisual = MechanicVisualResolver.Resolve(visualRegistry, lightBlock, MechanicVisualPurpose.Board);
				ApplyDefaultParticleBinding(8, ref particleVisual);
				if (!(particleVisual.itemDieParticlePrefab == null))
				{
					SpawnConfiguredUiParticle(particleVisual.itemDieParticlePrefab, particleVisual, ResolveMechanicLocalPosition(position.x, position.y, 1, 1), $"MechanicCupHolderLightParticle_{position.x}_{position.y}", 8, true);
				}
			}
		}

		private void SetUiParticlePosition(GameObject instance, Vector3 localPosition, Vector2 particleOffset)
		{
			if (!(instance == null) && !(gridView == null))
			{
				float canvasScale = Mathf.Max(0.0001f, gridView.CellSize / 100f);
				Vector3 offset = new Vector3(particleOffset.x * gridView.CellSize, particleOffset.y * gridView.CellSize, 0f);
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
			if (!(visualRegistry == null) && visualRegistry.TryGetBinding(type, 1, out var defaultBinding) && defaultBinding != null)
			{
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
					visual.particleDuration = ((defaultBinding.particleDuration > 0f) ? defaultBinding.particleDuration : 2f);
				}
				if (visual.particleScale <= 0f)
				{
					visual.particleScale = ((defaultBinding.particleScale > 0f) ? defaultBinding.particleScale : 1f);
				}
			}
		}

		private void EnsureUiParticleCanvas()
		{
			if (!(uiParticleRoot != null) && !(gridView == null))
			{
				GameObject canvasObject = new GameObject("MechanicLunaParticleRoot", typeof(RectTransform));
				uiParticleRoot = canvasObject.GetComponent<RectTransform>();
				uiParticleRoot.SetParent(base.transform, false);
				uiParticleRoot.anchorMin = new Vector2(0.5f, 0.5f);
				uiParticleRoot.anchorMax = new Vector2(0.5f, 0.5f);
				uiParticleRoot.pivot = new Vector2(0.5f, 0.5f);
				uiParticleRoot.sizeDelta = new Vector2((float)Mathf.Max(1, gridView.Chessboard?.Config?.Width ?? 1) * 100f, (float)Mathf.Max(1, gridView.Chessboard?.Config?.Height ?? 1) * 100f);
				uiParticleRoot.localPosition = new Vector3(0f, 0f, -0.26f);
				uiParticleRoot.localRotation = Quaternion.identity;
				uiParticleRoot.localScale = Vector3.one * Mathf.Max(0.0001f, gridView.CellSize / 100f);
				uiParticleCanvas = canvasObject.GetComponent<Canvas>();
			}
		}

		private static string ResolveGiftBoxStepAnimation(string config, int hp)
		{
			string entry = FindGiftBoxHpEntry(config, hp);
			if (string.IsNullOrEmpty(entry))
			{
				return $"dead{hp}";
			}
			int separator = entry.IndexOf('|');
			string animationName = ((separator >= 0) ? entry.Substring(0, separator) : entry);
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
				if (!string.IsNullOrWhiteSpace(part))
				{
					string trimmed = part.Trim();
					if (trimmed.StartsWith("effect=", StringComparison.OrdinalIgnoreCase))
					{
						return ChooseSlashSeparatedCandidate(trimmed.Substring("effect=".Length));
					}
				}
			}
			return null;
		}

		private static string FindGiftBoxHpEntry(string config, int hp)
		{
			if (string.IsNullOrWhiteSpace(config))
			{
				return null;
			}
			string prefix = hp + ":";
			for (int start = config.IndexOf(prefix, StringComparison.Ordinal); start >= 0; start = config.IndexOf(prefix, start + prefix.Length, StringComparison.Ordinal))
			{
				if (start == 0 || config[start - 1] == ';')
				{
					start += prefix.Length;
					int end = config.IndexOf(';', start);
					string entry = ((end >= 0) ? config.Substring(start, end - start) : config.Substring(start));
					return string.IsNullOrWhiteSpace(entry) ? null : entry.Trim();
				}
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
			for (int j = 0; j < parts.Length; j++)
			{
				if (string.IsNullOrWhiteSpace(parts[j]))
				{
					continue;
				}
				if (selected == 0)
				{
					string candidate = parts[j].Trim();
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

		private void PlayLayeredClickAnimationRequest(MechanicAnimationRequest request, MechanicResolvedVisual fromVisual, string animationName, string key, Vector3 localPos, int width, int height, Action onComplete)
		{
			if (IsSpineActionPlaying(key))
			{
				onComplete?.Invoke();
				return;
			}
			int pending = 0;
			bool completed = false;
			string overlayEffectAnimation = fromVisual.clickOverlayEffectAnimation;
			bool playClickOnTargetBoxItem = request.type == 6 && request.hp == 1;
			string clickEffectAnimation = (playClickOnTargetBoxItem ? null : animationName);
			MechanicBlock requestBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, request.variant);
			ResolveRenderLayer(requestBlock, MechanicRenderPurpose.StateEffect, out var effectSortingOrder, out var effectZOffset, out var _);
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
			AddTemporaryEffect(overlayEffectAnimation, $"MechanicClickOverlayEffect_{request.x}_{request.y}_{request.type}", localPos, width, height, effectSortingOrder, effectZOffset);
			AddTemporaryEffect(clickEffectAnimation, $"MechanicClickEffect_{request.position.x}_{request.position.y}_{request.type}", localPos, width, height, effectSortingOrder + 1, effectZOffset - 0.01f);
			void AddTemporaryEffect(string effectAnimation, string objectName, Vector3 effectLocalPos, int effectWidth, int effectHeight, int sortingOrder, float zOffset)
			{
				if (!string.IsNullOrEmpty(effectAnimation))
				{
					PlayTemporarySpineEffect(fromVisual, effectAnimation, objectName, effectLocalPos, effectWidth, effectHeight, sortingOrder, zOffset, CompleteOne, CreateMechanicAudioEventHandler(request, effectAnimation, effectLocalPos), request);
				}
			}
			void CompleteOne()
			{
				pending--;
				if (pending <= 0 && !completed)
				{
					completed = true;
					onComplete?.Invoke();
				}
			}
		}

		private bool TryPlayTargetBoxItemClick(MechanicAnimationRequest request, string animationName, Action onComplete)
		{
			if (request.ownerId <= 0 || request.position.x < 0 || request.position.y < 0 || string.IsNullOrEmpty(animationName))
			{
				return false;
			}
			string itemKey = MakeTargetBoxItemSpineKey(request.ownerId, request.position.x, request.position.y);
			if (!spineVisuals.TryGetValue(itemKey, out var instance) || instance == null || instance.gameObject == null || instance.isPlayingAction)
			{
				return false;
			}
			instance.sortingOrder = 520;
			instance.zOffset = -0.265f;
			instance.player.SetSortingOrder(instance.sortingOrder);
			Vector3 actionPosition = instance.gameObject.transform.localPosition;
			actionPosition.z = instance.zOffset;
			instance.gameObject.transform.localPosition = actionPosition;
			instance.isPlayingAction = true;
			instance.isPlayingPreviewTip = false;
			int actionToken = ++instance.actionToken;
			Vector3 itemLocalPosition = ResolveMechanicLocalPosition(request.position.x, request.position.y, 1, 1);
			PlayOnceWithMechanicAudioTimeline(instance.player, request, animationName, itemLocalPosition, CreateMechanicAudioEventHandler(request, animationName, itemLocalPosition), delegate
			{
				if (!(instance.gameObject == null) && instance.actionToken == actionToken)
				{
					instance.isPlayingAction = false;
					if (!IsTargetBoxItemStillPresent(request.ownerId, request.position.x, request.position.y))
					{
						DestroySpineVisual(itemKey);
						onComplete?.Invoke();
					}
					else
					{
						instance.sortingOrder = 200;
						instance.zOffset = -0.24f;
						instance.player.SetSortingOrder(instance.sortingOrder);
						Vector3 localPosition = instance.gameObject.transform.localPosition;
						localPosition.z = instance.zOffset;
						instance.gameObject.transform.localPosition = localPosition;
						instance.player.Play("stand2", true);
						onComplete?.Invoke();
					}
				}
			});
			return true;
		}

		private bool TryPlayCupHolderLightClick(MechanicAnimationRequest request, Action onComplete)
		{
			if (request.ownerId <= 0 || request.position.x < 0 || request.position.y < 0)
			{
				return false;
			}
			string itemKey = MakeCupHolderLightSpineKey(request.ownerId, request.position.x, request.position.y);
			if (!spineVisuals.TryGetValue(itemKey, out var instance) || instance == null || instance.gameObject == null || instance.isPlayingAction)
			{
				return false;
			}
			instance.isPlayingAction = true;
			instance.isPlayingPreviewTip = false;
			int actionToken = ++instance.actionToken;
			Vector3 lightLocalPosition = ResolveMechanicLocalPosition(request.position.x, request.position.y, 1, 1);
			PlayOnceWithMechanicAudioTimeline(instance.player, request, "light_click", lightLocalPosition, CreateMechanicAudioEventHandler(request, "light_click", lightLocalPosition), delegate
			{
				if (!(instance.gameObject == null) && instance.actionToken == actionToken)
				{
					instance.isPlayingAction = false;
					if (!IsCupHolderLightStillPresent(request.ownerId, request.position.x, request.position.y))
					{
						DestroySpineVisual(itemKey);
						onComplete?.Invoke();
					}
					else
					{
						instance.player.Play("light_stand", true);
						onComplete?.Invoke();
					}
				}
			});
			return true;
		}

		private bool IsTargetBoxItemStillPresent(int ownerId, int cellX, int cellY)
		{
			if (runtime == null || ownerId <= 0)
			{
				return false;
			}
			foreach (MechanicMultiCellEntity entity in runtime.MultiCellEntities)
			{
				if (entity == null || entity.id != ownerId || entity.targetBoxItems == null)
				{
					continue;
				}
				int localX = cellX - entity.anchorX;
				int localY = cellY - entity.anchorY;
				return localX >= 0 && localX < entity.width && localY >= 0 && localY < entity.height && entity.targetBoxItems[localX, localY];
			}
			return false;
		}

		private bool IsCupHolderLightStillPresent(int ownerId, int cellX, int cellY)
		{
			if (runtime == null || ownerId <= 0)
			{
				return false;
			}
			foreach (MechanicMultiCellEntity entity in runtime.MultiCellEntities)
			{
				if (entity == null || entity.id != ownerId || entity.cupHolderCups == null)
				{
					continue;
				}
				int localX = cellX - entity.anchorX;
				int localY = cellY - entity.anchorY;
				return localX >= 0 && localX < entity.width && localY >= 0 && localY < entity.height && entity.cupHolderCups[localX, localY];
			}
			return false;
		}

		private void PlayRelocateAnimationRequest(MechanicAnimationRequest request, MechanicBlock fromBlock, MechanicResolvedVisual fromVisual, string animationName, string fromKey, Vector3 fromLocalPos, int width, int height, Action onComplete)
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
			ResolveRenderLayer(fromBlock, MechanicRenderPurpose.Movement, out var sortingOrder, out var zOffset, out var objectPrefix);
			MechanicSpineVisualInstance instance = GetOrCreateSpineVisual(fromKey, request.x, request.y, fromBlock, fromVisual, $"{objectPrefix}_{request.x}_{request.y}_{request.type}", sortingOrder, zOffset, fromLocalPos, width, height);
			if (instance == null)
			{
				if (request.type == 21 && request.ownerId > 0)
				{
					runtime?.CommitGopherRelocation(request.ownerId, new Vector2Int(resolvedTargetX, resolvedTargetY), out var _);
				}
				onComplete?.Invoke();
				return;
			}
			bool switched = false;
			instance.isPlayingAction = true;
			instance.isPlayingPreviewTip = false;
			int actionToken = ++instance.actionToken;
			instance.variant = request.variant;
			instance.hp = request.hp;
			instance.state = request.state;
			string switchEvent = (string.IsNullOrEmpty(fromVisual.relocateSwitchEvent) ? "fly" : fromVisual.relocateSwitchEvent);
			PlayOnceWithMechanicAudioTimeline(instance.player, request, animationName, fromLocalPos, delegate(string eventName)
			{
				PlayMechanicAudio(request, animationName, fromLocalPos, MechanicAudioTrigger.SpineEvent, eventName);
				if (eventName == switchEvent)
				{
					SwitchToTarget();
				}
			}, delegate
			{
				if (instance.gameObject == null || instance.actionToken != actionToken)
				{
					if (!switched && request.type == 21 && request.ownerId > 0)
					{
						runtime?.CommitGopherRelocation(request.ownerId, new Vector2Int(resolvedTargetX, resolvedTargetY), out var _);
					}
					onComplete?.Invoke();
				}
				else
				{
					SwitchToTarget();
					instance.isPlayingAction = false;
					int num = ((request.toHp > 0) ? request.toHp : request.hp);
					int num2 = ((request.toState > 0) ? request.toState : request.state);
					int num3 = ((request.toVariant > 0) ? request.toVariant : request.variant);
					if (!RestoreLayeredIdleIfNeeded(request, targetKey, targetLocalPos, width, height, num3, num, num2))
					{
						MechanicBlock mechanicBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, num3);
						mechanicBlock.hp = num;
						mechanicBlock.state = num2;
						mechanicBlock.visualVariant = num3;
						mechanicBlock.color = request.color;
						RestoreBoardRenderLayer(instance, mechanicBlock);
						PlayIdle(instance, num3, num, num2);
					}
					onComplete?.Invoke();
				}
			});
			void SwitchToTarget()
			{
				if (!switched && !(instance.gameObject == null))
				{
					if (request.type == 21 && request.ownerId > 0 && runtime != null && runtime.CommitGopherRelocation(request.ownerId, new Vector2Int(resolvedTargetX, resolvedTargetY), out var committedTarget2))
					{
						resolvedTargetX = committedTarget2.x;
						resolvedTargetY = committedTarget2.y;
						targetLocalPos = ResolveMechanicLocalPosition(resolvedTargetX, resolvedTargetY, width, height);
						string committedTargetKey = MakeSpineKey(resolvedTargetX, resolvedTargetY, request.type);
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
			}
		}

		private void PlayStateChangeOverlayEffect(MechanicAnimationRequest request, MechanicResolvedVisual fromVisual, string animationName, string key, Vector3 localPos, int width, int height, int toVariant, Action onComplete)
		{
			MechanicBlock toBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, toVariant);
			toBlock.hp = ((request.toHp > 0) ? request.toHp : request.hp);
			toBlock.state = ((request.toState > 0) ? request.toState : request.state);
			toBlock.visualVariant = toVariant;
			ResolveRenderLayer(toBlock, MechanicRenderPurpose.StateEffect, out var sortingOrder, out var zOffset, out var _);
			PlayTemporarySpineEffect(fromVisual, animationName, $"MechanicStateEffect_{request.x}_{request.y}_{request.type}", localPos, width, height, sortingOrder, zOffset, onComplete, CreateMechanicAudioEventHandler(request, animationName, localPos), request);
		}

		private bool RestoreLayeredIdleIfNeeded(MechanicAnimationRequest request, string actionKey, Vector3 localPos, int width, int height, int idleVariant, int idleHp, int idleState)
		{
			MechanicBlock idleBlock = MechanicBlockDefs.CreateRuntimeBlock(request.type, idleVariant);
			idleBlock.hp = idleHp;
			idleBlock.state = idleState;
			idleBlock.visualVariant = idleVariant;
			ResolveRenderLayer(idleBlock, out var sortingOrder, out var zOffset, out var objectPrefix);
			MechanicResolvedVisual idleVisual = MechanicVisualResolver.Resolve(visualRegistry, idleBlock, MechanicVisualPurpose.Board);
			if (idleVisual.spinePrefab == null || !TryGetIdleLayerAnimations(idleVisual, out var layerAnimations))
			{
				return false;
			}
			DestroySpineVisual(actionKey);
			DrawSpineVisualLayers(actionKey, request.x, request.y, idleBlock, idleVisual, $"{objectPrefix}_{request.x}_{request.y}_{request.type}", sortingOrder, zOffset, localPos, width, height, layerAnimations);
			return true;
		}

		private void PlayTemporarySpineEffect(MechanicResolvedVisual visual, string animationName, string objectName, Vector3 localPos, int width, int height, int sortingOrder, float zOffset, Action onComplete, Action<string> onEvent = null, MechanicAnimationRequest? audioRequest = null)
		{
			if (visual.spinePrefab == null || string.IsNullOrEmpty(animationName))
			{
				onComplete?.Invoke();
				return;
			}
			GameObject effectObj = UnityEngine.Object.Instantiate(visual.spinePrefab, gridView.transform, false);
			effectObj.name = objectName;
			effectObj.transform.localPosition = localPos + new Vector3(visual.spineOffset.x, visual.spineOffset.y, zOffset);
			transientSpineObjects.Add(effectObj);
			MechanicSpinePlayer player = effectObj.GetComponent<MechanicSpinePlayer>();
			if (player == null)
			{
				player = effectObj.AddComponent<MechanicSpinePlayer>();
			}
			player.SetSortingOrder(sortingOrder);
			player.Play(animationName, false);
			Vector2 fitSize = ResolveMechanicFitSize(width, height);
			player.FitToSize(fitSize.x, fitSize.y, visual.preserveSpineAspect, MechanicSpineFitBoundsSource.CurrentPose);
			ApplyConfiguredSpineScale(effectObj.transform, visual.spineScale);
			bool effectFinished = false;
			StartCoroutine(CompleteTransientSpineAfterDelay(effectObj, 4f, FinishEffect));
			if (audioRequest.HasValue)
			{
				PlayOnceWithMechanicAudioTimeline(player, audioRequest.Value, animationName, localPos, onEvent, FinishEffect);
			}
			else
			{
				player.PlayOnceWithEvents(animationName, onEvent, FinishEffect);
			}
			AlignSpinePlayerBoneToLocalPosition(player, effectObj, visual.anchorBoneName, localPos + new Vector3(visual.spineOffset.x, visual.spineOffset.y, zOffset));
			void FinishEffect()
			{
				if (!effectFinished)
				{
					effectFinished = true;
					DestroyTransientSpineObject(effectObj);
					onComplete?.Invoke();
				}
			}
		}

		private static bool ShouldReleaseVisualStateOverrideAtAnimationStart(MechanicAnimationRequest request)
		{
			return (request.type == 3 || request.type == 6) && request.action == MechanicAnimationAction.StateChanged && !request.removeAfterAnimation;
		}

		public void PlayBoardScatterSpines(int sourceX, int sourceY, int sourceWidth, int sourceHeight, IReadOnlyList<Vector2Int> targetCells, MechanicBlock visualBlock, string targetAnimation, string flyAnimation, string boardLandAnimation, string sizeReferenceAnimation, Action<IReadOnlyList<Vector2Int>> onLanded, Action onComplete)
		{
			if (gridView == null || visualRegistry == null || targetCells == null || targetCells.Count == 0 || visualBlock == null)
			{
				onLanded?.Invoke(targetCells);
				onComplete?.Invoke();
				return;
			}
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, visualBlock, MechanicVisualPurpose.Board);
			if (visual.spinePrefab == null)
			{
				onLanded?.Invoke(targetCells);
				onComplete?.Invoke();
				return;
			}
			Vector3 sourceLocalPos = ResolveMechanicLocalPosition(sourceX, sourceY, Mathf.Max(1, sourceWidth), Mathf.Max(1, sourceHeight));
			List<GameObject> spawnedObjects = new List<GameObject>();
			int pending = targetCells.Count;
			bool landed = false;
			for (int i = 0; i < targetCells.Count; i++)
			{
				Vector2Int target = targetCells[i];
				Vector3 targetLocalPos = gridView.GetCellWorldPosition(target.x, target.y);
				ResolveRenderLayer(visualBlock, MechanicRenderPurpose.StateEffect, out var targetSortingOrder, out var targetZOffset, out var objectPrefix);
				ResolveRenderLayer(visualBlock, MechanicRenderPurpose.Fly, out var flySortingOrder, out var flyZOffset, out objectPrefix);
				GameObject targetObj = CreateTemporarySpineObject(visual, $"MechanicScatterTarget_{target.x}_{target.y}", targetLocalPos, targetSortingOrder, targetZOffset, targetAnimation, true, 1, 1, MechanicSpineFitBoundsSource.CurrentPose, true);
				if (targetObj != null)
				{
					spawnedObjects.Add(targetObj);
				}
				GameObject catObj = CreateTemporarySpineObject(visual, $"MechanicScatterFly_{sourceX}_{sourceY}_{i}", sourceLocalPos, flySortingOrder, flyZOffset, flyAnimation, true, 1, 1, MechanicSpineFitBoundsSource.CurrentPose, true, sizeReferenceAnimation);
				if (catObj == null)
				{
					FinishOne();
					continue;
				}
				spawnedObjects.Add(catObj);
				MechanicSpinePlayer player = catObj.GetComponent<MechanicSpinePlayer>();
				float distance = Vector3.Distance(sourceLocalPos, targetLocalPos);
				float duration = Mathf.Clamp(distance * 0.08f, 0.18f, 0.55f);
				catObj.transform.DOLocalMove(targetLocalPos + new Vector3(0f, 0f, flyZOffset), duration).SetEase(Ease.OutQuad).OnComplete(delegate
				{
					if (targetObj != null)
					{
						UnityEngine.Object.Destroy(targetObj);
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
			void FinishOne()
			{
				pending--;
				if (pending <= 0)
				{
					if (!landed)
					{
						landed = true;
						onLanded?.Invoke(targetCells);
					}
					for (int j = 0; j < spawnedObjects.Count; j++)
					{
						if (spawnedObjects[j] != null)
						{
							UnityEngine.Object.Destroy(spawnedObjects[j]);
						}
					}
					onComplete?.Invoke();
				}
			}
		}

		public void PlayBlockGroupScatter(int sourceX, int sourceY, int sourceWidth, int sourceHeight, IReadOnlyList<Vector2Int> targetCells, IReadOnlyList<int> blockVariants, string targetAnimation, string flyAnimation, bool clockwise, Action<IReadOnlyList<Vector2Int>> onLanded, Action onComplete)
		{
			if (gridView == null || visualRegistry == null || targetCells == null || targetCells.Count == 0 || blockVariants == null)
			{
				onLanded?.Invoke(targetCells);
				onComplete?.Invoke();
				return;
			}
			Vector3 sourceLocalPos = ResolveMechanicLocalPosition(sourceX, sourceY, Mathf.Max(1, sourceWidth), Mathf.Max(1, sourceHeight));
			MechanicBlock blockGroup = MechanicBlockDefs.CreateRuntimeBlock(15, 1);
			MechanicResolvedVisual blockGroupVisual = MechanicVisualResolver.Resolve(visualRegistry, blockGroup, MechanicVisualPurpose.Board);
			List<GameObject> spawnedObjects = new List<GameObject>();
			int pending;
			int count = (pending = Mathf.Min(targetCells.Count, blockVariants.Count));
			bool landed = false;
			if (count <= 0)
			{
				onLanded?.Invoke(targetCells);
				onComplete?.Invoke();
				return;
			}
			for (int i = 0; i < count; i++)
			{
				Vector2Int target = targetCells[i];
				Vector3 targetLocalPos = gridView.GetCellWorldPosition(target.x, target.y);
				ResolveRenderLayer(blockGroup, MechanicRenderPurpose.StateEffect, out var targetSortingOrder, out var targetZOffset, out var objectPrefix);
				ResolveRenderLayer(blockGroup, MechanicRenderPurpose.Fly, out var flySortingOrder, out var flyZOffset, out objectPrefix);
				GameObject targetObj = CreateTemporarySpineObject(blockGroupVisual, $"MechanicBlockGroupTarget_{target.x}_{target.y}", targetLocalPos, targetSortingOrder, targetZOffset, targetAnimation, true, 1, 1);
				if (targetObj != null)
				{
					spawnedObjects.Add(targetObj);
				}
				MechanicBlock normalBlock = MechanicBlockDefs.CreateRuntimeBlock(1, blockVariants[i]);
				GameObject flyObj = CreateTemporaryBlockGroupFlyObject(normalBlock, $"MechanicBlockGroupFly_{sourceX}_{sourceY}_{i}", sourceLocalPos, flyAnimation, flySortingOrder, flyZOffset);
				if (flyObj == null)
				{
					if (targetObj != null)
					{
						UnityEngine.Object.Destroy(targetObj);
					}
					FinishOne();
					continue;
				}
				spawnedObjects.Add(flyObj);
				float distance = Vector3.Distance(sourceLocalPos, targetLocalPos);
				float duration = Mathf.Clamp(distance * 0.08f, 0.22f, 0.62f);
				float spinAngle = (clockwise ? (-360f) : 360f);
				Tween rotateTween = flyObj.transform.DORotate(new Vector3(0f, 0f, spinAngle), 0.36f, RotateMode.FastBeyond360).SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart);
				Sequence sequence = DOTween.Sequence();
				Vector3 baseScale = flyObj.transform.localScale;
				flyObj.transform.localScale = Vector3.zero;
				sequence.Append(flyObj.transform.DOScale(baseScale * 1.15f, 0.14f).SetEase(Ease.OutBack));
				sequence.Append(flyObj.transform.DOScale(baseScale, 0.06f).SetEase(Ease.OutSine));
				sequence.Append(flyObj.transform.DOLocalMove(targetLocalPos + new Vector3(0f, 0f, flyZOffset), duration).SetEase(Ease.InOutSine));
				sequence.OnComplete(delegate
				{
					rotateTween.Kill();
					flyObj.transform.localRotation = Quaternion.identity;
					if (targetObj != null)
					{
						UnityEngine.Object.Destroy(targetObj);
					}
					FinishOne();
				});
			}
			void FinishOne()
			{
				pending--;
				if (pending <= 0)
				{
					if (!landed)
					{
						landed = true;
						onLanded?.Invoke(targetCells);
					}
					for (int j = 0; j < spawnedObjects.Count; j++)
					{
						if (spawnedObjects[j] != null)
						{
							UnityEngine.Object.Destroy(spawnedObjects[j]);
						}
					}
					onComplete?.Invoke();
				}
			}
		}

		private GameObject CreateTemporaryBlockGroupFlyObject(MechanicBlock block, string objectName, Vector3 localPos, string flyAnimation, int sortingOrder, float zOffset)
		{
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
			if (visual.spinePrefab != null && !string.IsNullOrEmpty(flyAnimation))
			{
				return CreateTemporarySpineObject(visual, objectName, localPos, sortingOrder, zOffset, flyAnimation, true, 1, 1);
			}
			Sprite sprite = ((visual.sprite != null) ? visual.sprite : MechanicVisualFactory.GetSprite(visualRegistry, block));
			if (sprite == null)
			{
				Debug.LogWarning($"[MechanicOverlayView] BlockGroup fly '{objectName}' skipped because no visual was found for {block.type}_{block.variant}.");
				return null;
			}
			GameObject obj = new GameObject(objectName);
			obj.transform.SetParent(gridView.transform, false);
			obj.transform.localPosition = localPos + new Vector3(0f, 0f, zOffset);
			SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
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

		private GameObject CreateTemporarySpineObject(MechanicResolvedVisual visual, string objectName, Vector3 localPos, int sortingOrder, float zOffset, string animationName, bool loop, int width, int height, MechanicSpineFitBoundsSource fitBoundsSource = MechanicSpineFitBoundsSource.SetupPose, bool? preserveAspectOverride = null, string sizeReferenceAnimation = null)
		{
			if (visual.spinePrefab == null || string.IsNullOrEmpty(animationName))
			{
				Debug.LogWarning("[MechanicOverlayView] Temporary Spine '" + objectName + "' skipped. prefab=" + ((visual.spinePrefab == null) ? "null" : visual.spinePrefab.name) + ", animation='" + animationName + "'.");
				return null;
			}
			GameObject obj = UnityEngine.Object.Instantiate(visual.spinePrefab, gridView.transform, false);
			obj.name = objectName;
			obj.transform.localPosition = localPos + new Vector3(visual.spineOffset.x, visual.spineOffset.y, zOffset);
			transientSpineObjects.Add(obj);
			MechanicSpinePlayer player = obj.GetComponent<MechanicSpinePlayer>();
			if (player == null)
			{
				player = obj.AddComponent<MechanicSpinePlayer>();
			}
			player.SetSortingOrder(sortingOrder);
			bool useSizeReference = !string.IsNullOrEmpty(sizeReferenceAnimation) && sizeReferenceAnimation != animationName;
			player.Play(useSizeReference ? sizeReferenceAnimation : animationName, !useSizeReference && loop);
			Vector2 fitSize = ResolveMechanicFitSize(width, height);
			player.FitToSize(fitSize.x, fitSize.y, preserveAspectOverride ?? visual.preserveSpineAspect, fitBoundsSource);
			ApplyConfiguredSpineScale(obj.transform, visual.spineScale);
			if (useSizeReference)
			{
				player.Play(animationName, loop);
			}
			AlignSpinePlayerBoneToLocalPosition(player, obj, visual.anchorBoneName, localPos + new Vector3(visual.spineOffset.x, visual.spineOffset.y, zOffset));
			return obj;
		}

		private bool IsSpineActionPlaying(string baseKey)
		{
			if (spineVisuals.TryGetValue(baseKey, out var baseInstance) && baseInstance != null && baseInstance.gameObject != null && baseInstance.isPlayingAction)
			{
				return true;
			}
			string layerPrefix = baseKey + ":layer:";
			foreach (KeyValuePair<string, MechanicSpineVisualInstance> pair in spineVisuals)
			{
				MechanicSpineVisualInstance instance = pair.Value;
				if (!pair.Key.StartsWith(layerPrefix, StringComparison.Ordinal) || instance == null || instance.gameObject == null || !instance.isPlayingAction)
				{
					continue;
				}
				return true;
			}
			return false;
		}

		private void AlignSpineBoneToLocalPosition(MechanicSpineVisualInstance instance, string boneName, Vector3 targetLocalPosition)
		{
			if (instance != null && !(instance.gameObject == null) && !(instance.player == null) && !(gridView == null) && !string.IsNullOrEmpty(boneName) && instance.player.TryGetBoneWorldPosition(boneName, out var boneWorldPosition))
			{
				Vector3 boneLocalPosition = gridView.transform.InverseTransformPoint(boneWorldPosition);
				Vector3 offset = targetLocalPosition - boneLocalPosition;
				offset.z = 0f;
				instance.gameObject.transform.localPosition += offset;
			}
		}

		private void AlignSpinePlayerBoneToLocalPosition(MechanicSpinePlayer player, GameObject target, string boneName, Vector3 targetLocalPosition)
		{
			if (!(player == null) && !(target == null) && !(gridView == null) && !string.IsNullOrEmpty(boneName) && player.TryGetBoneWorldPosition(boneName, out var boneWorldPosition))
			{
				Vector3 boneLocalPosition = gridView.transform.InverseTransformPoint(boneWorldPosition);
				Vector3 offset = targetLocalPosition - boneLocalPosition;
				offset.z = 0f;
				target.transform.localPosition += offset;
			}
		}

		public bool TryGetSpineVisualScale(int x, int y, int type, out Vector3 scale)
		{
			scale = Vector3.one;
			string key = MakeSpineKey(x, y, type);
			if (!spineVisuals.TryGetValue(key, out var instance) || instance?.gameObject == null)
			{
				if (type == 6)
				{
					return TryGetTargetBoxItemSpineVisualScale(x, y, out scale);
				}
				return false;
			}
			scale = instance.gameObject.transform.localScale;
			return true;
		}

		public bool TryGetSpineBoneWorldPosition(int x, int y, int type, string boneName, out Vector3 worldPosition)
		{
			worldPosition = Vector3.zero;
			string key = MakeSpineKey(x, y, type);
			if (type == 4 && mailBoxBreadOverlayPlayers.TryGetValue(key, out var breadOverlayPlayer) && breadOverlayPlayer != null && breadOverlayPlayer.TryGetBoneWorldPosition(boneName, out worldPosition))
			{
				return true;
			}
			MechanicSpineVisualInstance instance;
			return spineVisuals.TryGetValue(key, out instance) && instance?.gameObject != null && instance.player != null && instance.player.TryGetBoneWorldPosition(boneName, out worldPosition);
		}

		public bool PlayGravityFall(int fromX, int fromY, int toX, int toY, MechanicBlock block, float duration, bool playLandAnimation, bool playDeathAnimation, Action<Vector3> onComplete, Action onCancelled = null)
		{
			if (gridView == null || visualRegistry == null || block == null || fromY == toY)
			{
				return false;
			}
			int variant = ((block.visualVariant > 0) ? block.visualVariant : block.variant);
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
			ApplyDefaultParticleBinding(block.type, ref visual);
			if (visual.spinePrefab == null || string.IsNullOrEmpty(visual.fallStartAnimation) || string.IsNullOrEmpty(visual.fallLoopAnimation) || (playLandAnimation && string.IsNullOrEmpty(visual.fallLandAnimation)) || (playDeathAnimation && string.IsNullOrEmpty(visual.dieAnimation)))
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
				ResolveRenderLayer(block, MechanicRenderPurpose.Movement, out var gravitySortingOrder, out var gravityZOffset, out var gravityObjectPrefix);
				instance = DetachSpineVisualForGravity(fromKey, gravityKey);
				detachedSourceVisual = instance != null;
				if (instance == null)
				{
					instance = GetOrCreateSpineVisual(gravityKey, fromX, fromY, block, visual, $"{gravityObjectPrefix}_{fromX}_{fromY}_{block.type}", gravitySortingOrder, gravityZOffset, fromLocalPos, 1, 1);
				}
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
				cancelAction = CancelGravityFall;
				instance.gravityFallCancellation = cancelAction;
				instance.player.PlayOnce(visual.fallStartAnimation, delegate
				{
					if (instance.gameObject == null || instance.actionToken != actionToken)
					{
						CancelGravityFall();
					}
					else
					{
						instance.player.Play(visual.fallLoopAnimation, true);
						instance.gameObject.transform.DOLocalMove(targetLocalPos + new Vector3(0f, 0f, instance.zOffset), Mathf.Max(0.01f, duration)).SetEase(Ease.Linear).OnComplete(delegate
						{
							if (instance.gameObject == null || instance.actionToken != actionToken)
							{
								CancelGravityFall();
							}
							else if (playLandAnimation)
							{
								MechanicAnimationRequest mechanicAnimationRequest = default(MechanicAnimationRequest);
								mechanicAnimationRequest.type = block.type;
								mechanicAnimationRequest.variant = variant;
								mechanicAnimationRequest.fromVariant = variant;
								mechanicAnimationRequest.toVariant = variant;
								mechanicAnimationRequest.hp = block.hp;
								mechanicAnimationRequest.toHp = block.hp;
								mechanicAnimationRequest.state = block.state;
								mechanicAnimationRequest.toState = block.state;
								mechanicAnimationRequest.x = toX;
								mechanicAnimationRequest.y = toY;
								mechanicAnimationRequest.position = new Vector2Int(toX, toY);
								mechanicAnimationRequest.width = 1;
								mechanicAnimationRequest.height = 1;
								mechanicAnimationRequest.action = MechanicAnimationAction.Land;
								MechanicAnimationRequest request = mechanicAnimationRequest;
								PlayMechanicAudio(request, visual.fallLandAnimation, targetLocalPos, MechanicAudioTrigger.AnimationStart);
								PlayOnceWithMechanicAudioTimeline(instance.player, request, visual.fallLandAnimation, targetLocalPos, null, Finish);
							}
							else if (playDeathAnimation)
							{
								if (visual.dieParticlePrefab != null)
								{
									SpawnConfiguredUiParticle(visual.dieParticlePrefab, visual, targetLocalPos, $"MechanicGravityDeathParticle_{block.type}_{fromX}_{fromY}", block.type);
								}
								Vector2 vector = ResolveMechanicFitSize(1, 1);
								instance.player.FitAnimationToSize(visual.dieAnimation, vector.x, vector.y, visual.preserveSpineAspect);
								ApplyConfiguredSpineScale(instance.gameObject.transform, visual.spineScale);
								instance.player.PlayOnce(visual.dieAnimation, FinishCollected);
							}
							else
							{
								Finish();
							}
						});
					}
				});
				completedSuccessfully = true;
				return true;
				void CancelGravityFall()
				{
					suppressedSpineKeys.Remove(targetKey);
					Vector3 completedScale3 = ((instance?.gameObject != null) ? instance.gameObject.transform.localScale : Vector3.one);
					CompleteGravityFall(completedScale3, true);
				}
				void CompleteGravityFall(Vector3 completedScale, bool cancelled)
				{
					if (!completionSent)
					{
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
				}
				void Finish()
				{
					if (instance.gameObject == null || instance.actionToken != actionToken)
					{
						CancelGravityFall();
					}
					else
					{
						instance.isPlayingAction = false;
						spineVisuals.Remove(gravityKey);
						suppressedSpineKeys.Remove(targetKey);
						spineVisuals[targetKey] = instance;
						instance.key = targetKey;
						instance.x = toX;
						instance.y = toY;
						ResolveRenderLayer(block, out var boardSortingOrder, out var boardZOffset, out var boardObjectPrefix);
						instance.sortingOrder = boardSortingOrder;
						instance.zOffset = boardZOffset;
						instance.player.SetSortingOrder(boardSortingOrder);
						instance.gameObject.name = $"{boardObjectPrefix}_{toX}_{toY}_{block.type}";
						instance.gameObject.transform.localPosition = targetLocalPos + new Vector3(0f, 0f, instance.zOffset);
						PlayIdle(instance, variant, block.hp, block.state);
						CompleteGravityFall(instance.gameObject.transform.localScale, false);
					}
				}
				void FinishCollected()
				{
					if (instance.gameObject == null || instance.actionToken != actionToken)
					{
						CancelGravityFall();
					}
					else
					{
						Vector3 completedScale2 = instance.gameObject.transform.localScale;
						instance.isPlayingAction = false;
						if (spineVisuals.TryGetValue(gravityKey, out var current) && current == instance)
						{
							spineVisuals.Remove(gravityKey);
						}
						suppressedSpineKeys.Remove(targetKey);
						UnityEngine.Object.Destroy(instance.gameObject);
						CompleteGravityFall(completedScale2, false);
					}
				}
			}
			finally
			{
				if (!completedSuccessfully)
				{
					CleanupFailedGravityFall(fromKey, targetKey, gravityKey, instance, detachedSourceVisual);
				}
			}
		}

		private void CleanupFailedGravityFall(string fromKey, string targetKey, string gravityKey, MechanicSpineVisualInstance instance, bool detachedSourceVisual)
		{
			try
			{
				if (detachedSourceVisual && instance?.gameObject != null)
				{
					if (spineVisuals.TryGetValue(gravityKey, out var current) && current == instance)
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
				else if (spineVisuals.ContainsKey(gravityKey))
				{
					DestroySpineVisual(gravityKey);
				}
				else
				{
					if (!(instance?.gameObject != null))
					{
						return;
					}
					Action cancelGravityFall2 = instance.gravityFallCancellation;
					instance.gravityFallCancellation = null;
					instance.actionToken++;
					cancelGravityFall2?.Invoke();
					Renderer[] renderers = instance.gameObject.GetComponentsInChildren<Renderer>(true);
					for (int i = 0; i < renderers.Length; i++)
					{
						if (renderers[i] != null)
						{
							renderers[i].enabled = false;
						}
					}
					instance.gameObject.SetActive(false);
					UnityEngine.Object.Destroy(instance.gameObject);
				}
			}
			finally
			{
				suppressedSpineKeys.Remove(targetKey);
			}
		}

		private MechanicSpineVisualInstance DetachSpineVisualForGravity(string sourceKey, string gravityKey)
		{
			if (string.IsNullOrEmpty(sourceKey) || string.IsNullOrEmpty(gravityKey) || !spineVisuals.TryGetValue(sourceKey, out var instance) || instance?.gameObject == null)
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
			foreach (KeyValuePair<int, CrystalPathAnimator> pair in crystalPathVisuals)
			{
				if (pair.Value != null && pair.Value.IsBlockingGravityForColumns(columns))
				{
					return true;
				}
			}
			for (int i = 0; i < blockingCrystalPathAnimations.Count; i++)
			{
				CrystalPathAnimator animator = blockingCrystalPathAnimations[i];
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
				CrystalPathAnimator animator = blockingCrystalPathAnimations[i];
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
			foreach (KeyValuePair<string, MechanicSpineVisualInstance> pair in spineVisuals)
			{
				if (pair.Key.StartsWith("targetbox-item:", StringComparison.Ordinal) && pair.Key.EndsWith(suffix, StringComparison.Ordinal))
				{
					MechanicSpineVisualInstance instance = pair.Value;
					if (!(instance?.gameObject == null))
					{
						scale = instance.gameObject.transform.localScale;
						return true;
					}
				}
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
			HashSet<int> rows = ((previewRows != null) ? new HashSet<int>(previewRows) : new HashSet<int>());
			HashSet<int> columns = ((previewColumns != null) ? new HashSet<int>(previewColumns) : new HashSet<int>());
			if (rows.Count == 0 && columns.Count == 0)
			{
				ClearPreviewTipAnimations();
				return;
			}
			HashSet<string> activeTipKeys = new HashSet<string>();
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					MechanicBlock block = runtime.cells[x, y]?.baseBlock;
					if (block == null || block.type != 10 || runtime.IsBaseInteractionBlocked(x, y))
					{
						continue;
					}
					int variant = ((block.visualVariant > 0) ? block.visualVariant : block.variant);
					if ((variant != 1 || !columns.Contains(x)) && (variant != 2 || !rows.Contains(y)))
					{
						continue;
					}
					MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
					if (!(visual.spinePrefab == null) && !string.IsNullOrEmpty(visual.previewTipAnimation))
					{
						string key = MakeSpineKey(x, y, block.type);
						activeTipKeys.Add(key);
						if (!spineVisuals.TryGetValue(key, out var instance) || instance?.gameObject == null)
						{
							ResolveRenderLayer(block, out var sortingOrder, out var zOffset, out var objectPrefix);
							DrawMechanicVisual(x, y, block, $"{objectPrefix}_{x}_{y}_{block.type}_{block.variant}", sortingOrder, zOffset);
							spineVisuals.TryGetValue(key, out instance);
						}
						if (instance != null && !(instance.gameObject == null) && !instance.isPlayingAction && (!instance.isPlayingPreviewTip || !(instance.previewTipAnimation == visual.previewTipAnimation)))
						{
							instance.isPlayingPreviewTip = true;
							instance.previewTipAnimation = visual.previewTipAnimation;
							StartPreviewTipAudio(instance, visual.previewTipAnimation);
							instance.player.Play(visual.previewTipAnimation, true);
						}
					}
				}
			}
			StopPreviewTipAnimationsExcept(activeTipKeys);
		}

		public void ClearPreviewTipAnimations()
		{
			StopPreviewTipAnimationsExcept(null);
		}

		private void DrawSpineVisual(int x, int y, MechanicBlock block, MechanicResolvedVisual visual, string objectName, int sortingOrder, float zOffset, Vector3 localPos, int visualWidth, int visualHeight)
		{
			string key = MakeSpineKey(x, y, block.type);
			if (!suppressedSpineKeys.Contains(key))
			{
				if (TryGetIdleLayerAnimations(visual, out var layerAnimations))
				{
					DrawSpineVisualLayers(key, x, y, block, visual, objectName, sortingOrder, zOffset, localPos, visualWidth, visualHeight, layerAnimations);
					return;
				}
				currentSpineKeys.Add(key);
				MechanicSpineVisualInstance instance = GetOrCreateSpineVisual(key, x, y, block, visual, objectName, sortingOrder, zOffset, localPos, visualWidth, visualHeight);
			}
		}

		private void DrawSpineVisualLayers(string baseKey, int x, int y, MechanicBlock block, MechanicResolvedVisual visual, string objectName, int sortingOrder, float zOffset, Vector3 localPos, int visualWidth, int visualHeight, string[] layerAnimations)
		{
			DestroySpineVisual(baseKey, true);
			for (int i = 0; i < layerAnimations.Length; i++)
			{
				string layerAnimation = layerAnimations[i];
				string layerKey = MakeSpineLayerKey(baseKey, i);
				currentSpineKeys.Add(layerKey);
				ResolveIdleLayerRenderLayer(block, sortingOrder, zOffset, i, out var layerSortingOrder, out var layerZOffset);
				MechanicSpineVisualInstance instance = GetOrCreateSpineVisual(layerKey, x, y, block, visual, $"{objectName}_Layer{i}", layerSortingOrder, layerZOffset, localPos, visualWidth, visualHeight);
				if (instance != null)
				{
					bool shouldPlayLayer = !instance.isIdleLayer || instance.idleLayerIndex != i || instance.idleLayerAnimation != layerAnimation;
					instance.isIdleLayer = true;
					instance.idleLayerIndex = i;
					instance.idleLayerAnimation = layerAnimation;
					if (!instance.isPlayingAction && !instance.isPlayingPreviewTip && shouldPlayLayer)
					{
						instance.player.Play(layerAnimation, visual.loopIdle);
					}
				}
			}
		}

		private static void ResolveIdleLayerRenderLayer(MechanicBlock block, int defaultSortingOrder, float defaultZOffset, int layerIndex, out int sortingOrder, out float zOffset)
		{
			if (block != null && block.type == 6)
			{
				switch (layerIndex)
				{
				case 0:
					sortingOrder = 100;
					zOffset = -0.2f;
					break;
				case 1:
					sortingOrder = 200;
					zOffset = -0.24f;
					break;
				default:
					sortingOrder = 300 + layerIndex - 2;
					zOffset = -0.23f - (float)(layerIndex - 2) * 0.001f;
					break;
				}
			}
			else
			{
				sortingOrder = defaultSortingOrder + layerIndex;
				zOffset = defaultZOffset - (float)layerIndex * 0.001f;
			}
		}

		private MechanicSpineVisualInstance GetOrCreateSpineVisual(string key, int x, int y, MechanicBlock block, MechanicResolvedVisual visual, string objectName, int sortingOrder, float zOffset, Vector3 localPos, int visualWidth, int visualHeight)
		{
			bool created = false;
			if (!spineVisuals.TryGetValue(key, out var instance) || instance.gameObject == null)
			{
				GameObject spineObj = UnityEngine.Object.Instantiate(visual.spinePrefab, gridView.transform, false);
				spineObj.name = objectName;
				MechanicSpinePlayer player = spineObj.GetComponent<MechanicSpinePlayer>();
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
			if (block.type == 8)
			{
				instance.player.SetLunaBlendModeFallback(true);
			}
			int variant = ((block.visualVariant > 0) ? block.visualVariant : block.variant);
			bool shouldPlayIdle = created || instance.variant != variant || instance.hp != block.hp || instance.state != block.state || instance.idleAnimation != visual.idleAnimation;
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
			MechanicSpineFitBoundsSource desiredFitBoundsSource = ((block.type == 8 || block.type == 3) ? MechanicSpineFitBoundsSource.CurrentPose : ResolveFitBoundsSource(block));
			if (!instance.hasFittedSize || instance.fittedWidth != visualWidth || instance.fittedHeight != visualHeight || instance.fittedVariant != variant || instance.fittedPreserveSpineAspect != preserveSpineAspect || instance.fittedBoundsSource != desiredFitBoundsSource || instance.fittedScale != visual.spineScale)
			{
				if (block.type == 20)
				{
					ApplyCurtainFitScale(instance.gameObject.transform, visualWidth, visualHeight);
					ApplyConfiguredSpineScale(instance.gameObject.transform, visual.spineScale);
				}
				else
				{
					Vector2 fitSize = ((block.type == 8) ? ResolveCupHolderFitSize(visualWidth, visualHeight) : ((block.type != 3) ? ResolveMechanicFitSize(visualWidth, visualHeight) : ResolveFullCellVisualSize()));
					float fitWidth = fitSize.x;
					float fitHeight = fitSize.y;
					MechanicSpineFitBoundsSource fitBoundsSource = MechanicSpineFitBoundsSource.SetupPose;
					if (block.type == 8)
					{
						fitBoundsSource = MechanicSpineFitBoundsSource.CurrentPose;
						if (visualWidth > 1 || visualHeight > 1)
						{
							if (visualWidth >= visualHeight)
							{
								fitWidth *= 1.07f;
							}
							else
							{
								fitHeight *= 1.07f;
							}
						}
					}
					else if (block.type == 3)
					{
						fitBoundsSource = MechanicSpineFitBoundsSource.CurrentPose;
					}
					else if (block.type == 13)
					{
						ApplyPipeFitScale(block.variant, ref fitWidth, ref fitHeight);
					}
					instance.player.FitToSize(fitWidth, fitHeight, preserveSpineAspect, ResolveFitBoundsSource(block, fitBoundsSource));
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
			if (instance == null || instance.type != 20 || instance.gameObject == null)
			{
				return;
			}
			if (instance.curtainCountText == null)
			{
				Transform textTransform = instance.gameObject.transform.Find("NumAnchor/NumText");
				instance.curtainCountText = ((textTransform != null) ? textTransform.GetComponent<TMP_Text>() : null);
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
					if (curtain != null && curtain.anchorX == instance.x && curtain.anchorY == instance.y)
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
				textRenderer.sortingOrder = 1000;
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
				string key = MakeSpineKey(curtain.anchorX, curtain.anchorY, 20);
				if (spineVisuals.TryGetValue(key, out var instance) && instance != null)
				{
					UpdateCurtainCountText(instance, curtain.remainingLayer);
				}
				break;
			}
		}

		private static MechanicSpineFitBoundsSource ResolveFitBoundsSource(MechanicBlock block, MechanicSpineFitBoundsSource fallback = MechanicSpineFitBoundsSource.SetupPose)
		{
			return (block != null && block.type == 9 && block.hp <= 0) ? MechanicSpineFitBoundsSource.CurrentPose : fallback;
		}

		private static bool ResolvePreserveSpineAspect(MechanicBlock block, bool fallback)
		{
			return (block != null && block.type == 9 && block.hp <= 0) || fallback;
		}

		private static void ApplyConfiguredSpineScale(Transform target, Vector2 scale)
		{
			if (!(target == null))
			{
				Vector2 resolvedScale = ((scale == Vector2.zero) ? Vector2.one : scale);
				target.localScale = new Vector3(target.localScale.x * resolvedScale.x, target.localScale.y * resolvedScale.y, target.localScale.z);
			}
		}

		public bool PlayCurtainGetFly(Vector2Int sourceCell, MechanicCurtainRuntimeEntity targetCurtain, int collectedColor, Action onReach, Action onArrive)
		{
			if (gridView == null || visualRegistry == null || targetCurtain?.block == null)
			{
				return false;
			}
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, targetCurtain.block, MechanicVisualPurpose.Board);
			ApplyDefaultParticleBinding(20, ref visual);
			if (visual.collectionEffectSpinePrefab == null)
			{
				return false;
			}
			Vector3 sourceLocalPos = gridView.GetCellWorldPosition(sourceCell);
			if (!TryResolveCurtainGetTargetLocalPosition(targetCurtain, out var targetLocalPos))
			{
				targetLocalPos = ResolveCurtainLocalPosition(targetCurtain.anchorX, targetCurtain.anchorY, targetCurtain.width, targetCurtain.height);
			}
			GameObject obj = UnityEngine.Object.Instantiate(visual.collectionEffectSpinePrefab, gridView.transform, false);
			obj.name = $"CurtainGetFly_{sourceCell.x}_{sourceCell.y}_{targetCurtain.id}";
			ResolveRenderLayer(targetCurtain.block, MechanicRenderPurpose.Fly, out var flySortingOrder, out var flyZOffset, out var _);
			obj.transform.localPosition = sourceLocalPos + new Vector3(0f, 0f, flyZOffset);
			transientSpineObjects.Add(obj);
			MechanicSpinePlayer player = obj.GetComponent<MechanicSpinePlayer>();
			if (player == null)
			{
				player = obj.AddComponent<MechanicSpinePlayer>();
			}
			player.SetSortingOrder(flySortingOrder);
			player.SetSkin(ResolveCurtainSkinName(collectedColor));
			Vector2 fitSize = ResolveSingleCellVisualSize();
			player.FitToSize(fitSize.x, fitSize.y, true);
			bool arrived = false;
			StartCoroutine(CompleteTransientSpineAfterDelay(obj, 4f, DestroyAndArrive));
			if (!string.IsNullOrEmpty(visual.collectionShowAnimation))
			{
				player.PlayOnce(visual.collectionShowAnimation, StartFly);
			}
			else
			{
				StartFly();
			}
			return true;
			void DestroyAndArrive()
			{
				if (!arrived)
				{
					arrived = true;
					DestroyTransientSpineObject(obj);
					onArrive?.Invoke();
				}
			}
			void PlayGet()
			{
				if (obj == null)
				{
					onArrive?.Invoke();
				}
				else
				{
					onReach?.Invoke();
					if (visual.collectionGetParticlePrefab != null)
					{
						SpawnConfiguredUiParticle(visual.collectionGetParticlePrefab, visual, targetLocalPos, $"CurtainGetParticle_{sourceCell.x}_{sourceCell.y}_{targetCurtain.id}", 20);
					}
					if (!string.IsNullOrEmpty(visual.collectionGetAnimation))
					{
						player.PlayOnce(visual.collectionGetAnimation, DestroyAndArrive);
					}
					else
					{
						DestroyAndArrive();
					}
				}
			}
			void StartFly()
			{
				if (obj == null)
				{
					onArrive?.Invoke();
				}
				else
				{
					if (!string.IsNullOrEmpty(visual.collectionFlyAnimation))
					{
						player.Play(visual.collectionFlyAnimation, true);
					}
					obj.transform.DOLocalMove(targetLocalPos + new Vector3(0f, 0f, flyZOffset), 0.38f).SetEase(Ease.InCubic).OnComplete(PlayGet);
				}
			}
		}

		private bool TryResolveCurtainGetTargetLocalPosition(MechanicCurtainRuntimeEntity targetCurtain, out Vector3 localPosition)
		{
			localPosition = Vector3.zero;
			if (targetCurtain == null || gridView == null)
			{
				return false;
			}
			string key = MakeSpineKey(targetCurtain.anchorX, targetCurtain.anchorY, 20);
			if (spineVisuals.TryGetValue(key, out var instance) && instance?.player != null && instance.gameObject != null && instance.player.TryGetFirstExistingBoneWorldPosition(CurtainGetTargetBoneNames, out var worldPosition))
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
			MechanicBlock block = MechanicBlockDefs.CreateRuntimeBlock(instance.type, variant);
			block.hp = hp;
			block.state = state;
			block.visualVariant = variant;
			block.color = instance.color;
			UpdateCurtainCountText(instance, hp);
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, block, MechanicVisualPurpose.Board);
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
			if (block == null || block.type != 20)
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
			if (block != null && block.type == 13 && runtime != null && runtime.TryGetPipeVisualContext(x, y, out var pathIndex, out var pathLength, out var fromDirection, out var toDirection))
			{
				string idleAnimation = MechanicVisualResolver.GetPipeIdleAnimation(visual, (block.visualVariant > 0) ? block.visualVariant : block.variant, pathIndex, pathLength, fromDirection, toDirection);
				if (!string.IsNullOrEmpty(idleAnimation))
				{
					visual.idleAnimation = idleAnimation;
				}
			}
		}

		private static void ApplyPipeRotation(Transform transform, MechanicBlock block)
		{
			if (!(transform == null) && block != null && block.type == 13)
			{
				int variant = ((block.visualVariant > 0) ? block.visualVariant : block.variant);
				transform.localRotation = Quaternion.Euler(0f, 0f, MechanicVisualResolver.GetPipeRotationZ(variant));
			}
		}

		private static void ApplyPipeFitScale(int variant, ref float fitWidth, ref float fitHeight)
		{
			if (variant >= 1 && variant <= 4)
			{
				fitWidth *= 1.02f;
				fitHeight *= 1.02f;
			}
			else if (variant >= 5 && variant <= 8)
			{
				fitWidth *= 1.035f;
				fitHeight *= 1.035f;
			}
			else if (variant == 9 || variant == 11)
			{
				fitHeight *= 1.04f;
			}
			else if (variant == 10 || variant == 12)
			{
				fitWidth *= 1.04f;
			}
		}

		private void StopPreviewTipAnimationsExcept(HashSet<string> activeTipKeys)
		{
			foreach (KeyValuePair<string, MechanicSpineVisualInstance> pair in spineVisuals)
			{
				MechanicSpineVisualInstance instance = pair.Value;
				if (instance != null && !(instance.gameObject == null) && instance.isPlayingPreviewTip && (activeTipKeys == null || !activeTipKeys.Contains(pair.Key)))
				{
					StopPreviewTipAudio(instance);
					instance.isPlayingPreviewTip = false;
					instance.previewTipAnimation = null;
					if (!instance.isPlayingAction)
					{
						PlayIdle(instance, instance.variant, instance.hp, instance.state);
					}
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
				localPos += new Vector3((float)(width - 1) * pitchX * 0.5f, (float)(height - 1) * pitchY * 0.5f, 0f);
			}
			return localPos;
		}

		private Vector2 ResolveSingleCellVisualSize()
		{
			float cellPixelSize = gridView.CellSize * 100f;
			GridConfig config = gridView.Chessboard?.Config;
			Vector2 pixelSize = ((config != null) ? config.GetResolvedBlockPixelSize(cellPixelSize) : new Vector2(cellPixelSize, cellPixelSize));
			return pixelSize / 100f * 0.9f;
		}

		private Vector2 ResolveFullCellVisualSize()
		{
			if (gridView == null)
			{
				return Vector2.zero;
			}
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
			return new Vector2(gridView.CellSize * (float)resolvedWidth + gridView.CellSpacing * (float)(resolvedWidth - 1), gridView.CellSize * (float)resolvedHeight + gridView.CellSpacing * (float)(resolvedHeight - 1));
		}

		private Vector2 ResolveMechanicFitSize(int width, int height)
		{
			int resolvedWidth = Mathf.Max(1, width);
			int resolvedHeight = Mathf.Max(1, height);
			Vector2 singleCellSize = ResolveSingleCellVisualSize();
			float pitch = gridView.CellSize + gridView.CellSpacing;
			return new Vector2(singleCellSize.x + (float)(resolvedWidth - 1) * pitch, singleCellSize.y + (float)(resolvedHeight - 1) * pitch);
		}

		private Vector2 ResolveCupHolderFitSize(int width, int height)
		{
			return new Vector2(gridView.CellSize * (float)Mathf.Max(1, width), gridView.CellSize * (float)Mathf.Max(1, height));
		}

		private void ApplyCurtainFitScale(Transform target, int width, int height)
		{
			if (!(target == null) && !(gridView == null))
			{
				Vector2 visualSize = ResolveCoveredVisualSize(width, height);
				float authoredWidth = (float)Mathf.Max(1, width) * 0.83f;
				float authoredHeight = (float)Mathf.Max(1, height) * 0.83f;
				target.localScale = new Vector3(visualSize.x / authoredWidth * 1f, visualSize.y / authoredHeight * 1f, 1f);
			}
		}

		private Vector3 ResolveCurtainLocalPosition(int anchorX, int anchorY, int width, int height)
		{
			Vector3 localPos = gridView.GetCellWorldPosition(anchorX, anchorY);
			float pitchX = gridView.CellSize + gridView.CellSpacing;
			float pitchY = gridView.CellSize + gridView.CellSpacing;
			return localPos + new Vector3((float)(Mathf.Max(1, width) - 1) * pitchX * 0.5f, (float)(Mathf.Max(1, height) - 1) * pitchY + gridView.CellSize * 0.56f, 0f);
		}

		private void PruneStaleSpineVisuals()
		{
			staleSpineKeys.Clear();
			foreach (KeyValuePair<string, MechanicSpineVisualInstance> pair in spineVisuals)
			{
				MechanicSpineVisualInstance instance = pair.Value;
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
					if (!pendingCupHolderLightDeathKeys.Contains(pair.Key) && !instance.isPlayingAction)
					{
						PlayCupHolderLightDeath(pair.Key, instance);
					}
					continue;
				}
				bool staleTargetBoxLayer = instance.type == 6 && pair.Key.Contains(":layer:") && instance.idleLayerIndex > 0;
				if (!currentSpineKeys.Contains(pair.Key) && !instance.isPlayingAction && !visualStateOverrides.ContainsKey(pair.Key) && (staleTargetBoxLayer || runtime == null || !runtime.HasPendingAnimationRequest(instance.type, instance.x, instance.y)))
				{
					staleSpineKeys.Add(pair.Key);
				}
			}
			for (int i = 0; i < staleSpineKeys.Count; i++)
			{
				DestroySpineVisual(staleSpineKeys[i]);
			}
		}

		private void PruneStaleCrystalPathVisuals()
		{
			staleCrystalPathIds.Clear();
			foreach (KeyValuePair<int, CrystalPathAnimator> pair in crystalPathVisuals)
			{
				if (!currentCrystalPathIds.Contains(pair.Key))
				{
					staleCrystalPathIds.Add(pair.Key);
				}
			}
			for (int i = 0; i < staleCrystalPathIds.Count; i++)
			{
				int id = staleCrystalPathIds[i];
				if (!crystalPathVisuals.TryGetValue(id, out var animator))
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
			List<string> gravityVisualKeys = new List<string>();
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
				if (spineVisuals.TryGetValue(key, out var instance))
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
				Renderer[] renderers = instance.gameObject.GetComponentsInChildren<Renderer>(true);
				for (int i = 0; i < renderers.Length; i++)
				{
					if (renderers[i] != null)
					{
						renderers[i].enabled = false;
					}
				}
				instance.gameObject.SetActive(false);
				UnityEngine.Object.Destroy(instance.gameObject);
			}
			spineVisuals.Remove(key);
		}

		private IEnumerator CompleteTransientSpineAfterDelay(GameObject effectObject, float delay, Action onTimeout)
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
			UnityEngine.Object.Destroy(effectObject);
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
			if (request.type == 13 && request.ownerId > 0)
			{
				return $"pipe-terminal:{request.ownerId}";
			}
			if (request.type == 21 && request.ownerId > 0)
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
			return key?.StartsWith("targetbox-item:", StringComparison.Ordinal) ?? false;
		}

		private static bool IsCupHolderLightSpineKey(string key)
		{
			return key?.StartsWith("cupholder-light:", StringComparison.Ordinal) ?? false;
		}

		private static bool IsCupHolderLightDeathRequest(MechanicAnimationRequest request)
		{
			return request.type == 8 && request.isSubItem && request.action == MechanicAnimationAction.DieNoDestroy && request.ownerId > 0;
		}

		private void PlayCupHolderLightDeathRequest(MechanicAnimationRequest request, Action onComplete)
		{
			string key = MakeCupHolderLightSpineKey(request.ownerId, request.position.x, request.position.y);
			pendingCupHolderLightDeathKeys.Remove(key);
			if (!spineVisuals.TryGetValue(key, out var instance) || instance == null || instance.gameObject == null)
			{
				onComplete?.Invoke();
				return;
			}
			PlayMechanicAudio(request, "light_dead", ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1), MechanicAudioTrigger.AnimationStart);
			PlayCupHolderLightDeath(key, instance, onComplete, CreateMechanicAudioEventHandler(request, "light_dead", ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1)), request, ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1));
		}

		private void PlayCupHolderLightDeath(string key, MechanicSpineVisualInstance instance, Action onComplete = null, Action<string> onEvent = null, MechanicAnimationRequest? audioRequest = null, Vector3? audioLocalPosition = null)
		{
			if (string.IsNullOrEmpty(key) || instance == null || instance.gameObject == null || instance.player == null)
			{
				onComplete?.Invoke();
				return;
			}
			MechanicBlock lightBlock = MechanicBlockDefs.CreateRuntimeBlock(8, Mathf.Max(1, instance.variant));
			lightBlock.hp = instance.hp;
			lightBlock.state = instance.state;
			lightBlock.visualVariant = Mathf.Max(1, instance.variant);
			MechanicResolvedVisual particleVisual = MechanicVisualResolver.Resolve(visualRegistry, lightBlock, MechanicVisualPurpose.Board);
			ApplyDefaultParticleBinding(8, ref particleVisual);
			if (particleVisual.itemDieParticlePrefab != null)
			{
			}
			instance.isPlayingAction = true;
			instance.isPlayingPreviewTip = false;
			int actionToken = ++instance.actionToken;
			if (audioRequest.HasValue)
			{
				PlayOnceWithMechanicAudioTimeline(instance.player, audioRequest.Value, "light_dead", audioLocalPosition ?? ResolveMechanicLocalPosition(instance.x, instance.y, 1, 1), onEvent, FinishDeath);
			}
			else
			{
				instance.player.PlayOnceWithEvents("light_dead", onEvent, FinishDeath);
			}
			void FinishDeath()
			{
				if (!(instance.gameObject == null) && instance.actionToken == actionToken)
				{
					DestroySpineVisual(key);
					onComplete?.Invoke();
				}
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
			List<string> animations = new List<string>();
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
			List<string> layerKeys = new List<string>();
			foreach (KeyValuePair<string, MechanicSpineVisualInstance> pair in spineVisuals)
			{
				if (pair.Key.StartsWith(baseKey + ":layer:", StringComparison.Ordinal))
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
			if (entity?.cupHolderCups == null || DrawCupHolderLightSpines(entity))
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
					if (entity.cupHolderCups[x, y])
					{
						DrawSingleCellSprite(entity.anchorX + x, entity.anchorY + y, cupSprite, $"MechanicCup_{entity.id}_{x}_{y}", 200, -0.24f);
					}
				}
			}
		}

		private bool DrawCupHolderLightSpines(MechanicMultiCellEntity entity)
		{
			if (entity?.block == null)
			{
				return false;
			}
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, entity.block, MechanicVisualPurpose.Board);
			if (visual.spinePrefab == null)
			{
				return false;
			}
			visual.idleAnimation = "light_stand";
			visual.idleLayerAnimations = null;
			visual.loopIdle = true;
			string rackKey = MakeSpineKey(entity.anchorX, entity.anchorY, entity.block.type);
			spineVisuals.TryGetValue(rackKey, out var rackInstance);
			bool isHorizontal = entity.width >= entity.height;
			for (int y = 0; y < entity.height; y++)
			{
				for (int x = 0; x < entity.width; x++)
				{
					if (entity.cupHolderCups[x, y])
					{
						int cellX = entity.anchorX + x;
						int cellY = entity.anchorY + y;
						string itemKey = MakeCupHolderLightSpineKey(entity.id, cellX, cellY);
						currentSpineKeys.Add(itemKey);
						Vector3 cellLocalPos = gridView.GetCellWorldPosition(cellX, cellY);
						int boneIndex = (isHorizontal ? (x + 1) : (entity.height - y));
						string boneName = (isHorizontal ? $"light1_{boneIndex}" : $"light2_{boneIndex}");
						if (rackInstance?.player != null && rackInstance.player.TryGetBoneWorldPosition(boneName, out var boneWorldPosition))
						{
							cellLocalPos = gridView.transform.InverseTransformPoint(boneWorldPosition);
							cellLocalPos.z = 0f;
						}
						MechanicSpineVisualInstance instance = GetOrCreateSpineVisual(itemKey, cellX, cellY, entity.block, visual, $"MechanicCupHolderLight_{entity.id}_{x}_{y}", 200, -0.24f, cellLocalPos, 1, 1);
						if (instance != null && !(instance.gameObject == null))
						{
							instance.alignBoneEveryFrame = false;
							instance.alignBoneName = null;
						}
					}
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
			if (visualRegistry != null && visualRegistry.TryGetBinding(block.type, (block.visualVariant > 0) ? block.visualVariant : block.variant, out var binding))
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
				return (binding.goalSprite != null) ? binding.goalSprite : binding.boardSprite;
			}
			return null;
		}

		private void DrawTargetBoxItems(MechanicMultiCellEntity entity)
		{
			if (entity?.targetBoxItems == null || entity.block == null)
			{
				return;
			}
			MechanicBlock displayedDoor = ResolveVisualStateBlock(entity.anchorX, entity.anchorY, entity.block);
			if (displayedDoor.hp > 1 || DrawTargetBoxItemSpines(entity))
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
					if (entity.targetBoxItems[x, y])
					{
						DrawSingleCellSprite(entity.anchorX + x, entity.anchorY + y, itemSprite, $"MechanicTargetItem_{entity.id}_{x}_{y}", 200, -0.24f);
					}
				}
			}
		}

		private bool DrawTargetBoxItemSpines(MechanicMultiCellEntity entity)
		{
			MechanicBlock itemBlock = MechanicBlockDefs.CreateRuntimeBlock(6, 1);
			itemBlock.hp = 1;
			itemBlock.state = 1;
			itemBlock.variant = 1;
			itemBlock.visualVariant = 1;
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, itemBlock, MechanicVisualPurpose.Board);
			if (visual.spinePrefab == null)
			{
				return false;
			}
			visual.idleAnimation = "stand2";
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
					int cellX = entity.anchorX + x;
					int cellY = entity.anchorY + y;
					string itemKey = MakeTargetBoxItemSpineKey(entity.id, cellX, cellY);
					Vector3 cellLocalPos = gridView.GetCellWorldPosition(cellX, cellY);
					MechanicSpineVisualInstance instance = GetOrCreateSpineVisual(itemKey, cellX, cellY, itemBlock, visual, $"MechanicTargetItem_{entity.id}_{x}_{y}", 200, -0.24f, cellLocalPos, 1, 1);
					if (instance == null || instance.gameObject == null)
					{
						if (fallbackSprite != null)
						{
							DrawSingleCellSprite(cellX, cellY, fallbackSprite, $"MechanicTargetItem_{entity.id}_{x}_{y}", 200, -0.24f);
						}
						continue;
					}
					currentSpineKeys.Add(itemKey);
					if (instance.isPlayingAction)
					{
						continue;
					}
					if (string.IsNullOrEmpty(visual.anchorBoneName))
					{
						Vector2 itemOffset = Vector2.zero;
						if (x == 0 && y == 0)
						{
							itemOffset = new Vector2(0.13f, -0.22f);
						}
						if (x == 0 && y == 1)
						{
							itemOffset = new Vector2(0.13f, -0.4f);
						}
						if (x == 1 && y == 0)
						{
							itemOffset = new Vector2(-0.09f, -0.22f);
						}
						if (x == 1 && y == 1)
						{
							itemOffset = new Vector2(-0.09f, -0.4f);
						}
						instance.alignBoneEveryFrame = true;
						instance.alignBoneName = "blq";
						instance.alignTargetLocalPosition = cellLocalPos + new Vector3(itemOffset.x, itemOffset.y, instance.zOffset);
						if (!spineBoneAlignmentVisuals.Contains(instance))
						{
							spineBoneAlignmentVisuals.Add(instance);
						}
					}
					AlignSpineBoneToLocalPosition(instance, instance.alignBoneName, instance.alignTargetLocalPosition);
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
			MechanicBlock itemBlock = MechanicBlockDefs.CreateRuntimeBlock(6, 1);
			itemBlock.hp = 1;
			itemBlock.state = 1;
			itemBlock.variant = 1;
			itemBlock.visualVariant = 1;
			MechanicResolvedVisual visual = MechanicVisualResolver.Resolve(visualRegistry, itemBlock, MechanicVisualPurpose.Board);
			if (visual.contentSprite != null)
			{
				return visual.contentSprite;
			}
			return MechanicVisualResolver.GetSprite(visualRegistry, itemBlock, MechanicVisualPurpose.Goal);
		}

		private void DrawSingleCellSprite(int x, int y, Sprite sprite, string objectName, int sortingOrder, float zOffset)
		{
			if (!(sprite == null))
			{
				GameObject obj = RentSpawnedSpriteObject(objectName);
				obj.transform.localPosition = gridView.GetCellWorldPosition(x, y) + new Vector3(0f, 0f, zOffset);
				SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>();
				renderer.sprite = sprite;
				renderer.sortingOrder = sortingOrder;
				Vector2 spriteSize = sprite.bounds.size;
				Vector2 fitSize = ResolveSingleCellVisualSize();
				obj.transform.localScale = new Vector3(fitSize.x / spriteSize.x, fitSize.y / spriteSize.y, 1f);
			}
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
			foreach (GameObject obj in spawned)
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
			DestroySpineVisual(MakeSpineKey(anchorX, anchorY, 20));
			string ownerSuffix = "_" + ownerId;
			foreach (GameObject transientObject in new List<GameObject>(transientSpineObjects))
			{
				if (transientObject != null && transientObject.name.StartsWith("CurtainGetFly_", StringComparison.Ordinal) && transientObject.name.EndsWith(ownerSuffix, StringComparison.Ordinal))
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
			foreach (KeyValuePair<string, MechanicSpinePlayer> pair2 in mailBoxBreadOverlayPlayers)
			{
				if (pair2.Value != null)
				{
					pair2.Value.gameObject.SetActive(false);
					UnityEngine.Object.Destroy(pair2.Value.gameObject);
				}
			}
			mailBoxBreadOverlayPlayers.Clear();
			uiParticleBoneFollows.Clear();
			activeAnimationQueues.Clear();
			ClearSpawnedSprites();
			foreach (KeyValuePair<string, MechanicSpineVisualInstance> item in new List<KeyValuePair<string, MechanicSpineVisualInstance>>(spineVisuals))
			{
				DestroySpineVisual(item.Key);
			}
			foreach (CrystalPathAnimator animator in blockingCrystalPathAnimations)
			{
				if (animator != null)
				{
					animator.gameObject.SetActive(false);
					UnityEngine.Object.Destroy(animator.gameObject);
				}
			}
			blockingCrystalPathAnimations.Clear();
			foreach (KeyValuePair<int, CrystalPathAnimator> pair in new List<KeyValuePair<int, CrystalPathAnimator>>(crystalPathVisuals))
			{
				if (pair.Value != null)
				{
					pair.Value.gameObject.SetActive(false);
					UnityEngine.Object.Destroy(pair.Value.gameObject);
				}
			}
			crystalPathVisuals.Clear();
			if (uiParticleRoot != null)
			{
				uiParticleRoot.gameObject.SetActive(false);
				UnityEngine.Object.Destroy(uiParticleRoot.gameObject);
				uiParticleRoot = null;
				uiParticleCanvas = null;
			}
			if (!(gridView != null))
			{
				return;
			}
			MechanicSpinePlayer[] remainingPlayers = gridView.GetComponentsInChildren<MechanicSpinePlayer>(true);
			foreach (MechanicSpinePlayer remainingPlayer in remainingPlayers)
			{
				if (remainingPlayer != null && remainingPlayer.gameObject != base.gameObject)
				{
					remainingPlayer.gameObject.SetActive(false);
					UnityEngine.Object.Destroy(remainingPlayer.gameObject);
				}
			}
		}

		private void OnDestroy()
		{
			if (runtime != null)
			{
				runtime.CupHolderLightRemoved -= HandleCupHolderLightRemoved;
			}
			ClearAllMechanicVisuals();
		}
	}
}
