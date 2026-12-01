using System;
using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class TutorialHandIndicator : MonoBehaviour
	{
		[Serializable]
		public class GuidanceStep
		{
			[Header("起点设置")]
			[Tooltip("起点位置来源类型")]
			public PositionSourceType startSourceType = PositionSourceType.Transform;

			[Tooltip("使用Transform作为起点")]
			public Transform startTransform;

			[Tooltip("使用坐标作为起点")]
			public Vector3 startPosition;

			[Tooltip("起点Grid索引（用于GridCell模式）")]
			public int startGridIndex = 0;

			[Tooltip("起点格子坐标（用于GridCell模式）")]
			public Vector2Int startCellPosition;

			[Tooltip("起点偏移")]
			public Vector3 startOffset;

			[Header("终点设置")]
			[Tooltip("终点位置来源类型")]
			public PositionSourceType endSourceType = PositionSourceType.Transform;

			[Tooltip("使用Transform作为终点")]
			public Transform endTransform;

			[Tooltip("使用坐标作为终点")]
			public Vector3 endPosition;

			[Tooltip("终点Grid索引（用于GridCell模式）")]
			public int endGridIndex = 0;

			[Tooltip("终点格子坐标（用于GridCell模式）")]
			public Vector2Int endCellPosition;

			[Tooltip("终点偏移")]
			public Vector3 endOffset;

			public Vector3 GetStartPosition()
			{
				return GetPositionByType(startSourceType, startTransform, startPosition, startGridIndex, startCellPosition) + startOffset;
			}

			public Vector3 GetEndPosition()
			{
				return GetPositionByType(endSourceType, endTransform, endPosition, endGridIndex, endCellPosition) + endOffset;
			}

			private Vector3 GetPositionByType(PositionSourceType sourceType, Transform trans, Vector3 worldPos, int gridIndex, Vector2Int cellPos)
			{
				switch (sourceType)
				{
				case PositionSourceType.Transform:
					return (trans != null) ? trans.position : worldPos;
				case PositionSourceType.WorldPosition:
					return worldPos;
				case PositionSourceType.GridCell:
					return GetGridCellWorldPosition(gridIndex, cellPos);
				default:
					return worldPos;
				}
			}

			private Vector3 GetGridCellWorldPosition(int gridIndex, Vector2Int cellPos)
			{
				if (SceneInitializer.Instance == null)
				{
					return Vector3.zero;
				}
				List<GridView> gridViews = SceneInitializer.Instance.GridViews;
				if (gridViews == null || gridIndex < 0 || gridIndex >= gridViews.Count)
				{
					return Vector3.zero;
				}
				GridView gridView = gridViews[gridIndex];
				if (gridView == null)
				{
					return Vector3.zero;
				}
				Vector3 localPos = gridView.GetCellWorldPosition(cellPos);
				return gridView.transform.TransformPoint(localPos);
			}
		}

		[Header("引导步骤")]
		[SerializeField]
		private GuidanceStep[] guidanceSteps;

		[Header("手指设置")]
		[SerializeField]
		private Sprite handSprite;

		[SerializeField]
		private Vector3 handOffset = new Vector3(0.3f, -0.3f, 0f);

		[SerializeField]
		private int handSortingOrder = 100;

		[Header("形状虚影设置")]
		[SerializeField]
		private float ghostAlpha = 0.5f;

		[SerializeField]
		private float ghostScale = 0.9f;

		[SerializeField]
		private int shapeSortingOrder = 99;

		[SerializeField]
		private int backgroundSortingOrder = 98;

		[Header("动画设置")]
		[SerializeField]
		private float moveDuration = 1.5f;

		[SerializeField]
		private float pauseAtStart = 0.5f;

		[SerializeField]
		private float pauseAtEnd = 0.3f;

		[SerializeField]
		private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

		[SerializeField]
		[Tooltip("到达终点时是否触发预览消除/虚影特效")]
		private bool showPreviewEffectAtEnd = true;

		[Header("显示设置")]
		[SerializeField]
		private float reappearDelay = 3f;

		[SerializeField]
		private bool autoStart = true;

		[Header("目标线框设置")]
		[SerializeField]
		private bool enableTargetOutline = true;

		[SerializeField]
		private float framePadding = 0.02f;

		[SerializeField]
		private float dashLength = 0.08f;

		[SerializeField]
		private float dashGap = 0.04f;

		[SerializeField]
		private float dashThickness = 0.033f;

		[SerializeField]
		private float innerDashLengthMultiplier = 1.5f;

		[SerializeField]
		private float flowSpeed = 0.8f;

		[SerializeField]
		private int frameSortingOrder = 60;

		private SpriteRenderer handRenderer;

		private int currentStepIndex;

		private bool isPlaying;

		private bool isHidden;

		private Coroutine animationCoroutine;

		private Coroutine reappearCoroutine;

		private int currentPlacedSteps = 0;

		private GridView lastPreviewGridView;

		private Chessboard lastPreviewChessboard;

		private List<SpriteRenderer> shapeRenderers = new List<SpriteRenderer>();

		private List<SpriteRenderer> backgroundRenderers = new List<SpriteRenderer>();

		private Transform shapeContainer;

		private Vector2Int[] currentShapeOffsets;

		private float currentCellSize;

		private float currentCellSpacing;

		private Shape currentShapeData;

		private Transform dashRoot;

		private readonly List<SpriteRenderer> dashRenderers = new List<SpriteRenderer>(64);

		private readonly List<(Vector3 start, Vector3 end)> outlineSegments = new List<(Vector3, Vector3)>(128);

		private readonly List<float> segmentCumulativeLengths = new List<float>(128);

		private float totalSegmentLength;

		private float flowOffset;

		private IEventBus eventBus;

		public int CurrentStepIndex => currentStepIndex;

		public int TotalSteps
		{
			get
			{
				GuidanceStep[] array = guidanceSteps;
				return (array != null) ? array.Length : 0;
			}
		}

		public bool IsPlaying => isPlaying;

		private void Awake()
		{
			CreateHandRenderer();
			CreateShapeContainer();
			CreateDashRoot();
		}

		private void Update()
		{
			if (isPlaying && !isHidden && currentShapeOffsets == null)
			{
				UpdateShapeFromSlot();
			}
			if (isPlaying && enableTargetOutline)
			{
				AnimateDashedOutline();
			}
		}

		private void Start()
		{
			Initialize((SceneInitializer.Instance != null) ? SceneInitializer.Instance.EventBus : null);
			if (autoStart && guidanceSteps != null && guidanceSteps.Length != 0)
			{
				Play();
			}
		}

		private void OnDestroy()
		{
			if (eventBus != null)
			{
				eventBus.Unsubscribe<ShapePickedUpEvent>(OnShapePickedUp);
				eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
			}
			StopAllCoroutines();
		}

		public void Initialize(IEventBus bus)
		{
			if (eventBus != null)
			{
				eventBus.Unsubscribe<ShapePickedUpEvent>(OnShapePickedUp);
				eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
			}
			eventBus = bus;
			if (eventBus != null)
			{
				eventBus.Subscribe<ShapePickedUpEvent>(OnShapePickedUp);
				eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
			}
		}

		public void Play()
		{
			if (guidanceSteps == null || guidanceSteps.Length == 0)
			{
				Debug.LogWarning("TutorialHandIndicator: 没有设置引导步骤");
				return;
			}
			isPlaying = true;
			isHidden = false;
			SetVisible(true);
			StartAnimation();
		}

		private void ClearPreviewEffects()
		{
			if (lastPreviewGridView != null)
			{
				lastPreviewGridView.ClearAllPreviews();
				lastPreviewGridView = null;
			}
			if (eventBus != null && lastPreviewChessboard != null)
			{
				eventBus.Publish(new ShapeDragPreviewEvent(null, lastPreviewChessboard, Vector2Int.zero, false));
				eventBus.Publish(new LineClearPreviewEvent(new List<int>(), new List<int>(), lastPreviewChessboard));
				lastPreviewChessboard = null;
			}
		}

		public void Stop()
		{
			isPlaying = false;
			StopAnimation();
			SetVisible(false);
			if (dashRoot != null)
			{
				dashRoot.gameObject.SetActive(false);
			}
			ClearPreviewEffects();
		}

		public void Hide()
		{
			isHidden = true;
			StopAnimation();
			SetVisible(false);
			ClearPreviewEffects();
		}

		public void ShowAfterDelay(float delay = -1f)
		{
			if (isPlaying)
			{
				if (reappearCoroutine != null)
				{
					StopCoroutine(reappearCoroutine);
				}
				float actualDelay = ((delay >= 0f) ? delay : reappearDelay);
				reappearCoroutine = StartCoroutine(ReappearAfterDelay(actualDelay));
			}
		}

		public void Show()
		{
			if (isPlaying)
			{
				if (reappearCoroutine != null)
				{
					StopCoroutine(reappearCoroutine);
					reappearCoroutine = null;
				}
				isHidden = false;
				SetVisible(true);
				StartAnimation();
			}
		}

		public void NextStep()
		{
			if (guidanceSteps != null && guidanceSteps.Length != 0)
			{
				currentStepIndex++;
				if (currentStepIndex >= guidanceSteps.Length)
				{
					Stop();
				}
				else if (isPlaying && !isHidden)
				{
					StartAnimation();
				}
			}
		}

		public void GoToStep(int stepIndex)
		{
			if (guidanceSteps != null && stepIndex >= 0 && stepIndex < guidanceSteps.Length)
			{
				currentStepIndex = stepIndex;
				if (isPlaying && !isHidden)
				{
					StartAnimation();
				}
			}
		}

		public void SetGuidanceSteps(GuidanceStep[] steps)
		{
			guidanceSteps = steps;
			currentStepIndex = 0;
		}

		private void CreateHandRenderer()
		{
			GameObject handObj = new GameObject("Hand");
			handObj.transform.SetParent(base.transform);
			handObj.transform.localPosition = Vector3.zero;
			handRenderer = handObj.AddComponent<SpriteRenderer>();
			if (handSprite != null)
			{
				handRenderer.sprite = handSprite;
			}
			handRenderer.sortingOrder = Mathf.Max(handSortingOrder, 1110);
		}

		private void CreateShapeContainer()
		{
			GameObject container = new GameObject("ShapeGhost");
			container.transform.SetParent(base.transform);
			container.transform.localPosition = Vector3.zero;
			shapeContainer = container.transform;
		}

		private void CreateDashRoot()
		{
			GameObject rootObj = new GameObject("TargetDashOutline");
			rootObj.transform.SetParent(base.transform);
			rootObj.transform.localPosition = Vector3.zero;
			dashRoot = rootObj.transform;
			dashRoot.gameObject.SetActive(false);
		}

		private void UpdateShapeFromSlot()
		{
			ClearShapeRenderers();
			if (shapeContainer != null)
			{
				shapeContainer.gameObject.SetActive(true);
			}
			if (guidanceSteps == null || currentStepIndex >= guidanceSteps.Length)
			{
				return;
			}
			GuidanceStep step = guidanceSteps[currentStepIndex];
			Vector3 startPos = step.GetStartPosition();
			Vector3 endPos = step.GetEndPosition();
			if (SceneInitializer.Instance == null)
			{
				return;
			}
			List<GridView> gridViews = SceneInitializer.Instance.GridViews;
			if (gridViews == null || gridViews.Count == 0)
			{
				return;
			}
			GridView sourceGridView = null;
			Chessboard sourceChessboard = null;
			Vector2Int clickGridPos = Vector2Int.zero;
			foreach (GridView gv in gridViews)
			{
				if (gv?.Chessboard != null && !gv.Chessboard.IsEmpty() && !(gv.Chessboard.Config == null) && gv.Chessboard.Config.AllowRemoveShape)
				{
					Vector2Int gridPos = gv.WorldToGridPosition(startPos);
					if (gv.Chessboard.IsValidPosition(gridPos))
					{
						sourceGridView = gv;
						sourceChessboard = gv.Chessboard;
						clickGridPos = gridPos;
						break;
					}
				}
			}
			if (sourceChessboard == null)
			{
				float nearestDistance = float.PositiveInfinity;
				foreach (GridView gv2 in gridViews)
				{
					if (gv2?.Chessboard != null && !gv2.Chessboard.IsEmpty() && !(gv2.Chessboard.Config == null) && gv2.Chessboard.Config.AllowRemoveShape)
					{
						float distance = (gv2.transform.position - startPos).sqrMagnitude;
						if (!(distance >= nearestDistance))
						{
							nearestDistance = distance;
							sourceGridView = gv2;
							sourceChessboard = gv2.Chessboard;
							clickGridPos = FindFirstBlockPosition(sourceChessboard);
						}
					}
				}
			}
			if (sourceGridView == null || sourceChessboard == null)
			{
				return;
			}
			GridView targetGridView = null;
			Chessboard targetChessboard = null;
			foreach (GridView gv3 in gridViews)
			{
				if (gv3?.Chessboard != null)
				{
					Vector2Int gridPos2 = gv3.WorldToGridPosition(endPos);
					if (gv3.Chessboard.IsValidPosition(gridPos2))
					{
						targetGridView = gv3;
						targetChessboard = gv3.Chessboard;
						break;
					}
				}
			}
			if (targetGridView == null && gridViews.Count > 0)
			{
				targetGridView = gridViews[0];
				targetChessboard = gridViews[0].Chessboard;
			}
			if (targetChessboard == null)
			{
				targetChessboard = sourceChessboard;
			}
			currentCellSize = ((sourceGridView != null) ? sourceGridView.CellSize : (sourceChessboard.ActualCellSize / 100f));
			currentCellSpacing = sourceChessboard.Config.CellSpacing / 100f;
			(Vector2Int[], Block[], Shape) shapeData = ExtractShapeAtPosition(sourceChessboard, clickGridPos);
			if (shapeData.Item1 == null || shapeData.Item1.Length == 0)
			{
				return;
			}
			(currentShapeOffsets, _, currentShapeData) = shapeData;
			if (enableTargetOutline && targetGridView != null)
			{
				Vector2Int endGridPos = targetGridView.WorldToGridPosition(endPos);
				List<Vector2Int> targetCells = new List<Vector2Int>();
				for (int j = 0; j < currentShapeOffsets.Length; j++)
				{
					targetCells.Add(endGridPos + currentShapeOffsets[j]);
				}
				BuildOutlineSegments(targetGridView, targetCells);
			}
			else if (!enableTargetOutline && dashRoot != null)
			{
				dashRoot.gameObject.SetActive(false);
			}
			shapeContainer.localScale = new Vector3(ghostScale, ghostScale, 1f);
			float resolvedBlockSize = currentCellSize;
			if (sourceChessboard != null && sourceChessboard.Config != null)
			{
				float cellPixelSize = currentCellSize * 100f;
				resolvedBlockSize = sourceChessboard.Config.GetResolvedBlockPixelSize(cellPixelSize).x / 100f;
			}
			for (int i = 0; i < shapeData.Item1.Length; i++)
			{
				Block block = ((i < shapeData.Item2.Length) ? shapeData.Item2[i] : default(Block));
				float currentTargetSize = resolvedBlockSize;
				SpriteRenderer bgRenderer = null;
				if (block.IsValid && block.Type != null && block.Type.HasBackground)
				{
					GameObject bgObj = new GameObject($"BlockBg_{i}");
					bgObj.transform.SetParent(shapeContainer);
					bgRenderer = bgObj.AddComponent<SpriteRenderer>();
					bgRenderer.sprite = block.Type.BackgroundSprite;
					bgRenderer.sortingOrder = Mathf.Max(backgroundSortingOrder, 1099);
					Color bgColor = Color.white;
					bgColor.a = ghostAlpha;
					bgRenderer.color = bgColor;
					float bgScaleX = currentTargetSize;
					float bgScaleY = currentTargetSize;
					if (bgRenderer.sprite != null && bgRenderer.sprite.bounds.size.x > 0f && bgRenderer.sprite.bounds.size.y > 0f)
					{
						bgScaleX = currentTargetSize / bgRenderer.sprite.bounds.size.x;
						bgScaleY = currentTargetSize / bgRenderer.sprite.bounds.size.y;
					}
					bgObj.transform.localScale = new Vector3(bgScaleX, bgScaleY, 1f);
				}
				backgroundRenderers.Add(bgRenderer);
				GameObject blockObj = new GameObject($"Block_{i}");
				blockObj.transform.SetParent(shapeContainer);
				SpriteRenderer renderer = blockObj.AddComponent<SpriteRenderer>();
				if (block.IsValid && block.Type != null)
				{
					if (block.Type.Sprite != null)
					{
						renderer.sprite = block.Type.Sprite;
						Color c2 = Color.white;
						c2.a = ghostAlpha;
						renderer.color = c2;
					}
					else
					{
						renderer.sprite = SpriteUtils.GetSquareSprite();
						Color c = block.Type.Color;
						c.a = ghostAlpha;
						renderer.color = c;
					}
				}
				else
				{
					renderer.sprite = SpriteUtils.GetSquareSprite();
					renderer.color = new Color(1f, 1f, 1f, ghostAlpha);
				}
				renderer.sortingOrder = Mathf.Max(shapeSortingOrder, 1100);
				float scaleX = currentTargetSize;
				float scaleY = currentTargetSize;
				if (renderer.sprite != null && renderer.sprite.bounds.size.x > 0f && renderer.sprite.bounds.size.y > 0f)
				{
					scaleX = currentTargetSize / renderer.sprite.bounds.size.x;
					scaleY = currentTargetSize / renderer.sprite.bounds.size.y;
				}
				blockObj.transform.localScale = new Vector3(scaleX, scaleY, 1f);
				shapeRenderers.Add(renderer);
			}
			UpdateShapePositions(Vector3.zero);
		}

		private (Vector2Int[] offsets, Block[] blocks, Shape shape) ExtractShapeAtPosition(Chessboard board, Vector2Int clickPos)
		{
			if (board == null || board.IsEmpty())
			{
				return (null, null, null);
			}
			Vector2Int startPos = clickPos;
			if (!board.HasBlockAt(startPos))
			{
				startPos = FindFirstBlockPosition(board);
				if (startPos.x < 0)
				{
					return (null, null, null);
				}
			}
			int shapeId = board.GetShapeIdAt(startPos);
			List<Vector2Int> positions = new List<Vector2Int>();
			List<Block> blocks = new List<Block>();
			if (shapeId > 0)
			{
				for (int y = 0; y < board.Config.Height; y++)
				{
					for (int x = 0; x < board.Config.Width; x++)
					{
						Vector2Int pos = new Vector2Int(x, y);
						if (board.GetShapeIdAt(pos) == shapeId)
						{
							Cell cell = board.GetCell(pos);
							if (cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid)
							{
								positions.Add(pos);
								blocks.Add(cell.CurrentBlock.Value);
							}
						}
					}
				}
			}
			else
			{
				Cell cell2 = board.GetCell(startPos);
				if (cell2 != null && cell2.CurrentBlock.HasValue && cell2.CurrentBlock.Value.IsValid)
				{
					positions.Add(startPos);
					blocks.Add(cell2.CurrentBlock.Value);
				}
			}
			if (positions.Count == 0)
			{
				return (null, null, null);
			}
			Vector2Int anchor = positions[0];
			Vector2Int[] offsets = new Vector2Int[positions.Count];
			for (int i = 0; i < positions.Count; i++)
			{
				offsets[i] = positions[i] - anchor;
			}
			Shape extractedShape = null;
			if (blocks.Count > 0)
			{
				extractedShape = new Shape(blocks.ToArray(), offsets);
			}
			return (offsets, blocks.ToArray(), extractedShape);
		}

		private Vector2Int FindFirstBlockPosition(Chessboard board)
		{
			for (int y = 0; y < board.Config.Height; y++)
			{
				for (int x = 0; x < board.Config.Width; x++)
				{
					Vector2Int pos = new Vector2Int(x, y);
					if (board.HasBlockAt(pos))
					{
						return pos;
					}
				}
			}
			return new Vector2Int(-1, -1);
		}

		private void ClearShapeRenderers()
		{
			foreach (SpriteRenderer renderer2 in shapeRenderers)
			{
				if (renderer2 != null)
				{
					UnityEngine.Object.Destroy(renderer2.gameObject);
				}
			}
			shapeRenderers.Clear();
			foreach (SpriteRenderer renderer in backgroundRenderers)
			{
				if (renderer != null)
				{
					UnityEngine.Object.Destroy(renderer.gameObject);
				}
			}
			backgroundRenderers.Clear();
			currentShapeOffsets = null;
			if (dashRoot != null)
			{
				dashRoot.gameObject.SetActive(false);
			}
			outlineSegments.Clear();
			segmentCumulativeLengths.Clear();
			totalSegmentLength = 0f;
		}

		private void UpdateShapePositions(Vector3 basePosition)
		{
			if (shapeRenderers == null || currentShapeOffsets == null)
			{
				return;
			}
			float spacing = currentCellSize + currentCellSpacing;
			shapeContainer.position = basePosition;
			for (int i = 0; i < shapeRenderers.Count && i < currentShapeOffsets.Length; i++)
			{
				Vector2Int offset = currentShapeOffsets[i];
				Vector3 localPos = new Vector3((float)offset.x * spacing, (float)offset.y * spacing, 0f);
				shapeRenderers[i].transform.localPosition = localPos;
				if (i < backgroundRenderers.Count && backgroundRenderers[i] != null)
				{
					Vector3 bgLocalPos = localPos;
					bgLocalPos.z = 0.01f;
					backgroundRenderers[i].transform.localPosition = bgLocalPos;
				}
			}
		}

		private void SetVisible(bool visible)
		{
			if (handRenderer != null)
			{
				handRenderer.enabled = visible;
			}
			foreach (SpriteRenderer renderer2 in shapeRenderers)
			{
				if (renderer2 != null)
				{
					renderer2.enabled = visible;
				}
			}
			foreach (SpriteRenderer renderer in backgroundRenderers)
			{
				if (renderer != null)
				{
					renderer.enabled = visible;
				}
			}
			if (!visible && !isPlaying && dashRoot != null)
			{
				dashRoot.gameObject.SetActive(false);
			}
		}

		private void StartAnimation()
		{
			StopAnimation();
			if (guidanceSteps != null && currentStepIndex < guidanceSteps.Length)
			{
				UpdateShapeFromSlot();
				animationCoroutine = StartCoroutine(AnimationLoop());
			}
		}

		private void StopAnimation()
		{
			if (animationCoroutine != null)
			{
				StopCoroutine(animationCoroutine);
				animationCoroutine = null;
			}
		}

		private IEnumerator AnimationLoop()
		{
			while (isPlaying && !isHidden)
			{
				GuidanceStep step = guidanceSteps[currentStepIndex];
				Vector3 startPos = step.GetStartPosition();
				Vector3 endPos = step.GetEndPosition();
				UpdatePositions(startPos);
				yield return new WaitForSeconds(pauseAtStart);
				if (!isPlaying || isHidden)
				{
					break;
				}
				float elapsed = 0f;
				while (elapsed < moveDuration)
				{
					if (!isPlaying || isHidden)
					{
						yield break;
					}
					float t = moveCurve.Evaluate(elapsed / moveDuration);
					Vector3 currentPos = Vector3.Lerp(startPos, endPos, t);
					UpdatePositions(currentPos);
					elapsed += Time.deltaTime;
					yield return null;
				}
				UpdatePositions(endPos);
				if (showPreviewEffectAtEnd && eventBus != null && currentShapeData != null && SceneInitializer.Instance != null)
				{
					List<GridView> gridViews = SceneInitializer.Instance.GridViews;
					GridView targetGridView = null;
					Chessboard targetChessboard = null;
					Vector2Int endGridPos = Vector2Int.zero;
					foreach (GridView gv in gridViews)
					{
						if (gv?.Chessboard != null)
						{
							Vector2Int gridPos = gv.WorldToGridPosition(endPos);
							if (gv.Chessboard.IsValidPosition(gridPos))
							{
								targetGridView = gv;
								targetChessboard = gv.Chessboard;
								endGridPos = gridPos;
								break;
							}
						}
					}
					if (targetChessboard != null && targetGridView != null)
					{
						bool isValid = targetChessboard.CanPlaceShape(currentShapeData, endGridPos);
						lastPreviewGridView = targetGridView;
						lastPreviewChessboard = targetChessboard;
						Vector2Int[] offsets = currentShapeData.GetRotatedOffsets();
						Block[] blocks = currentShapeData.Blocks;
						BlockTypeData targetBlockType = null;
						if (SceneInitializer.Instance.ThemeManager != null && SceneInitializer.Instance.ThemeManager.CurrentTheme != null)
						{
							ThemeConfigEntry theme = SceneInitializer.Instance.ThemeManager.CurrentTheme;
							if (!string.IsNullOrEmpty(theme.BlockTypeId) && SceneInitializer.Instance.LevelConfig != null && SceneInitializer.Instance.LevelConfig.BlockTypeCollection != null)
							{
								targetBlockType = SceneInitializer.Instance.LevelConfig.BlockTypeCollection.GetType(theme.BlockTypeId);
							}
						}
						for (int i = 0; i < offsets.Length; i++)
						{
							Vector2Int cellPos = endGridPos + offsets[i];
							if (targetGridView.IsValidCellPosition(cellPos))
							{
								CellView cellView = targetGridView.GetCellView(cellPos);
								if (cellView != null && i < blocks.Length && blocks[i].Type != null && !targetChessboard.HasBlockAt(cellPos))
								{
									cellView.ShowPreview((targetBlockType != null) ? targetBlockType : blocks[i].Type);
								}
							}
						}
						List<int> previewRows = new List<int>();
						List<int> previewColumns = new List<int>();
						int width = targetChessboard.Config.Width;
						int height = targetChessboard.Config.Height;
						Dictionary<int, int> rowAdditions = new Dictionary<int, int>();
						Dictionary<int, int> colAdditions = new Dictionary<int, int>();
						Vector2Int[] array = offsets;
						foreach (Vector2Int offset in array)
						{
							Vector2Int cellPos2 = endGridPos + offset;
							if (targetChessboard.IsValidPosition(cellPos2) && !targetChessboard.HasBlockAt(cellPos2))
							{
								if (!rowAdditions.ContainsKey(cellPos2.y))
								{
									rowAdditions[cellPos2.y] = 0;
								}
								rowAdditions[cellPos2.y]++;
								if (!colAdditions.ContainsKey(cellPos2.x))
								{
									colAdditions[cellPos2.x] = 0;
								}
								colAdditions[cellPos2.x]++;
							}
						}
						foreach (KeyValuePair<int, int> kvp2 in rowAdditions)
						{
							if (targetChessboard.GetRowBlockCount(kvp2.Key) + kvp2.Value >= width)
							{
								previewRows.Add(kvp2.Key);
							}
						}
						foreach (KeyValuePair<int, int> kvp in colAdditions)
						{
							if (targetChessboard.GetColumnBlockCount(kvp.Key) + kvp.Value >= height)
							{
								previewColumns.Add(kvp.Key);
							}
						}
						Block[] previewBlocks = new Block[blocks.Length];
						for (int j = 0; j < blocks.Length; j++)
						{
							previewBlocks[j] = blocks[j];
							if (targetBlockType != null)
							{
								previewBlocks[j].Type = targetBlockType;
							}
						}
						Shape previewShape = new Shape(previewBlocks, offsets);
						eventBus.Publish(new ShapeDragPreviewEvent(previewShape, targetChessboard, endGridPos, isValid));
						if (isValid)
						{
							eventBus.Publish(new LineClearPreviewEvent(previewRows, previewColumns, targetChessboard, previewShape));
						}
					}
				}
				yield return new WaitForSeconds(pauseAtEnd);
				if (showPreviewEffectAtEnd)
				{
					ClearPreviewEffects();
				}
			}
		}

		private void UpdatePositions(Vector3 position)
		{
			UpdateShapePositions(position);
			if (handRenderer != null)
			{
				handRenderer.transform.position = position + handOffset;
			}
		}

		private void BuildOutlineSegments(GridView targetView, List<Vector2Int> cells)
		{
			outlineSegments.Clear();
			segmentCumulativeLengths.Clear();
			totalSegmentLength = 0f;
			if (targetView == null || cells == null || cells.Count == 0)
			{
				return;
			}
			float halfCell = targetView.CellSize * 0.5f + framePadding;
			HashSet<Vector2Int> occupied = new HashSet<Vector2Int>(cells);
			for (int j = 0; j < cells.Count; j++)
			{
				Vector2Int cell = cells[j];
				Vector3 localCenter = targetView.GetCellWorldPosition(cell);
				Vector3 c = targetView.transform.TransformPoint(localCenter);
				Vector3 bl = new Vector3(c.x - halfCell, c.y - halfCell, -0.4f);
				Vector3 br = new Vector3(c.x + halfCell, c.y - halfCell, -0.4f);
				Vector3 tr = new Vector3(c.x + halfCell, c.y + halfCell, -0.4f);
				Vector3 tl = new Vector3(c.x - halfCell, c.y + halfCell, -0.4f);
				if (!occupied.Contains(cell + Vector2Int.up))
				{
					outlineSegments.Add((tl, tr));
				}
				if (!occupied.Contains(cell + Vector2Int.right))
				{
					outlineSegments.Add((tr, br));
				}
				if (!occupied.Contains(cell + Vector2Int.down))
				{
					outlineSegments.Add((br, bl));
				}
				if (!occupied.Contains(cell + Vector2Int.left))
				{
					outlineSegments.Add((bl, tl));
				}
			}
			OrderConnectedSegments(outlineSegments);
			float cumulative = 0f;
			for (int i = 0; i < outlineSegments.Count; i++)
			{
				cumulative += Vector3.Distance(outlineSegments[i].start, outlineSegments[i].end);
				segmentCumulativeLengths.Add(cumulative);
			}
			totalSegmentLength = cumulative;
			if (totalSegmentLength > Mathf.Epsilon)
			{
				dashRoot.gameObject.SetActive(true);
				RefreshDashRenderers();
			}
		}

		private static void OrderConnectedSegments(List<(Vector3 start, Vector3 end)> segments)
		{
			if (segments == null || segments.Count <= 1)
			{
				return;
			}
			List<(Vector3, Vector3)> ordered = new List<(Vector3, Vector3)>(segments.Count);
			bool[] used = new bool[segments.Count];
			int remaining = segments.Count;
			while (remaining > 0)
			{
				int idx = -1;
				for (int j = 0; j < segments.Count; j++)
				{
					if (!used[j])
					{
						idx = j;
						break;
					}
				}
				if (idx < 0)
				{
					break;
				}
				used[idx] = true;
				remaining--;
				ordered.Add(segments[idx]);
				Vector3 tail = segments[idx].end;
				bool linked = true;
				while (linked)
				{
					linked = false;
					for (int i = 0; i < segments.Count; i++)
					{
						if (!used[i] && ApproximatelyPoint(segments[i].start, tail))
						{
							used[i] = true;
							remaining--;
							ordered.Add(segments[i]);
							tail = segments[i].end;
							linked = true;
							break;
						}
					}
				}
			}
			segments.Clear();
			segments.AddRange(ordered);
		}

		private static bool ApproximatelyPoint(Vector3 a, Vector3 b)
		{
			return Mathf.Abs(a.x - b.x) < 0.0001f && Mathf.Abs(a.y - b.y) < 0.0001f;
		}

		private void AnimateDashedOutline()
		{
			if (!(dashRoot == null) && dashRoot.gameObject.activeSelf && !(totalSegmentLength <= Mathf.Epsilon) && !Mathf.Approximately(flowSpeed, 0f))
			{
				flowOffset = Mathf.Repeat(flowOffset + flowSpeed * Time.deltaTime, totalSegmentLength);
				RefreshDashRenderers();
			}
		}

		private void RefreshDashRenderers()
		{
			if (totalSegmentLength <= Mathf.Epsilon)
			{
				return;
			}
			float dl = Mathf.Max(0.01f, dashLength);
			float dg = Mathf.Max(0.005f, dashGap);
			float dt = Mathf.Max(0.003f, dashThickness);
			float period = dl + dg;
			int dashCount = Mathf.Max(1, Mathf.CeilToInt(totalSegmentLength / period) + 2);
			EnsureDashRendererCount(dashCount);
			for (int j = 0; j < dashCount; j++)
			{
				float midDistance = Mathf.Repeat((float)j * period + flowOffset, totalSegmentLength);
				SamplePointAndDirection(midDistance, out var position, out var direction, out var segLen, out var localDist);
				float targetLength = (((j & 1) == 1) ? (dl * Mathf.Max(1f, innerDashLengthMultiplier)) : dl);
				float halfAvailable = Mathf.Min(localDist, segLen - localDist);
				float clippedLength = Mathf.Min(targetLength, Mathf.Max(0f, halfAvailable * 2f));
				if (clippedLength <= 0.002f)
				{
					dashRenderers[j].enabled = false;
					continue;
				}
				SpriteRenderer renderer = dashRenderers[j];
				renderer.enabled = true;
				renderer.color = (((j & 1) == 0) ? Color.black : Color.white);
				renderer.transform.position = position;
				float angle = Mathf.Atan2(direction.y, direction.x) * 57.29578f;
				renderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
				renderer.transform.localScale = new Vector3(clippedLength, dt, 1f);
			}
			for (int i = dashCount; i < dashRenderers.Count; i++)
			{
				dashRenderers[i].enabled = false;
			}
		}

		private void EnsureDashRendererCount(int targetCount)
		{
			while (dashRenderers.Count < targetCount)
			{
				GameObject edgeObj = new GameObject($"Dash_{dashRenderers.Count}");
				edgeObj.transform.SetParent(dashRoot, false);
				SpriteRenderer sr = edgeObj.AddComponent<SpriteRenderer>();
				sr.sprite = SpriteUtils.GetSquareSprite();
				sr.sortingOrder = Mathf.Max(frameSortingOrder, 1105);
				sr.color = (((dashRenderers.Count & 1) == 0) ? Color.black : Color.white);
				sr.enabled = false;
				dashRenderers.Add(sr);
			}
		}

		private void SamplePointAndDirection(float distance, out Vector3 point, out Vector3 direction, out float segmentLength, out float localDistance)
		{
			point = Vector3.zero;
			direction = Vector3.right;
			segmentLength = 0f;
			localDistance = 0f;
			if (outlineSegments.Count == 0)
			{
				return;
			}
			float d = Mathf.Clamp(distance, 0f, totalSegmentLength);
			for (int i = 0; i < segmentCumulativeLengths.Count; i++)
			{
				float segEnd = segmentCumulativeLengths[i];
				if (!(d > segEnd))
				{
					float segStart = ((i == 0) ? 0f : segmentCumulativeLengths[i - 1]);
					float segLen = Mathf.Max(0.0001f, segEnd - segStart);
					float t = Mathf.Clamp01((d - segStart) / segLen);
					(Vector3, Vector3) seg = outlineSegments[i];
					Vector3 a = seg.Item1;
					Vector3 b = seg.Item2;
					point = Vector3.Lerp(a, b, t);
					direction = (b - a).normalized;
					segmentLength = segLen;
					localDistance = d - segStart;
					return;
				}
			}
			(Vector3, Vector3) last = outlineSegments[outlineSegments.Count - 1];
			point = last.Item2;
			direction = (last.Item2 - last.Item1).normalized;
			segmentLength = Vector3.Distance(last.Item1, last.Item2);
			localDistance = segmentLength;
		}

		private IEnumerator ReappearAfterDelay(float delay)
		{
			yield return new WaitForSeconds(delay);
			if (isPlaying)
			{
				isHidden = false;
				SetVisible(true);
				StartAnimation();
			}
			reappearCoroutine = null;
		}

		private void OnShapePickedUp(ShapePickedUpEvent evt)
		{
			Hide();
			ShowAfterDelay();
		}

		private void OnShapePlaced(ShapePlacedEvent evt)
		{
			if (reappearCoroutine != null)
			{
				StopCoroutine(reappearCoroutine);
				reappearCoroutine = null;
			}
			currentPlacedSteps++;
			NextStep();
			ShowAfterDelay();
		}
	}
}
