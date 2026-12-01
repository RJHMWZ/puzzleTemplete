using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class SequentialClearFeedbackPlayer : MonoBehaviour
	{
		private struct BlockInfo
		{
			public Vector2Int Position;

			public Block Block;

			public BlockTypeData BlockType;

			public Chessboard Chessboard;

			public SpriteRenderer SnapshotRenderer;
		}

		[Header("触发设置")]
		[SerializeField]
		private float delay = 0f;

		[Header("消除延迟设置")]
		[Tooltip("每个方块消除之间的延迟（秒）")]
		[SerializeField]
		private float removeInterval = 0.05f;

		[Tooltip("每行/列之间的延迟（秒）")]
		[SerializeField]
		private float lineDelay = 0.1f;

		[Header("消除动画设置")]
		[Tooltip("单个方块消除动画时长（秒）")]
		[SerializeField]
		private float clearDuration = 0.15f;

		[Tooltip("消除时的缩放值")]
		[SerializeField]
		private float clearScale = 0f;

		[Tooltip("缩放动画曲线")]
		[SerializeField]
		private Ease scaleEase = Ease.InBack;

		[Header("淡出动画")]
		[Tooltip("是否启用淡出")]
		[SerializeField]
		private bool enableFade = true;

		[Tooltip("淡出动画曲线")]
		[SerializeField]
		private Ease fadeEase = Ease.InQuad;

		[Header("特效")]
		[Tooltip("方块消除时的特效预制体")]
		[SerializeField]
		private GameObject clearEffectPrefab;

		[Tooltip("特效持续时间")]
		[SerializeField]
		private float effectDuration = 0.5f;

		[Header("Luna/WebGL 性能优化")]
		[Tooltip("最大同时播放的动画数量（0=不限制）")]
		[SerializeField]
		private int maxConcurrentAnimations = 0;

		[Tooltip("是否启用简化模式（大量方块时自动启用）")]
		[SerializeField]
		private bool enableSimplifiedMode = true;

		[Tooltip("触发简化模式的方块数量阈值")]
		[SerializeField]
		private int simplifiedModeThreshold = 80;

		private Dictionary<Chessboard, List<BlockInfo>> pendingBlocks = new Dictionary<Chessboard, List<BlockInfo>>();

		private Queue<GameObject> effectPool = new Queue<GameObject>();

		private List<Tween> activeTweens = new List<Tween>(32);

		private int activeRemoveCoroutines = 0;

		private int currentAnimationCount = 0;

		private IEventBus eventBus;

		private WaitForSeconds cachedRemoveIntervalWait;

		private WaitForSeconds cachedLineDelayWait;

		private WaitForSeconds cachedDelayWait;

		private bool isInitialized = false;

		private bool isSubscriptionPending = false;

		private void Start()
		{
			InitializeCachedWaits();
			TrySubscribeToEvents();
			if (!isInitialized)
			{
				isSubscriptionPending = true;
				StartCoroutine(DelayedSubscription());
			}
		}

		private void OnEnable()
		{
			if (!isInitialized)
			{
				TrySubscribeToEvents();
			}
		}

		private IEnumerator DelayedSubscription()
		{
			int maxFrames = 10;
			int frame = 0;
			while (!isInitialized && frame < maxFrames)
			{
				yield return null;
				frame++;
				TrySubscribeToEvents();
			}
			isSubscriptionPending = false;
			if (!isInitialized)
			{
				Debug.LogWarning("[SequentialClearFeedbackPlayer] 无法订阅事件：SceneInitializer 或 EventBus 未初始化");
			}
			else
			{
				Debug.Log("[SequentialClearFeedbackPlayer] 延迟订阅成功");
			}
		}

		private void TrySubscribeToEvents()
		{
			if (!isInitialized && SceneInitializer.Instance != null && SceneInitializer.Instance.EventBus != null)
			{
				eventBus = SceneInitializer.Instance.EventBus;
				SubscribeToEvents();
				isInitialized = true;
				Debug.Log("[SequentialClearFeedbackPlayer] 事件订阅成功");
			}
		}

		private void InitializeCachedWaits()
		{
			if (removeInterval > 0f)
			{
				cachedRemoveIntervalWait = new WaitForSeconds(removeInterval);
			}
			if (lineDelay > 0f)
			{
				cachedLineDelayWait = new WaitForSeconds(lineDelay);
			}
			if (delay > 0f)
			{
				cachedDelayWait = new WaitForSeconds(delay);
			}
		}

		private void SubscribeToEvents()
		{
			if (eventBus != null)
			{
				eventBus.Subscribe<BlockDestroyedEvent>(OnBlockDestroyed);
				eventBus.Subscribe<LinesClearedEvent>(OnLinesCleared);
			}
		}

		private void UnsubscribeFromEvents()
		{
			if (eventBus != null)
			{
				eventBus.Unsubscribe<BlockDestroyedEvent>(OnBlockDestroyed);
				eventBus.Unsubscribe<LinesClearedEvent>(OnLinesCleared);
			}
		}

		private void OnBlockDestroyed(BlockDestroyedEvent e)
		{
			if (e != null && e.Chessboard != null && e.Block.IsValid && e.Block.Type != null)
			{
				if (!pendingBlocks.ContainsKey(e.Chessboard))
				{
					pendingBlocks[e.Chessboard] = new List<BlockInfo>();
				}
				pendingBlocks[e.Chessboard].Add(new BlockInfo
				{
					Position = e.Position,
					Block = e.Block,
					BlockType = e.Block.Type,
					Chessboard = e.Chessboard,
					SnapshotRenderer = CreateBlockSnapshot(e.Chessboard, e.Position)
				});
				Debug.Log($"[SequentialClearFeedbackPlayer] OnBlockDestroyed: 收集方块 {e.Position}, 当前总数={pendingBlocks[e.Chessboard].Count}");
			}
		}

		private void OnLinesCleared(LinesClearedEvent e)
		{
			if (e == null || e.Chessboard == null)
			{
				return;
			}
			List<int> clearedRows = e.ClearedRows;
			List<int> clearedColumns = e.ClearedColumns;
			if ((clearedRows == null || clearedRows.Count == 0) && (clearedColumns == null || clearedColumns.Count == 0))
			{
				DestroyPendingSnapshots(e.Chessboard);
				pendingBlocks[e.Chessboard]?.Clear();
				Debug.Log("[SequentialClearFeedbackPlayer] OnLinesCleared: 没有消除的行列");
				return;
			}
			Debug.Log($"[SequentialClearFeedbackPlayer] OnLinesCleared: 行={clearedRows?.Count ?? 0}, 列={clearedColumns?.Count ?? 0}");
			if (!pendingBlocks.TryGetValue(e.Chessboard, out var blocks) || blocks.Count == 0)
			{
				Debug.LogWarning("[SequentialClearFeedbackPlayer] OnLinesCleared: pendingBlocks 为空，可能 BlockDestroyedEvent 未被处理");
				return;
			}
			Debug.Log($"[SequentialClearFeedbackPlayer] OnLinesCleared: 待处理方块数={blocks.Count}");
			GridView gridView = null;
			if (SceneInitializer.Instance != null)
			{
				foreach (GridView gv in SceneInitializer.Instance.GridViews)
				{
					if (gv.Chessboard == e.Chessboard)
					{
						gridView = gv;
						break;
					}
				}
			}
			if (gridView == null)
			{
				Debug.LogWarning("[SequentialClearFeedbackPlayer] OnLinesCleared: 找不到 GridView");
				DestroyPendingSnapshots(e.Chessboard);
				pendingBlocks[e.Chessboard].Clear();
				return;
			}
			Dictionary<Vector2Int, BlockInfo> blockDict = new Dictionary<Vector2Int, BlockInfo>();
			foreach (BlockInfo block in blocks)
			{
				blockDict[block.Position] = block;
			}
			pendingBlocks[e.Chessboard].Clear();
			if (delay > 0f)
			{
				StartCoroutine(PlayDelayed(gridView, clearedRows, clearedColumns, blockDict));
			}
			else
			{
				StartCoroutine(RemoveSequentially(gridView, clearedRows, clearedColumns, blockDict));
			}
		}

		private IEnumerator PlayDelayed(GridView gridView, List<int> clearedRows, List<int> clearedColumns, Dictionary<Vector2Int, BlockInfo> blockDict)
		{
			if (cachedDelayWait != null)
			{
				yield return cachedDelayWait;
			}
			else if (delay > 0f)
			{
				yield return new WaitForSeconds(delay);
			}
			StartCoroutine(RemoveSequentially(gridView, clearedRows, clearedColumns, blockDict));
		}

		private IEnumerator RemoveSequentially(GridView gridView, List<int> clearedRows, List<int> clearedColumns, Dictionary<Vector2Int, BlockInfo> blockDict)
		{
			if (gridView == null || gridView.Chessboard == null)
			{
				yield break;
			}
			int width = gridView.Chessboard.Config.Width;
			int height = gridView.Chessboard.Config.Height;
			HashSet<Vector2Int> processed = new HashSet<Vector2Int>();
			int totalBlocks = blockDict.Count;
			if (enableSimplifiedMode && totalBlocks >= simplifiedModeThreshold)
			{
				yield return StartCoroutine(RemoveAllSimplified(gridView, blockDict));
				yield break;
			}
			activeRemoveCoroutines = 0;
			if (clearedColumns != null && clearedColumns.Count > 0)
			{
				List<int> sortedColumns = new List<int>(clearedColumns);
				sortedColumns.Sort();
				for (int i = 0; i < sortedColumns.Count; i++)
				{
					int col = sortedColumns[i];
					float colDelay = (float)i * lineDelay;
					StartCoroutine(RemoveColumnSequentially(gridView, col, height, blockDict, processed, colDelay));
					activeRemoveCoroutines++;
				}
			}
			if (clearedRows != null && clearedRows.Count > 0)
			{
				List<int> sortedRows = new List<int>(clearedRows);
				sortedRows.Sort();
				int columnCount = clearedColumns?.Count ?? 0;
				for (int j = 0; j < sortedRows.Count; j++)
				{
					int row = sortedRows[j];
					float rowDelay = (float)(columnCount + j) * lineDelay;
					StartCoroutine(RemoveRowSequentially(gridView, row, width, blockDict, processed, rowDelay));
					activeRemoveCoroutines++;
				}
			}
			while (activeRemoveCoroutines > 0)
			{
				yield return null;
			}
		}

		private IEnumerator RemoveAllSimplified(GridView gridView, Dictionary<Vector2Int, BlockInfo> blockDict)
		{
			yield return null;
			int processedCount = 0;
			int batchSize = Mathf.Max(5, maxConcurrentAnimations / 2);
			foreach (KeyValuePair<Vector2Int, BlockInfo> kvp in blockDict)
			{
				_ = kvp.Key;
				BlockInfo blockInfo = kvp.Value;
				PlayBlockClearAtWaveArrival(gridView, blockInfo, true);
				processedCount++;
				if (processedCount % batchSize == 0)
				{
					yield return null;
				}
			}
		}

		private IEnumerator RemoveColumnSequentially(GridView gridView, int col, int height, Dictionary<Vector2Int, BlockInfo> blockDict, HashSet<Vector2Int> processed, float initialDelay)
		{
			yield return null;
			if (initialDelay > 0f)
			{
				yield return new WaitForSeconds(initialDelay);
			}
			for (int row = height - 1; row >= 0; row--)
			{
				Vector2Int coord = new Vector2Int(col, row);
				if (!processed.Contains(coord))
				{
					if (blockDict.TryGetValue(coord, out var blockInfo))
					{
						processed.Add(coord);
						if (maxConcurrentAnimations > 0)
						{
							while (currentAnimationCount >= maxConcurrentAnimations)
							{
								yield return null;
							}
						}
						PlayBlockClearAtWaveArrival(gridView, blockInfo, false);
						if (cachedRemoveIntervalWait != null)
						{
							yield return cachedRemoveIntervalWait;
						}
						else if (removeInterval > 0f)
						{
							yield return new WaitForSeconds(removeInterval);
						}
					}
					blockInfo = default(BlockInfo);
				}
			}
			activeRemoveCoroutines--;
		}

		private IEnumerator RemoveRowSequentially(GridView gridView, int row, int width, Dictionary<Vector2Int, BlockInfo> blockDict, HashSet<Vector2Int> processed, float initialDelay)
		{
			yield return null;
			if (initialDelay > 0f)
			{
				yield return new WaitForSeconds(initialDelay);
			}
			for (int col = 0; col < width; col++)
			{
				Vector2Int coord = new Vector2Int(col, row);
				if (processed.Contains(coord))
				{
					continue;
				}
				if (blockDict.TryGetValue(coord, out var blockInfo))
				{
					processed.Add(coord);
					if (maxConcurrentAnimations > 0)
					{
						while (currentAnimationCount >= maxConcurrentAnimations)
						{
							yield return null;
						}
					}
					PlayBlockClearAtWaveArrival(gridView, blockInfo, false);
					if (cachedRemoveIntervalWait != null)
					{
						yield return cachedRemoveIntervalWait;
					}
					else if (removeInterval > 0f)
					{
						yield return new WaitForSeconds(removeInterval);
					}
				}
				blockInfo = default(BlockInfo);
			}
			activeRemoveCoroutines--;
		}

		private void PlayBlockClearAtWaveArrival(GridView gridView, BlockInfo blockInfo, bool simplified)
		{
			BlockClearVisualReachedEvent reachedEvent = new BlockClearVisualReachedEvent(blockInfo.Block, blockInfo.Chessboard, blockInfo.Position);
			eventBus?.Publish(reachedEvent);
			if (reachedEvent.SnapshotClaimed)
			{
				if (blockInfo.SnapshotRenderer != null)
				{
					ConsumeSnapshotAtWaveArrival(blockInfo.SnapshotRenderer);
				}
				else
				{
					gridView?.GetCellView(blockInfo.Position)?.SetBlockVisualVisible(false);
				}
				return;
			}
			if (blockInfo.SnapshotRenderer != null)
			{
				Object.Destroy(blockInfo.SnapshotRenderer.gameObject);
				blockInfo.SnapshotRenderer = null;
			}
			CellView cellView = ((gridView != null) ? gridView.GetCellView(blockInfo.Position) : null);
			if (!(cellView == null))
			{
				if (simplified)
				{
					PlayBlockClearAnimationSimplified(cellView, blockInfo.BlockType);
				}
				else
				{
					PlayBlockClearAnimation(cellView, blockInfo.BlockType);
				}
			}
		}

		private SpriteRenderer CreateBlockSnapshot(Chessboard chessboard, Vector2Int position)
		{
			GridView gridView = FindGridView(chessboard);
			CellView cellView = ((gridView != null) ? gridView.GetCellView(position) : null);
			SpriteRenderer source = ((cellView != null) ? cellView.GetBlockRenderer() : null);
			if (source == null || !source.enabled || source.sprite == null)
			{
				return null;
			}
			GameObject snapshotObject = new GameObject($"ClearSnapshot_{position.x}_{position.y}");
			snapshotObject.transform.SetParent(source.transform.parent, false);
			snapshotObject.transform.localPosition = source.transform.localPosition;
			snapshotObject.transform.localRotation = source.transform.localRotation;
			snapshotObject.transform.localScale = source.transform.localScale;
			SpriteRenderer snapshot = snapshotObject.AddComponent<SpriteRenderer>();
			snapshot.sprite = source.sprite;
			snapshot.color = source.color;
			snapshot.sharedMaterial = source.sharedMaterial;
			snapshot.sortingLayerID = source.sortingLayerID;
			snapshot.sortingOrder = 500;
			snapshot.flipX = source.flipX;
			snapshot.flipY = source.flipY;
			snapshot.drawMode = source.drawMode;
			snapshot.size = source.size;
			snapshot.maskInteraction = source.maskInteraction;
			return snapshot;
		}

		private void DestroyPendingSnapshots(Chessboard chessboard)
		{
			if (chessboard == null || !pendingBlocks.TryGetValue(chessboard, out var blocks))
			{
				return;
			}
			for (int i = 0; i < blocks.Count; i++)
			{
				SpriteRenderer snapshot = blocks[i].SnapshotRenderer;
				if (snapshot != null)
				{
					Object.Destroy(snapshot.gameObject);
				}
			}
		}

		private GridView FindGridView(Chessboard chessboard)
		{
			if (chessboard == null || SceneInitializer.Instance == null)
			{
				return null;
			}
			if (SceneInitializer.Instance.GridViews == null)
			{
				return null;
			}
			foreach (GridView gridView in SceneInitializer.Instance.GridViews)
			{
				if (gridView != null && gridView.Chessboard == chessboard)
				{
					return gridView;
				}
			}
			return null;
		}

		private void ConsumeSnapshotAtWaveArrival(SpriteRenderer renderer)
		{
			if (!(renderer == null))
			{
				if (clearEffectPrefab != null)
				{
					SpawnClearEffect(renderer.transform.position);
				}
				Object.Destroy(renderer.gameObject);
			}
		}

		private void PlayBlockClearAnimation(CellView cellView, BlockTypeData blockType)
		{
			if (cellView == null || blockType == null)
			{
				return;
			}
			SpriteRenderer renderer = cellView.GetBlockRenderer();
			if (!(renderer == null))
			{
				currentAnimationCount++;
				Transform target = renderer.transform;
				Vector3 originalScale = target.localScale;
				if (blockType.Sprite != null)
				{
					renderer.sprite = blockType.Sprite;
					renderer.color = Color.white;
				}
				else
				{
					renderer.color = blockType.Color;
				}
				renderer.enabled = true;
				Color originalColor = renderer.color;
				if (clearEffectPrefab != null)
				{
					SpawnClearEffect(target.position);
				}
				Sequence seq = DOTween.Sequence();
				seq.Append(target.DOScale(originalScale * clearScale, clearDuration).SetEase(scaleEase));
				if (enableFade)
				{
					seq.Join(renderer.DOFade(0f, clearDuration).SetEase(fadeEase));
				}
				seq.OnComplete(delegate
				{
					renderer.enabled = false;
					target.localScale = originalScale;
					renderer.color = originalColor;
					currentAnimationCount--;
				});
				activeTweens.Add(seq);
			}
		}

		private void PlayBlockClearAnimationSimplified(CellView cellView, BlockTypeData blockType)
		{
			if (cellView == null || blockType == null)
			{
				return;
			}
			SpriteRenderer renderer = cellView.GetBlockRenderer();
			if (!(renderer == null))
			{
				if (blockType.Sprite != null)
				{
					renderer.sprite = blockType.Sprite;
					renderer.color = Color.white;
				}
				else
				{
					renderer.color = blockType.Color;
				}
				renderer.enabled = true;
				Transform target = renderer.transform;
				Vector3 originalScale = target.localScale;
				Color originalColor = renderer.color;
				TweenerCore<Color, Color, ColorOptions> tween = renderer.DOFade(0f, clearDuration * 0.5f).SetEase(Ease.OutQuad).OnComplete(delegate
				{
					renderer.enabled = false;
					target.localScale = originalScale;
					renderer.color = originalColor;
				});
				activeTweens.Add(tween);
			}
		}

		private void SpawnClearEffect(Vector3 position)
		{
			if (!(clearEffectPrefab == null))
			{
				GameObject effect = GetFromPool();
				if (!(effect == null))
				{
					effect.transform.SetParent(base.transform, false);
					effect.transform.position = position;
					effect.transform.rotation = Quaternion.identity;
					effect.transform.localScale = Vector3.one;
					GameplaySortingOrders.ApplyToHierarchy(effect, 500);
					effect.SetActive(true);
					StartCoroutine(ReturnToPoolDelayed(effect, effectDuration));
				}
			}
		}

		private IEnumerator ReturnToPoolDelayed(GameObject obj, float delay)
		{
			yield return new WaitForSeconds(delay);
			ReturnToPool(obj);
		}

		private GameObject GetFromPool()
		{
			if (clearEffectPrefab == null)
			{
				return null;
			}
			if (effectPool.Count > 0)
			{
				GameObject obj = effectPool.Dequeue();
				if (obj != null)
				{
					return obj;
				}
			}
			return Object.Instantiate(clearEffectPrefab, base.transform);
		}

		private void ReturnToPool(GameObject obj)
		{
			if (!(obj == null))
			{
				obj.SetActive(false);
				effectPool.Enqueue(obj);
			}
		}

		private void ClearPool()
		{
			while (effectPool.Count > 0)
			{
				GameObject obj = effectPool.Dequeue();
				if (obj != null)
				{
					Object.Destroy(obj);
				}
			}
		}

		public void StopAllAnimations()
		{
			foreach (Tween tween in activeTweens)
			{
				if (tween != null && tween.IsActive())
				{
					tween.Kill();
				}
			}
			activeTweens.Clear();
		}

		private void OnDestroy()
		{
			UnsubscribeFromEvents();
			StopAllAnimations();
			ClearPool();
		}
	}
}
