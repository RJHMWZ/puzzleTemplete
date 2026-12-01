using System;
using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class SpineFeedbackPlayer : FeedbackPlayer
	{
		[Header("方块类型过滤")]
		[Tooltip("方块类型过滤（为空表示不过滤）")]
		[SerializeField]
		private List<string> blockTypeFilter = new List<string>();

		[Header("Spine 特效配置")]
		[Tooltip("包含 SkeletonAnimation 组件的 Spine 预制体")]
		[SerializeField]
		private GameObject spinePrefab;

		[Tooltip("行特效的偏移量")]
		[SerializeField]
		private Vector3 rowOffset = Vector3.zero;

		[Tooltip("列特效的偏移量")]
		[SerializeField]
		private Vector3 columnOffset = Vector3.zero;

		[Header("Editor 辅助配置")]
		[Tooltip("放入与上述预制体对应的 SkeletonDataAsset，用于在下方 Inspector 面板中提供动画和 Skin 的下拉列表")]
		[SerializeField]
		private SkeletonDataAsset skeletonDataAsset;

		[Header("Skin 匹配规则")]
		[SerializeField]
		private SpineSkinMatchMode skinMatchMode = SpineSkinMatchMode.Unified;

		[Tooltip("统一使用的 Skin 名称（Unified 模式下生效）")]
		[SpineSkin("", "skeletonDataAsset", true, true, false)]
		[SerializeField]
		private string unifiedSkinName = "default";

		[Tooltip("方块类型到 Skin 的精确映射。支持填写 normal_图片名字，例如 normal_k1 -> hong；精确映射优先于自动分配。")]
		[SerializeField]
		private List<BlockSkinMapping> skinMappings = new List<BlockSkinMapping>();

		[Header("动画名称配置")]
		[Tooltip("横向消除时播放的动画名称")]
		[SpineAnimation("", "skeletonDataAsset", true, true)]
		[SerializeField]
		private string horizontalAnimName = "clear_horizontal";

		[Tooltip("竖向消除时播放的动画名称")]
		[SpineAnimation("", "skeletonDataAsset", true, true)]
		[SerializeField]
		private string verticalAnimName = "clear_vertical";

		[Header("逐个方块特效 (图案播放)")]
		[Tooltip("是否启用行/列消除时的逐个方块特效")]
		[SerializeField]
		private bool enableSequentialEffect = false;

		[Header("Collect模式")]
		[Tooltip("开启后，消除时以放置的方块为起点，向两端计算剩余方块数并播放 show_数量 动画")]
		[SerializeField]
		private bool enableCollectMode = false;

		[Tooltip("逐个生成的特效动画名称")]
		[SpineAnimation("", "skeletonDataAsset", true, true)]
		[SerializeField]
		private string sequentialAnimName = "pattern_anim";

		[Tooltip("依次生成的间隔时间(秒)")]
		[SerializeField]
		private float sequentialDelay = 0.05f;

		[Header("旋转设置")]
		[Tooltip("对于横向消除，如果预制体默认是竖向的，是否需要程序强制旋转90度？\n（注：Spine中若已分好横竖版动画，通常不勾选，保持 Quaternion.identity 即可）")]
		[SerializeField]
		private bool rotate90ForHorizontal = false;

		[Tooltip("对于竖向消除，是否需要程序强制旋转90度？")]
		[SerializeField]
		private bool rotate90ForVertical = false;

		[Header("缩放配置")]
		[SerializeField]
		private bool scaleWithCell = true;

		[SerializeField]
		private float baseScale = 1f;

		[SerializeField]
		private float baseCellSize = 50f;

		[SerializeField]
		private int baseLineCellCount = 8;

		[SerializeField]
		private bool stretchToLineLength = true;

		[Header("性能优化")]
		[Tooltip("最大同时播放的特效数量（0=不限制）")]
		[SerializeField]
		private int maxConcurrentEffects = 15;

		[Tooltip("对象池预热数量")]
		[SerializeField]
		private int poolWarmupCount = 10;

		private Queue<GameObject> effectPool = new Queue<GameObject>();

		private int currentActiveEffects = 0;

		private Dictionary<float, WaitForSeconds> cachedWaits = new Dictionary<float, WaitForSeconds>();

		private Vector2Int lastPlacedGridPosition;

		private Shape lastPlacedShape;

		private IEventBus cachedEventBus;

		private readonly Dictionary<Chessboard, Dictionary<Vector2Int, Block>> pendingDestroyedBlocks = new Dictionary<Chessboard, Dictionary<Vector2Int, Block>>();

		private void Start()
		{
			if (spinePrefab != null && poolWarmupCount > 0)
			{
				WarmupPool(poolWarmupCount);
			}
			StartCoroutine(SubscribeToEventBus());
		}

		private IEnumerator SubscribeToEventBus()
		{
			yield return null;
			if (SceneInitializer.Instance != null)
			{
				cachedEventBus = SceneInitializer.Instance.EventBus;
				if (cachedEventBus != null)
				{
					cachedEventBus.Subscribe<ShapePlacedEvent>(OnShapePlacedLocally);
					cachedEventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyedLocally);
				}
			}
		}

		private void OnShapePlacedLocally(ShapePlacedEvent e)
		{
			if (enableSequentialEffect)
			{
				pendingDestroyedBlocks.Clear();
			}
			lastPlacedGridPosition = e.Position;
			lastPlacedShape = e.Shape;
		}

		private void OnBlockDestroyedLocally(BlockDestroyedEvent e)
		{
			if (enableSequentialEffect && e != null && e.Chessboard != null && e.Block.IsValid && e.Block.Type != null)
			{
				if (!pendingDestroyedBlocks.TryGetValue(e.Chessboard, out var blocks))
				{
					blocks = new Dictionary<Vector2Int, Block>();
					pendingDestroyedBlocks[e.Chessboard] = blocks;
				}
				blocks[e.Position] = e.Block;
			}
		}

		private bool PublishBlockClearVisualReached(GridView gridView, Vector2Int position)
		{
			if (!enableSequentialEffect || cachedEventBus == null || gridView == null || gridView.Chessboard == null || !pendingDestroyedBlocks.TryGetValue(gridView.Chessboard, out var blocks) || !blocks.TryGetValue(position, out var block))
			{
				return false;
			}
			blocks.Remove(position);
			BlockClearVisualReachedEvent reachedEvent = new BlockClearVisualReachedEvent(block, gridView.Chessboard, position);
			cachedEventBus.Publish(reachedEvent);
			return reachedEvent.SnapshotClaimed;
		}

		public override bool CanPlay(FeedbackContext context)
		{
			if (!base.CanPlay(context))
			{
				return false;
			}
			if (blockTypeFilter != null && blockTypeFilter.Count > 0)
			{
				string blockTypeId = context.BlockTypeId;
				if (string.IsNullOrEmpty(blockTypeId) && !string.IsNullOrEmpty(context.SourceShapeMainBlockTypeId))
				{
					blockTypeId = context.SourceShapeMainBlockTypeId;
				}
				if (string.IsNullOrEmpty(blockTypeId))
				{
					if (skinMatchMode == SpineSkinMatchMode.Unified && (context.EventType == GameEventType.LinesCleared || context.EventType == GameEventType.MatchCleared))
					{
						return true;
					}
					return false;
				}
				if (!IsExtendedRuntimeType(blockTypeId) && !blockTypeFilter.Contains(blockTypeId))
				{
					return false;
				}
			}
			return true;
		}

		public override void Play(FeedbackContext context)
		{
			if (spinePrefab == null || (maxConcurrentEffects > 0 && currentActiveEffects >= maxConcurrentEffects))
			{
				return;
			}
			if (context.EventType == GameEventType.LinesCleared && context.GridView != null && context.GridView.Chessboard != null)
			{
				if (context.ClearedRows != null)
				{
					foreach (int row in context.ClearedRows)
					{
						if (enableCollectMode)
						{
							PlayCollectModeRow(context, row);
							continue;
						}
						Vector3 rowPos = GetRowCenterPosition(context.GridView, row) + rowOffset;
						SpawnSpineEffect(rowPos, context, true, null, 0f, true);
						if (enableSequentialEffect)
						{
							StartCoroutine(SpawnSingleLineSequentialEffect(context.GridView, row, true, context));
						}
					}
				}
				if (context.ClearedColumns == null)
				{
					return;
				}
				{
					foreach (int col in context.ClearedColumns)
					{
						if (enableCollectMode)
						{
							PlayCollectModeCol(context, col);
							continue;
						}
						Vector3 colPos = GetColumnCenterPosition(context.GridView, col) + columnOffset;
						SpawnSpineEffect(colPos, context, false, null, 0f, true);
						if (enableSequentialEffect)
						{
							StartCoroutine(SpawnSingleLineSequentialEffect(context.GridView, col, false, context));
						}
					}
					return;
				}
			}
			bool isHorizontal = DetermineIfHorizontal(context);
			Vector3 currentOffset = (isHorizontal ? rowOffset : columnOffset);
			Vector3 position = context.WorldPosition + currentOffset;
			SpawnSpineEffect(position, context, isHorizontal);
		}

		private Vector3 GetRowCenterPosition(GridView gridView, int row)
		{
			GridConfig boardConfig = gridView.Chessboard.Config;
			float step = gridView.CellSize + gridView.CellSpacing;
			int width = boardConfig.Width;
			int height = boardConfig.Height;
			float offsetX = (float)(width - 1) * step / 2f;
			float offsetY = (float)(height - 1) * step / 2f;
			float centerX = 0f;
			float centerY = (float)row * step - offsetY;
			Vector3 localPos = new Vector3(centerX, centerY, 0f);
			return gridView.transform.TransformPoint(localPos);
		}

		private Vector3 GetColumnCenterPosition(GridView gridView, int col)
		{
			GridConfig boardConfig = gridView.Chessboard.Config;
			float step = gridView.CellSize + gridView.CellSpacing;
			int width = boardConfig.Width;
			int height = boardConfig.Height;
			float offsetX = (float)(width - 1) * step / 2f;
			float offsetY = (float)(height - 1) * step / 2f;
			float centerX = (float)col * step - offsetX;
			float centerY = 0f;
			Vector3 localPos = new Vector3(centerX, centerY, 0f);
			return gridView.transform.TransformPoint(localPos);
		}

		private Vector3 GetCellCenterPosition(GridView gridView, int col, int row)
		{
			GridConfig boardConfig = gridView.Chessboard.Config;
			float step = gridView.CellSize + gridView.CellSpacing;
			float offsetX = (float)(boardConfig.Width - 1) * step / 2f;
			float offsetY = (float)(boardConfig.Height - 1) * step / 2f;
			float posX = (float)col * step - offsetX;
			float posY = (float)row * step - offsetY;
			return gridView.transform.TransformPoint(new Vector3(posX, posY, 0f));
		}

		private void PlayCollectModeRow(FeedbackContext context, int row)
		{
			GridView gridView = context.GridView;
			GridConfig boardConfig = gridView.Chessboard.Config;
			int width = boardConfig.Width;
			int minCol = int.MaxValue;
			int maxCol = int.MinValue;
			if (lastPlacedShape != null)
			{
				Vector2Int[] offsets = lastPlacedShape.GetRotatedOffsets();
				for (int i = 0; i < offsets.Length; i++)
				{
					if (lastPlacedGridPosition.y + offsets[i].y == row)
					{
						int col = lastPlacedGridPosition.x + offsets[i].x;
						if (col < minCol)
						{
							minCol = col;
						}
						if (col > maxCol)
						{
							maxCol = col;
						}
					}
				}
			}
			if (minCol == int.MaxValue)
			{
				minCol = width / 2;
				maxCol = width / 2;
			}
			int leftCount = minCol;
			int rightCount = width - 1 - maxCol;
			if (leftCount > 0)
			{
				Vector3 leftPos = GetCellCenterPosition(gridView, minCol, row) + rowOffset;
				SpawnSpineEffect(leftPos, context, true, $"show_{leftCount}", 180f);
			}
			if (rightCount > 0)
			{
				Vector3 rightPos = GetCellCenterPosition(gridView, maxCol, row) + rowOffset;
				SpawnSpineEffect(rightPos, context, true, $"show_{rightCount}");
			}
			if (enableSequentialEffect)
			{
				PublishCollectModeSpan(gridView, row, minCol, maxCol, true);
				StartCoroutine(SpawnCollectSequentialEffect(gridView, row, true, minCol, maxCol, context));
			}
		}

		private void PlayCollectModeCol(FeedbackContext context, int col)
		{
			GridView gridView = context.GridView;
			GridConfig boardConfig = gridView.Chessboard.Config;
			int height = boardConfig.Height;
			int minRow = int.MaxValue;
			int maxRow = int.MinValue;
			if (lastPlacedShape != null)
			{
				Vector2Int[] offsets = lastPlacedShape.GetRotatedOffsets();
				for (int i = 0; i < offsets.Length; i++)
				{
					if (lastPlacedGridPosition.x + offsets[i].x == col)
					{
						int rowIdx = lastPlacedGridPosition.y + offsets[i].y;
						if (rowIdx < minRow)
						{
							minRow = rowIdx;
						}
						if (rowIdx > maxRow)
						{
							maxRow = rowIdx;
						}
					}
				}
			}
			if (minRow == int.MaxValue)
			{
				minRow = height / 2;
				maxRow = height / 2;
			}
			int bottomCount = minRow;
			int topCount = height - 1 - maxRow;
			if (bottomCount > 0)
			{
				Vector3 bottomPos = GetCellCenterPosition(gridView, col, minRow) + columnOffset;
				SpawnSpineEffect(bottomPos, context, false, $"show_{bottomCount}", 180f);
			}
			if (topCount > 0)
			{
				Vector3 topPos = GetCellCenterPosition(gridView, col, maxRow) + columnOffset;
				SpawnSpineEffect(topPos, context, false, $"show_{topCount}");
			}
			if (enableSequentialEffect)
			{
				PublishCollectModeSpan(gridView, col, minRow, maxRow, false);
				StartCoroutine(SpawnCollectSequentialEffect(gridView, col, false, minRow, maxRow, context));
			}
		}

		private void PublishCollectModeSpan(GridView gridView, int lineIndex, int minIndex, int maxIndex, bool isRow)
		{
			if (enableSequentialEffect && !(gridView == null))
			{
				int start = Mathf.Min(minIndex, maxIndex);
				int end = Mathf.Max(minIndex, maxIndex);
				for (int index = start; index <= end; index++)
				{
					Vector2Int position = (isRow ? new Vector2Int(index, lineIndex) : new Vector2Int(lineIndex, index));
					PublishBlockClearVisualReached(gridView, position);
				}
			}
		}

		private IEnumerator SpawnCollectSequentialEffect(GridView gridView, int lineIndex, bool isRow, int minIndex, int maxIndex, FeedbackContext context)
		{
			GridConfig boardConfig = gridView.Chessboard.Config;
			float step = gridView.CellSize + gridView.CellSpacing;
			float offsetX = (float)(boardConfig.Width - 1) * step / 2f;
			float offsetY = (float)(boardConfig.Height - 1) * step / 2f;
			WaitForSeconds wait = ((sequentialDelay > 0f) ? new WaitForSeconds(sequentialDelay) : null);
			int maxSteps = ((!isRow) ? Mathf.Max(minIndex, boardConfig.Height - 1 - maxIndex) : Mathf.Max(minIndex, boardConfig.Width - 1 - maxIndex));
			for (int i = 1; i <= maxSteps; i++)
			{
				bool spawned = false;
				if (isRow)
				{
					int leftCol = minIndex - i;
					int rightCol = maxIndex + i;
					if (leftCol >= 0)
					{
						Vector3 pos4 = gridView.transform.TransformPoint(new Vector3((float)leftCol * step - offsetX, (float)lineIndex * step - offsetY, 0f));
						if (!PublishBlockClearVisualReached(gridView, new Vector2Int(leftCol, lineIndex)))
						{
							SpawnSpineEffect(pos4, context, true, sequentialAnimName);
						}
						spawned = true;
					}
					if (rightCol < boardConfig.Width)
					{
						Vector3 pos3 = gridView.transform.TransformPoint(new Vector3((float)rightCol * step - offsetX, (float)lineIndex * step - offsetY, 0f));
						if (!PublishBlockClearVisualReached(gridView, new Vector2Int(rightCol, lineIndex)))
						{
							SpawnSpineEffect(pos3, context, true, sequentialAnimName);
						}
						spawned = true;
					}
				}
				else
				{
					int bottomRow = minIndex - i;
					int topRow = maxIndex + i;
					if (bottomRow >= 0)
					{
						Vector3 pos2 = gridView.transform.TransformPoint(new Vector3((float)lineIndex * step - offsetX, (float)bottomRow * step - offsetY, 0f));
						if (!PublishBlockClearVisualReached(gridView, new Vector2Int(lineIndex, bottomRow)))
						{
							SpawnSpineEffect(pos2, context, false, sequentialAnimName);
						}
						spawned = true;
					}
					if (topRow < boardConfig.Height)
					{
						Vector3 pos = gridView.transform.TransformPoint(new Vector3((float)lineIndex * step - offsetX, (float)topRow * step - offsetY, 0f));
						if (!PublishBlockClearVisualReached(gridView, new Vector2Int(lineIndex, topRow)))
						{
							SpawnSpineEffect(pos, context, false, sequentialAnimName);
						}
						spawned = true;
					}
				}
				if (spawned && wait != null)
				{
					yield return wait;
				}
			}
		}

		private IEnumerator SpawnSingleLineSequentialEffect(GridView gridView, int lineIndex, bool isRow, FeedbackContext context)
		{
			GridConfig boardConfig = gridView.Chessboard.Config;
			float step = gridView.CellSize + gridView.CellSpacing;
			int width = boardConfig.Width;
			int height = boardConfig.Height;
			float offsetX = (float)(width - 1) * step / 2f;
			float offsetY = (float)(height - 1) * step / 2f;
			WaitForSeconds wait = ((sequentialDelay > 0f) ? new WaitForSeconds(sequentialDelay) : null);
			if (isRow)
			{
				for (int col = 0; col < width; col++)
				{
					float posX2 = (float)col * step - offsetX;
					float posY2 = (float)lineIndex * step - offsetY;
					Vector3 localPos2 = new Vector3(posX2, posY2, 0f);
					Vector3 worldPos2 = gridView.transform.TransformPoint(localPos2);
					if (!PublishBlockClearVisualReached(gridView, new Vector2Int(col, lineIndex)))
					{
						SpawnSpineEffect(worldPos2, context, true, sequentialAnimName);
					}
					if (wait != null)
					{
						yield return wait;
					}
				}
				yield break;
			}
			for (int row = 0; row < height; row++)
			{
				float posX = (float)lineIndex * step - offsetX;
				float posY = (float)row * step - offsetY;
				Vector3 localPos = new Vector3(posX, posY, 0f);
				Vector3 worldPos = gridView.transform.TransformPoint(localPos);
				if (!PublishBlockClearVisualReached(gridView, new Vector2Int(lineIndex, row)))
				{
					SpawnSpineEffect(worldPos, context, false, sequentialAnimName);
				}
				if (wait != null)
				{
					yield return wait;
				}
			}
		}

		private void SpawnSpineEffect(Vector3 position, FeedbackContext context, bool isHorizontal, string overrideAnimName = null, float additionalRotationZ = 0f, bool stretchFullLine = false)
		{
			GameObject effectObj = GetFromPool();
			if (effectObj == null)
			{
				return;
			}
			currentActiveEffects++;
			effectObj.transform.SetParent(base.transform, true);
			effectObj.transform.position = position;
			Quaternion targetRotation = Quaternion.identity;
			if (isHorizontal && rotate90ForHorizontal)
			{
				targetRotation = Quaternion.Euler(0f, 0f, 90f);
			}
			else if (!isHorizontal && rotate90ForVertical)
			{
				targetRotation = Quaternion.Euler(0f, 0f, 90f);
			}
			if (spinePrefab != null && targetRotation == Quaternion.identity)
			{
				targetRotation = spinePrefab.transform.rotation;
			}
			if (additionalRotationZ != 0f)
			{
				targetRotation *= Quaternion.Euler(0f, 0f, additionalRotationZ);
			}
			effectObj.transform.rotation = targetRotation;
			float cellScale = GetEffectScale(context);
			Vector3 effectScale = Vector3.one * cellScale;
			if (stretchFullLine && stretchToLineLength && context.GridView?.Chessboard?.Config != null)
			{
				int lineCellCount = (isHorizontal ? context.GridView.Chessboard.Config.Width : context.GridView.Chessboard.Config.Height);
				int count = Mathf.Max(1, lineCellCount);
				int referenceCount = Mathf.Max(1, baseLineCellCount);
				float cellSize = Mathf.Max(0.0001f, context.GridView.CellSize);
				float spacing = Mathf.Max(0f, context.GridView.CellSpacing);
				float targetSpan = (float)count * cellSize + (float)(count - 1) * spacing;
				float lengthScale = targetSpan / ((float)referenceCount * cellSize);
				if (isHorizontal ? rotate90ForHorizontal : (!rotate90ForVertical))
				{
					effectScale.y *= lengthScale;
				}
				else
				{
					effectScale.x *= lengthScale;
				}
			}
			effectObj.transform.localScale = effectScale;
			GameplaySortingOrders.ApplyToHierarchy(effectObj, 600);
			effectObj.SetActive(true);
			SkeletonAnimation skeletonAnimation = effectObj.GetComponent<SkeletonAnimation>();
			if (skeletonAnimation == null)
			{
				Debug.LogError("[SpineFeedbackPlayer] 预制体上缺少 SkeletonAnimation 组件！", this);
				ReturnToPool(effectObj);
				return;
			}
			skeletonAnimation.AnimationState.ClearTracks();
			skeletonAnimation.Skeleton.SetToSetupPose();
			skeletonAnimation.Update(0f);
			skeletonAnimation.LateUpdate();
			GameplaySortingOrders.ApplyToHierarchy(effectObj, 600);
			string blockTypeId = context.BlockTypeId;
			if (string.IsNullOrEmpty(blockTypeId) && !string.IsNullOrEmpty(context.SourceShapeMainBlockTypeId))
			{
				blockTypeId = context.SourceShapeMainBlockTypeId;
			}
			string targetSkin = GetTargetSkin(blockTypeId);
			if (!string.IsNullOrEmpty(targetSkin))
			{
				try
				{
					skeletonAnimation.Skeleton.SetSkin(targetSkin);
					skeletonAnimation.Skeleton.SetSlotsToSetupPose();
				}
				catch (Exception e)
				{
					Debug.LogError("[SpineFeedbackPlayer] Failed to set skin: " + targetSkin + ". Error: " + e.Message);
				}
			}
			string animToPlay = ((!string.IsNullOrEmpty(overrideAnimName)) ? overrideAnimName : (isHorizontal ? horizontalAnimName : verticalAnimName));
			TrackEntry trackEntry = skeletonAnimation.AnimationState.SetAnimation(0, animToPlay, false);
			if (trackEntry != null)
			{
				skeletonAnimation.Update(0f);
				skeletonAnimation.LateUpdate();
				float duration = trackEntry.Animation.Duration;
				StartCoroutine(ReturnToPoolDelayed(effectObj, duration));
			}
			else
			{
				ReturnToPool(effectObj);
			}
		}

		private string GetTargetSkin(string blockTypeId)
		{
			if (skinMatchMode == SpineSkinMatchMode.Unified)
			{
				return unifiedSkinName;
			}
			if (!string.IsNullOrEmpty(blockTypeId))
			{
				foreach (BlockSkinMapping mapping in skinMappings)
				{
					if (mapping != null && string.Equals(mapping.BlockTypeId, blockTypeId, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(mapping.SkinName))
					{
						return mapping.SkinName;
					}
				}
				if (IsExtendedRuntimeType(blockTypeId) && skinMappings != null && skinMappings.Count > 0)
				{
					int stableIndex = 0;
					for (int j = 0; j < blockTypeId.Length; j++)
					{
						stableIndex = (stableIndex * 31 + blockTypeId[j]) & 0x7FFFFFFF;
					}
					int startIndex = stableIndex % skinMappings.Count;
					for (int i = 0; i < skinMappings.Count; i++)
					{
						BlockSkinMapping fallbackMapping = skinMappings[(startIndex + i) % skinMappings.Count];
						if (fallbackMapping != null && !string.IsNullOrEmpty(fallbackMapping.SkinName))
						{
							return fallbackMapping.SkinName;
						}
					}
				}
			}
			return unifiedSkinName;
		}

		private static bool IsExtendedRuntimeType(string blockTypeId)
		{
			return !string.IsNullOrEmpty(blockTypeId) && (blockTypeId.StartsWith("External_", StringComparison.OrdinalIgnoreCase) || blockTypeId.StartsWith("Extra", StringComparison.OrdinalIgnoreCase) || blockTypeId.StartsWith("normal_", StringComparison.OrdinalIgnoreCase));
		}

		public void SetSkinMapping(string blockTypeId, string skinName)
		{
			if (string.IsNullOrEmpty(blockTypeId) || string.IsNullOrEmpty(skinName))
			{
				return;
			}
			if (skinMappings == null)
			{
				skinMappings = new List<BlockSkinMapping>();
			}
			foreach (BlockSkinMapping mapping in skinMappings)
			{
				if (mapping == null || !string.Equals(mapping.BlockTypeId, blockTypeId, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				mapping.SkinName = skinName;
				return;
			}
			skinMappings.Add(new BlockSkinMapping
			{
				BlockTypeId = blockTypeId,
				SkinName = skinName
			});
		}

		private bool DetermineIfHorizontal(FeedbackContext context)
		{
			bool isHorizontal = true;
			if (context.EventType == GameEventType.LinesCleared)
			{
				if (context.ClearedColumns != null && context.ClearedColumns.Count > 0 && (context.ClearedRows == null || context.ClearedRows.Count == 0))
				{
					isHorizontal = false;
				}
			}
			else if (context.EventType != GameEventType.MatchCleared && !string.IsNullOrEmpty(context.BlockTypeId) && (context.BlockTypeId.EndsWith("_V", StringComparison.OrdinalIgnoreCase) || context.BlockTypeId.EndsWith("Vertical", StringComparison.OrdinalIgnoreCase)))
			{
				isHorizontal = false;
			}
			return isHorizontal;
		}

		private float GetEffectScale(FeedbackContext context)
		{
			if (!scaleWithCell)
			{
				return baseScale;
			}
			float currentCellSize = baseCellSize;
			if (context.GridView != null)
			{
				currentCellSize = context.GridView.CellSize * 100f;
			}
			float baseCellSizeValue = ((baseCellSize > 0f) ? baseCellSize : 50f);
			return baseScale * (currentCellSize / baseCellSizeValue);
		}

		private IEnumerator ReturnToPoolDelayed(GameObject instance, float delay)
		{
			if (delay <= 0f)
			{
				yield return null;
			}
			else
			{
				if (!cachedWaits.TryGetValue(delay, out var wait))
				{
					wait = new WaitForSeconds(delay);
					if (cachedWaits.Count < 10)
					{
						cachedWaits[delay] = wait;
					}
				}
				yield return wait;
			}
			ReturnToPool(instance);
		}

		private GameObject GetFromPool()
		{
			if (effectPool.Count > 0)
			{
				GameObject obj = effectPool.Dequeue();
				if (obj != null)
				{
					return obj;
				}
			}
			return UnityEngine.Object.Instantiate(spinePrefab, base.transform);
		}

		private void ReturnToPool(GameObject instance)
		{
			if (!(instance == null))
			{
				SkeletonAnimation skeletonAnimation = instance.GetComponent<SkeletonAnimation>();
				if (skeletonAnimation != null)
				{
					skeletonAnimation.ClearState();
				}
				instance.SetActive(false);
				effectPool.Enqueue(instance);
				currentActiveEffects--;
				if (currentActiveEffects < 0)
				{
					currentActiveEffects = 0;
				}
			}
		}

		public void WarmupPool(int count)
		{
			if (!(spinePrefab == null) && count > 0)
			{
				for (int i = 0; i < count; i++)
				{
					GameObject instance = UnityEngine.Object.Instantiate(spinePrefab, base.transform);
					instance.SetActive(false);
					effectPool.Enqueue(instance);
				}
			}
		}

		public void ClearPool()
		{
			while (effectPool.Count > 0)
			{
				GameObject obj = effectPool.Dequeue();
				if (obj != null)
				{
					UnityEngine.Object.Destroy(obj);
				}
			}
			effectPool.Clear();
			currentActiveEffects = 0;
		}

		private void OnDestroy()
		{
			if (cachedEventBus != null)
			{
				cachedEventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlacedLocally);
				cachedEventBus.Unsubscribe<BlockDestroyedEvent>(OnBlockDestroyedLocally);
			}
			pendingDestroyedBlocks.Clear();
			ClearPool();
		}
	}
}
