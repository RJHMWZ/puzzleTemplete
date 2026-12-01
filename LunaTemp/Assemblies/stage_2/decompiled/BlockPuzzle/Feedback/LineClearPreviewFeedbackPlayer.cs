using System;
using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Core;
using BlockPuzzle.Systems;
using BlockPuzzle.Views;
using MechanicPuzzle.Preview;
using Spine.Unity;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class LineClearPreviewFeedbackPlayer : FeedbackPlayer
	{
		private sealed class PrefabIdentifier : MonoBehaviour
		{
			public GameObject OriginalPrefab;
		}

		[Header("特效配置")]
		[SerializeField]
		private GameObject effectPrefab;

		[SerializeField]
		private GameObject singleLineEffectPrefab;

		[SerializeField]
		private GameObject multiLineEffectPrefab;

		[SerializeField]
		private GameObject lineClear2EffectPrefab;

		[SerializeField]
		private Vector3 offset = Vector3.zero;

		[SerializeField]
		private Vector3 lineClear2Offset = Vector3.zero;

		[Header("缩放配置")]
		[SerializeField]
		private bool scaleWithCell = true;

		[SerializeField]
		private float baseScale = 1f;

		[SerializeField]
		private float baseScaleX = 1f;

		[SerializeField]
		private float baseScaleY = 1f;

		[SerializeField]
		private float baseCellSize = 50f;

		[SerializeField]
		private Vector3 lineClear2ScaleMultiplier = Vector3.one;

		[SerializeField]
		private int baseLineCellCount = 8;

		[SerializeField]
		private bool stretchToLineLength = true;

		[Range(0f, 1f)]
		[Tooltip("How much of CellSpacing is added to the preview length. Use this to fine-tune prefabs that already include edge padding.")]
		[SerializeField]
		private float spacingLengthWeight = 0.5f;

		[Header("棋盘边界适配")]
		[Tooltip("将客户端 Spine 预览框按当前棋盘的实际格子范围适配，避免固定倍率导致边界越界。")]
		[SerializeField]
		private bool fitSpinePreviewToGrid = true;

		[Tooltip("在线长方向额外保留的客户端边缘余量（以格子为单位），宽度不受影响。")]
		[SerializeField]
		private float lineLengthPaddingCells = 1f;

		[Header("同步配置")]
		[SerializeField]
		[Tooltip("是否在预览效果中将整行/整列的方块统一变更为与当前拖拽方块相同的类型")]
		private bool syncBlockType = false;

		[SerializeField]
		[Tooltip("是否启用预览特效的颜色同步逻辑，使特效颜色自动变更为与拖拽方块类型对应的颜色")]
		private bool syncEffectColor = false;

		private List<GameObject> activeEffects = new List<GameObject>();

		private Queue<GameObject> effectPool = new Queue<GameObject>();

		private Dictionary<GameObject, Queue<GameObject>> effectPools = new Dictionary<GameObject, Queue<GameObject>>();

		private List<int> lastPreviewRows = new List<int>();

		private List<int> lastPreviewColumns = new List<int>();

		private GridView lastGridView;

		private BlockTypeData lastPreviewBlockType;

		private Color lastPreviewColor;

		private HashSet<CellView> modifiedCellViews = new HashSet<CellView>();

		private MaterialPropertyBlock effectPropertyBlock;

		private bool resourceFallbackAttempted;

		private Shape currentPreviewShape;

		private Vector2Int currentPreviewOrigin;

		private bool hasPreviewOrigin;

		private static readonly string[][] SyncNormalPaletteTypeIds = new string[7][]
		{
			new string[3] { "Yellow", "yellow", "huang" },
			new string[3] { "Green", "green", "lv" },
			new string[6] { "Purple", "Purpel", "purple", "purpel", "zi", "pur" },
			new string[5] { "Skyblue", "Cyan", "skyblue", "cyan", "qing" },
			new string[3] { "Blue", "blue", "lan" },
			new string[3] { "Orange", "orange", "cheng" },
			new string[3] { "Red", "red", "hong" }
		};

		public override void Play(FeedbackContext context)
		{
			if (context == null || context.GridView == null || !HasAnyEffectPrefab())
			{
				return;
			}
			List<int> previewRows = context.PreviewRows ?? new List<int>();
			List<int> previewColumns = context.PreviewColumns ?? new List<int>();
			Shape currentShape = ResolveCurrentShape(context.Shape);
			BlockTypeData currentBlockType = GetMainBlockType(currentShape);
			currentPreviewShape = currentShape;
			hasPreviewOrigin = context.GridView.Chessboard != null && context.GridView.Chessboard.IsValidPosition(context.GridPosition);
			if (hasPreviewOrigin)
			{
				currentPreviewOrigin = context.GridPosition;
			}
			if (IsSamePreview(previewRows, previewColumns, context.GridView, currentBlockType))
			{
				return;
			}
			ClearPreview();
			lastPreviewRows.Clear();
			lastPreviewRows.AddRange(previewRows);
			lastPreviewColumns.Clear();
			lastPreviewColumns.AddRange(previewColumns);
			lastGridView = context.GridView;
			lastPreviewBlockType = currentBlockType;
			lastPreviewColor = ((currentBlockType != null) ? GetSyncEffectColor(currentBlockType) : default(Color));
			if (previewRows.Count == 0 && previewColumns.Count == 0)
			{
				return;
			}
			if (syncBlockType && currentBlockType != null)
			{
				SyncPreviewBlocks(context.GridView, previewRows, previewColumns, currentBlockType);
			}
			int previewLineCount = previewRows.Count + previewColumns.Count;
			bool useLineClear2 = ShouldUseLineClear2Preview(context.GridView, previewRows, previewColumns);
			bool shouldLogPreview = Debug.isDebugBuild;
			if (true)
			{
				GameObject selectedPrefab = (useLineClear2 ? lineClear2EffectPrefab : GetEffectPrefabByLineCount(previewLineCount));
				string selectedPrefabName = ((selectedPrefab != null) ? selectedPrefab.name : "<null>");
				Debug.Log($"[LineClearPreview] rows={previewRows.Count} columns={previewColumns.Count} " + $"lineCount={previewLineCount} useLineClear2={useLineClear2} " + "prefab=" + selectedPrefabName + " skin=" + GetPreviewSkinName(previewLineCount));
			}
			foreach (int row in previewRows)
			{
				SpawnRowEffect(context.GridView, row, context, previewLineCount, useLineClear2);
			}
			foreach (int col in previewColumns)
			{
				SpawnColumnEffect(context.GridView, col, context, previewLineCount, useLineClear2);
			}
		}

		private bool IsSamePreview(List<int> rows, List<int> columns, GridView gridView, BlockTypeData blockType)
		{
			if (gridView != lastGridView)
			{
				return false;
			}
			if ((syncBlockType || syncEffectColor) && blockType != lastPreviewBlockType)
			{
				return false;
			}
			if (syncEffectColor && blockType != null && GetSyncEffectColor(blockType) != lastPreviewColor)
			{
				return false;
			}
			if (rows.Count != lastPreviewRows.Count)
			{
				return false;
			}
			if (columns.Count != lastPreviewColumns.Count)
			{
				return false;
			}
			for (int i = 0; i < rows.Count; i++)
			{
				if (rows[i] != lastPreviewRows[i])
				{
					return false;
				}
			}
			for (int j = 0; j < columns.Count; j++)
			{
				if (columns[j] != lastPreviewColumns[j])
				{
					return false;
				}
			}
			return true;
		}

		private static BlockTypeData GetMainBlockType(Shape shape)
		{
			return (shape != null && shape.Blocks != null && shape.Blocks.Length != 0) ? shape.Blocks[0].Type : null;
		}

		private static Shape ResolveCurrentShape(Shape shape)
		{
			if (shape != null)
			{
				return shape;
			}
			BoardInteractionController interactionController = SceneInitializer.Instance?.GetComponent<BoardInteractionController>();
			return (interactionController != null) ? interactionController.CurrentShape : null;
		}

		private void SyncPreviewBlocks(GridView gridView, List<int> rows, List<int> columns, BlockTypeData blockType)
		{
			if (gridView?.Chessboard?.Config == null || blockType == null)
			{
				return;
			}
			int width = gridView.Chessboard.Config.Width;
			int height = gridView.Chessboard.Config.Height;
			HashSet<Vector2Int> positionsToSync = new HashSet<Vector2Int>();
			foreach (int row in rows)
			{
				for (int col2 = 0; col2 < width; col2++)
				{
					positionsToSync.Add(new Vector2Int(col2, row));
				}
			}
			foreach (int col in columns)
			{
				for (int row2 = 0; row2 < height; row2++)
				{
					positionsToSync.Add(new Vector2Int(col, row2));
				}
			}
			foreach (Vector2Int pos in positionsToSync)
			{
				if (!gridView.Chessboard.HasBlockAt(pos))
				{
					continue;
				}
				CellView cellView = gridView.GetCellView(pos);
				if (!(cellView != null))
				{
					continue;
				}
				SpriteRenderer blockRenderer = cellView.GetBlockRenderer();
				if (!(blockRenderer != null))
				{
					continue;
				}
				if (blockType.Sprite != null)
				{
					blockRenderer.sprite = blockType.Sprite;
					cellView.ApplyBlockRendererScale(blockRenderer, blockType.Sprite);
					blockRenderer.color = Color.white;
					if (blockRenderer.sharedMaterial != null && blockRenderer.sharedMaterial.HasProperty("_WhiteAmount"))
					{
						if (effectPropertyBlock == null)
						{
							effectPropertyBlock = new MaterialPropertyBlock();
						}
						blockRenderer.GetPropertyBlock(effectPropertyBlock);
						if (blockType.Sprite != null && blockType.Sprite.texture != null)
						{
							effectPropertyBlock.SetTexture("_MainTex", blockType.Sprite.texture);
						}
						blockRenderer.SetPropertyBlock(effectPropertyBlock);
					}
				}
				else
				{
					Sprite squareSprite = (blockRenderer.sprite = SpriteUtils.GetSquareSprite());
					cellView.ApplyBlockRendererScale(blockRenderer, squareSprite);
					blockRenderer.color = blockType.Color;
					if (blockRenderer.sharedMaterial != null && blockRenderer.sharedMaterial.HasProperty("_WhiteAmount"))
					{
						if (effectPropertyBlock == null)
						{
							effectPropertyBlock = new MaterialPropertyBlock();
						}
						blockRenderer.GetPropertyBlock(effectPropertyBlock);
						if (squareSprite != null && squareSprite.texture != null)
						{
							effectPropertyBlock.SetTexture("_MainTex", squareSprite.texture);
						}
						blockRenderer.SetPropertyBlock(effectPropertyBlock);
					}
				}
				Transform bgTransform = cellView.transform.Find("BlockBackground");
				if (bgTransform != null)
				{
					SpriteRenderer bgRenderer = bgTransform.GetComponent<SpriteRenderer>();
					if (bgRenderer != null)
					{
						if (blockType.HasBackground)
						{
							bgRenderer.sprite = blockType.BackgroundSprite;
							cellView.ApplyBlockRendererScale(bgRenderer, blockType.BackgroundSprite);
							bgRenderer.color = Color.white;
							bgRenderer.enabled = true;
						}
						else
						{
							bgRenderer.enabled = false;
						}
					}
				}
				modifiedCellViews.Add(cellView);
			}
		}

		private void SpawnRowEffect(GridView gridView, int row, FeedbackContext context, int previewLineCount, bool useLineClear2)
		{
			if (!(gridView?.Chessboard?.Config == null))
			{
				if (useLineClear2 && lineClear2EffectPrefab != null)
				{
					SpawnEffect(GetRowCenterWorldPosition(gridView, row) + offset + lineClear2Offset, Quaternion.identity, lineClear2EffectPrefab, context, "stand1", true);
					return;
				}
				GridConfig boardConfig = gridView.Chessboard.Config;
				float cellSize = gridView.CellSize;
				float spacing = gridView.CellSpacing;
				float step = cellSize + spacing;
				int width = boardConfig.Width;
				float offsetY = (float)(boardConfig.Height - 1) * step / 2f;
				float centerX = 0f;
				float centerY = (float)row * step - offsetY;
				Vector3 localPos = new Vector3(centerX, centerY, 0f);
				Vector3 worldPos = gridView.transform.TransformPoint(localPos) + offset;
				SpawnEffect(worldPos, GetLineEffectRotation(false), GetEffectPrefabByLineCount(previewLineCount), context, null, false, width, GetPreviewSkinName(previewLineCount));
			}
		}

		private void SpawnColumnEffect(GridView gridView, int col, FeedbackContext context, int previewLineCount, bool useLineClear2)
		{
			if (!(gridView?.Chessboard?.Config == null))
			{
				if (useLineClear2 && lineClear2EffectPrefab != null)
				{
					SpawnEffect(GetColumnCenterWorldPosition(gridView, col) + offset + lineClear2Offset, Quaternion.identity, lineClear2EffectPrefab, context, "stand2", true);
					return;
				}
				GridConfig boardConfig = gridView.Chessboard.Config;
				float cellSize = gridView.CellSize;
				float spacing = gridView.CellSpacing;
				float step = cellSize + spacing;
				int height = boardConfig.Height;
				float offsetX = (float)(boardConfig.Width - 1) * step / 2f;
				float centerX = (float)col * step - offsetX;
				float centerY = 0f;
				Vector3 localPos = new Vector3(centerX, centerY, 0f);
				Vector3 worldPos = gridView.transform.TransformPoint(localPos) + offset;
				SpawnEffect(worldPos, GetLineEffectRotation(true), GetEffectPrefabByLineCount(previewLineCount), context, null, false, height, GetPreviewSkinName(previewLineCount), true);
			}
		}

		private void SpawnEffect(Vector3 position, Quaternion rotation, GameObject prefab, FeedbackContext context, string animationName, bool isLineClear2, int lineCellCount = 0, string previewSkinName = null, bool isVerticalLine = false)
		{
			if (prefab == null)
			{
				return;
			}
			GameObject effectObj = GetFromPool(prefab);
			if (effectObj == null)
			{
				return;
			}
			effectObj.transform.SetParent(base.transform, true);
			effectObj.transform.position = position;
			effectObj.transform.rotation = rotation;
			effectObj.transform.localScale = GetEffectScale(context, isLineClear2, lineCellCount);
			GameplaySortingOrders.ApplyToHierarchy(effectObj, 340);
			effectObj.SetActive(true);
			PrepareSpinePreview(effectObj, animationName, previewSkinName);
			bool hasSpineLinePrefabs = singleLineEffectPrefab != null || multiLineEffectPrefab != null;
			if (fitSpinePreviewToGrid && hasSpineLinePrefabs && !isLineClear2 && lineCellCount > 0)
			{
				FitSpinePreviewToGrid(effectObj, context?.GridView, lineCellCount, isVerticalLine);
				StartCoroutine(FitSpinePreviewNextFrame(effectObj, context?.GridView, lineCellCount, isVerticalLine));
			}
			GameplaySortingOrders.ApplyToHierarchy(effectObj, 340);
			StartCoroutine(ReapplyPreviewSortingNextFrame(effectObj));
			Shape currentShape = ResolveCurrentShape(context?.Shape);
			if (syncEffectColor && currentShape != null && currentShape.Blocks != null && currentShape.Blocks.Length != 0)
			{
				BlockTypeData blockType = currentShape.Blocks[0].Type;
				if (blockType != null)
				{
					Color targetColor = GetSyncEffectColor(blockType);
					if (effectPropertyBlock == null)
					{
						effectPropertyBlock = new MaterialPropertyBlock();
					}
					SpriteRenderer[] renderers = effectObj.GetComponentsInChildren<SpriteRenderer>(true);
					SpriteRenderer[] array = renderers;
					foreach (SpriteRenderer renderer in array)
					{
						if (renderer == null)
						{
							continue;
						}
						renderer.GetPropertyBlock(effectPropertyBlock);
						Material[] sharedMaterials = renderer.sharedMaterials;
						foreach (Material mat in sharedMaterials)
						{
							if (mat != null && mat.shader != null)
							{
								effectPropertyBlock.SetColor("_Color", Color.white);
								effectPropertyBlock.SetColor("_TintColor", targetColor);
								effectPropertyBlock.SetColor("_BaseColor", targetColor);
								effectPropertyBlock.SetColor("_HighlightColor", targetColor);
								effectPropertyBlock.SetColor("_EmissionColor", targetColor);
								renderer.color = targetColor;
							}
						}
						renderer.SetPropertyBlock(effectPropertyBlock);
					}
					ApplyEffectColor(effectObj, targetColor);
				}
			}
			ParticleSystem[] pss = effectObj.GetComponentsInChildren<ParticleSystem>();
			ParticleSystem[] array2 = pss;
			foreach (ParticleSystem ps in array2)
			{
				ps.Clear();
				ps.Play();
			}
			activeEffects.Add(effectObj);
		}

		private Vector3 GetRowCenterWorldPosition(GridView gridView, int row)
		{
			int width = gridView.Chessboard.Config.Width;
			Vector3 left = gridView.GetCellWorldPosition(new Vector2Int(0, row));
			Vector3 right = gridView.GetCellWorldPosition(new Vector2Int(width - 1, row));
			return gridView.transform.TransformPoint((left + right) * 0.5f);
		}

		private Vector3 GetColumnCenterWorldPosition(GridView gridView, int column)
		{
			int height = gridView.Chessboard.Config.Height;
			Vector3 bottom = gridView.GetCellWorldPosition(new Vector2Int(column, 0));
			Vector3 top = gridView.GetCellWorldPosition(new Vector2Int(column, height - 1));
			return gridView.transform.TransformPoint((bottom + top) * 0.5f);
		}

		private bool HasAnyEffectPrefab()
		{
			return effectPrefab != null || singleLineEffectPrefab != null || multiLineEffectPrefab != null || lineClear2EffectPrefab != null || ResolveEffectPrefab() != null;
		}

		private GameObject GetEffectPrefabByLineCount(int previewLineCount)
		{
			GameObject single = ((singleLineEffectPrefab != null) ? singleLineEffectPrefab : ResolveEffectPrefab());
			GameObject multi = ((multiLineEffectPrefab != null) ? multiLineEffectPrefab : single);
			return (previewLineCount <= 1) ? single : multi;
		}

		private Quaternion GetLineEffectRotation(bool isVerticalLine)
		{
			bool authoredVertically = singleLineEffectPrefab == null && multiLineEffectPrefab == null;
			return Quaternion.Euler(0f, 0f, (authoredVertically == isVerticalLine) ? 0f : 90f);
		}

		private static string GetPreviewSkinName(int previewLineCount)
		{
			return (previewLineCount <= 1) ? "danxiao" : "duoxiao";
		}

		private void FitSpinePreviewToGrid(GameObject effectObj, GridView gridView, int lineCellCount, bool isVerticalLine)
		{
			if (!(effectObj == null) && !(gridView?.Chessboard?.Config == null) && lineCellCount > 0 && TryGetPreviewWorldBounds(effectObj, out var renderedBounds))
			{
				bool vertical = isVerticalLine;
				Vector2Int firstCell = Vector2Int.zero;
				Vector2Int lastCell = (vertical ? new Vector2Int(0, lineCellCount - 1) : new Vector2Int(lineCellCount - 1, 0));
				Vector3 firstWorld = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(firstCell));
				Vector3 lastWorld = gridView.transform.TransformPoint(gridView.GetCellWorldPosition(lastCell));
				float centerDistance = Vector3.Distance(firstWorld, lastWorld);
				float cellSize = Mathf.Max(0.0001f, gridView.CellSize);
				Vector3 lengthCellVector = gridView.transform.TransformVector(vertical ? new Vector3(0f, cellSize, 0f) : new Vector3(cellSize, 0f, 0f));
				float targetLength = centerDistance + lengthCellVector.magnitude + Mathf.Max(0f, lineLengthPaddingCells) * lengthCellVector.magnitude;
				float currentLength = (vertical ? renderedBounds.size.y : renderedBounds.size.x);
				if (!(currentLength <= Mathf.Epsilon) && !(targetLength <= Mathf.Epsilon))
				{
					float lengthScale = targetLength / currentLength;
					Vector3 currentScale = effectObj.transform.localScale;
					effectObj.transform.localScale = new Vector3(currentScale.x * lengthScale, currentScale.y * lengthScale, currentScale.z);
					Debug.Log("[LineClearPreview] fit=" + (isVerticalLine ? "column" : "row") + " " + $"cells={lineCellCount} rendered={renderedBounds.size} " + $"targetLength={targetLength:F4} ratio={lengthScale:F4} " + $"scale={effectObj.transform.localScale}");
				}
			}
		}

		private static bool TryGetPreviewWorldBounds(GameObject effectObj, out Bounds bounds)
		{
			bounds = default(Bounds);
			if (effectObj == null)
			{
				return false;
			}
			bool hasBounds = false;
			Renderer[] renderers = effectObj.GetComponentsInChildren<Renderer>(true);
			Renderer[] array = renderers;
			foreach (Renderer renderer in array)
			{
				if (renderer == null || renderer is ParticleSystemRenderer)
				{
					continue;
				}
				Bounds rendererBounds = renderer.bounds;
				if (!(rendererBounds.size.sqrMagnitude <= Mathf.Epsilon))
				{
					if (!hasBounds)
					{
						bounds = rendererBounds;
						hasBounds = true;
					}
					else
					{
						bounds.Encapsulate(rendererBounds);
					}
				}
			}
			return hasBounds;
		}

		private IEnumerator FitSpinePreviewNextFrame(GameObject effectObj, GridView gridView, int lineCellCount, bool isVerticalLine)
		{
			yield return null;
			if (fitSpinePreviewToGrid && effectObj != null && effectObj.activeInHierarchy)
			{
				FitSpinePreviewToGrid(effectObj, gridView, lineCellCount, isVerticalLine);
			}
		}

		private bool ShouldUseLineClear2Preview(GridView gridView, List<int> rows, List<int> columns)
		{
			if (lineClear2EffectPrefab == null || gridView?.Chessboard == null)
			{
				return false;
			}
			CollectionTracker tracker = SceneInitializer.Instance?.Session?.CollectionTracker;
			if (tracker == null || tracker.IsAllCompleted())
			{
				return false;
			}
			Dictionary<string, int> collectedCounts = CountPreviewCollectedTargets(gridView, rows, columns);
			if (collectedCounts.Count == 0)
			{
				return false;
			}
			foreach (var progress in tracker.GetAllProgress())
			{
				int count;
				int collectedCount = (collectedCounts.TryGetValue(progress.typeId, out count) ? count : 0);
				if (progress.current + collectedCount < progress.required)
				{
					return false;
				}
			}
			return tracker.GoalCount > 0;
		}

		private Dictionary<string, int> CountPreviewCollectedTargets(GridView gridView, List<int> rows, List<int> columns)
		{
			Dictionary<string, int> result = new Dictionary<string, int>();
			HashSet<Vector2Int> countedPositions = new HashSet<Vector2Int>();
			Chessboard chessboard = gridView.Chessboard;
			if (rows != null)
			{
				int width = chessboard.Config.Width;
				foreach (int row in rows)
				{
					for (int x = 0; x < width; x++)
					{
						AddBoardBlockTargetCount(chessboard, new Vector2Int(x, row), countedPositions, result);
					}
				}
			}
			if (columns != null)
			{
				int height = chessboard.Config.Height;
				foreach (int column in columns)
				{
					for (int y = 0; y < height; y++)
					{
						AddBoardBlockTargetCount(chessboard, new Vector2Int(column, y), countedPositions, result);
					}
				}
			}
			if (currentPreviewShape?.Blocks != null && hasPreviewOrigin)
			{
				Vector2Int[] offsets = currentPreviewShape.GetRotatedOffsets();
				int blockCount = Mathf.Min(offsets.Length, currentPreviewShape.Blocks.Length);
				for (int i = 0; i < blockCount; i++)
				{
					Block block = currentPreviewShape.Blocks[i];
					if (!block.IsValid || block.Type == null)
					{
						continue;
					}
					Vector2Int position = currentPreviewOrigin + offsets[i];
					bool clearsRow = rows?.Contains(position.y) ?? false;
					bool clearsColumn = columns?.Contains(position.x) ?? false;
					if (chessboard.IsValidPosition(position) && (clearsRow || clearsColumn) && countedPositions.Add(position))
					{
						string typeId = block.Type.TypeId;
						if (!string.IsNullOrEmpty(typeId))
						{
							result.TryGetValue(typeId, out var current);
							result[typeId] = current + 1;
						}
					}
				}
			}
			return result;
		}

		private void AddBoardBlockTargetCount(Chessboard chessboard, Vector2Int position, HashSet<Vector2Int> countedPositions, Dictionary<string, int> counts)
		{
			if (!chessboard.IsValidPosition(position) || !countedPositions.Add(position))
			{
				return;
			}
			Cell cell = chessboard.GetCell(position);
			if (cell != null && cell.CurrentBlock.HasValue && cell.CurrentBlock.Value.IsValid && cell.CurrentBlock.Value.Type != null)
			{
				string typeId = cell.CurrentBlock.Value.Type.TypeId;
				if (!string.IsNullOrEmpty(typeId))
				{
					counts.TryGetValue(typeId, out var current);
					counts[typeId] = current + 1;
				}
			}
		}

		private IEnumerator ReapplyPreviewSortingNextFrame(GameObject effectObj)
		{
			yield return null;
			if (effectObj != null && effectObj.activeInHierarchy)
			{
				GameplaySortingOrders.ApplyToHierarchy(effectObj, 340);
			}
		}

		private static void PrepareSpinePreview(GameObject effectObj, string animationName, string previewSkinName)
		{
			if (effectObj == null)
			{
				return;
			}
			SkeletonAnimation skeleton = effectObj.GetComponentInChildren<SkeletonAnimation>(true);
			if (!(skeleton == null))
			{
				MechanicSpinePlayer player = skeleton.GetComponent<MechanicSpinePlayer>();
				if (player == null)
				{
					player = skeleton.gameObject.AddComponent<MechanicSpinePlayer>();
				}
				player.SetSortingOrder(340);
				player.SetLunaBlendModeFallback(true);
				string animation = (string.IsNullOrEmpty(animationName) ? "stand1" : animationName);
				MechanicSpineEffectAdapter oneShot = skeleton.GetComponent<MechanicSpineEffectAdapter>();
				if (oneShot != null)
				{
					oneShot.Play(animation);
				}
				else
				{
					player.Play(animation, true);
				}
				if (string.IsNullOrEmpty(animationName) && !string.IsNullOrEmpty(previewSkinName))
				{
					skeleton.initialSkinName = previewSkinName;
					bool applied = player.SetSkin(previewSkinName);
					string actualSkin = ((skeleton.Skeleton?.Skin != null) ? skeleton.Skeleton.Skin.Name : "<null>");
					Debug.Log($"[LineClearPreview] skin={previewSkinName} applied={applied} actual={actualSkin} prefab={effectObj.name}");
				}
				if (!skeleton.valid)
				{
					skeleton.Initialize(false);
				}
				if (skeleton.valid)
				{
					skeleton.Update(0f);
					skeleton.LateUpdate();
					GameplaySortingOrders.ApplyToHierarchy(effectObj, 340);
				}
			}
		}

		private static void ApplyEffectColor(GameObject effectObj, Color targetColor)
		{
			SpriteRenderer[] renderers = effectObj.GetComponentsInChildren<SpriteRenderer>(true);
			SpriteRenderer[] array = renderers;
			foreach (SpriteRenderer renderer in array)
			{
				if (!(renderer == null))
				{
					renderer.color = targetColor;
				}
			}
		}

		private Color GetSyncEffectColor(BlockTypeData blockType)
		{
			if (blockType == null)
			{
				return Color.white;
			}
			Color displayColor = ExternalBlockTypeResolver.GetDisplayColor(blockType);
			if (!IsUnspecifiedColor(displayColor))
			{
				return displayColor;
			}
			if (TryParseNormalRegistryId(blockType.TypeId, out var variant))
			{
				BlockTypeCollection collection = SceneInitializer.Instance?.LevelConfig?.BlockTypeCollection;
				BlockTypeData configured = FindConfiguredNormalPaletteType(collection, variant);
				if (configured != null && !IsUnspecifiedColor(configured.Color))
				{
					return configured.Color;
				}
			}
			return displayColor;
		}

		private static bool TryParseNormalRegistryId(string typeId, out int variant)
		{
			variant = 0;
			if (string.IsNullOrEmpty(typeId))
			{
				return false;
			}
			string[] parts = typeId.Split('_');
			if (parts.Length == 2 && parts[0] == "1" && int.TryParse(parts[1], out variant))
			{
				return variant >= 1 && variant <= SyncNormalPaletteTypeIds.Length;
			}
			if (typeId.StartsWith("Normal_", StringComparison.OrdinalIgnoreCase))
			{
				string suffix = typeId.Substring("Normal_".Length);
				if (int.TryParse(suffix, out variant))
				{
					return variant >= 1 && variant <= SyncNormalPaletteTypeIds.Length;
				}
			}
			return false;
		}

		private static BlockTypeData FindConfiguredNormalPaletteType(BlockTypeCollection collection, int variant)
		{
			int index = variant - 1;
			if (index < 0 || index >= SyncNormalPaletteTypeIds.Length)
			{
				return null;
			}
			string[] aliases = SyncNormalPaletteTypeIds[index];
			if (collection != null)
			{
				for (int i = 0; i < aliases.Length; i++)
				{
					BlockTypeData type = collection.GetType(aliases[i]);
					if (type != null && !IsUnspecifiedColor(type.Color))
					{
						return type;
					}
				}
			}
			Color fallbackColor = ExternalBlockTypeResolver.GetDisplayColor(new BlockTypeData
			{
				TypeId = aliases[0]
			});
			return IsUnspecifiedColor(fallbackColor) ? null : new BlockTypeData
			{
				TypeId = aliases[0],
				Color = fallbackColor
			};
		}

		private static bool IsUnspecifiedColor(Color color)
		{
			return Mathf.Approximately(color.r, 1f) && Mathf.Approximately(color.g, 1f) && Mathf.Approximately(color.b, 1f) && Mathf.Approximately(color.a, 1f);
		}

		private Vector3 GetEffectScale(FeedbackContext context, bool isLineClear2, int lineCellCount)
		{
			float legacyScale = GetLegacyEffectScale(context);
			if (singleLineEffectPrefab == null && multiLineEffectPrefab == null && !isLineClear2)
			{
				float lengthScale = GetLineLengthScale(context?.GridView, lineCellCount);
				return new Vector3(legacyScale, legacyScale * lengthScale, legacyScale);
			}
			if (!scaleWithCell)
			{
				return isLineClear2 ? Vector3.Scale(new Vector3(baseScaleX, baseScaleY, 1f), lineClear2ScaleMultiplier) : new Vector3(baseScaleX, baseScaleY, 1f);
			}
			float currentCellSize = baseCellSize;
			if (context?.GridView != null)
			{
				currentCellSize = context.GridView.CellSize * 100f;
			}
			float baseCellSizeValue = ((baseCellSize > 0f) ? baseCellSize : 50f);
			float scaleFactor = currentCellSize / baseCellSizeValue;
			Vector3 clientScale = new Vector3(baseScaleX * scaleFactor, baseScaleY * scaleFactor, 1f);
			return isLineClear2 ? Vector3.Scale(clientScale, lineClear2ScaleMultiplier) : clientScale;
		}

		private float GetLegacyEffectScale(FeedbackContext context)
		{
			if (!scaleWithCell)
			{
				return baseScale;
			}
			float currentCellSize = baseCellSize;
			if (context?.GridView != null)
			{
				currentCellSize = context.GridView.CellSize * 100f;
			}
			float baseCellSizeValue = ((baseCellSize > 0f) ? baseCellSize : 50f);
			return baseScale * (currentCellSize / baseCellSizeValue);
		}

		private float GetLineLengthScale(GridView gridView, int lineCellCount)
		{
			if (!stretchToLineLength)
			{
				return 1f;
			}
			int count = Mathf.Max(1, lineCellCount);
			int referenceCount = Mathf.Max(1, baseLineCellCount);
			float cellSize = ((gridView != null) ? Mathf.Max(0.0001f, gridView.CellSize) : 1f);
			float spacing = ((gridView != null) ? Mathf.Max(0f, gridView.CellSpacing) : 0f);
			float targetSpan = (float)count * cellSize + (float)(count - 1) * spacing * Mathf.Clamp01(spacingLengthWeight);
			float authoredSpanAtCurrentCellSize = (float)referenceCount * cellSize;
			return targetSpan / authoredSpanAtCurrentCellSize;
		}

		public void ClearPreview()
		{
			ClearActiveEffects();
			RestoreModifiedCellViews();
			lastPreviewRows.Clear();
			lastPreviewColumns.Clear();
			lastGridView = null;
			lastPreviewBlockType = null;
			lastPreviewColor = default(Color);
		}

		private void RestoreModifiedCellViews()
		{
			foreach (CellView cellView in modifiedCellViews)
			{
				if (!(cellView != null))
				{
					continue;
				}
				cellView.UpdateView();
				SpriteRenderer blockRenderer = cellView.GetBlockRenderer();
				if (blockRenderer != null && blockRenderer.sharedMaterial != null && blockRenderer.sharedMaterial.HasProperty("_WhiteAmount"))
				{
					MaterialPropertyBlock restoreBlock = new MaterialPropertyBlock();
					blockRenderer.GetPropertyBlock(restoreBlock);
					if (blockRenderer.sprite != null && blockRenderer.sprite.texture != null)
					{
						restoreBlock.SetTexture("_MainTex", blockRenderer.sprite.texture);
					}
					blockRenderer.SetPropertyBlock(restoreBlock);
				}
			}
			modifiedCellViews.Clear();
		}

		private void ClearActiveEffects()
		{
			foreach (GameObject effect in activeEffects)
			{
				if (effect != null)
				{
					ReturnToPool(effect);
				}
			}
			activeEffects.Clear();
		}

		private GameObject GetFromPool(GameObject prefab)
		{
			if (prefab == null)
			{
				return null;
			}
			if (!effectPools.TryGetValue(prefab, out var pool))
			{
				pool = new Queue<GameObject>();
				effectPools[prefab] = pool;
			}
			while (pool.Count > 0)
			{
				GameObject obj = pool.Dequeue();
				if (obj != null)
				{
					obj.SetActive(false);
					return obj;
				}
			}
			GameObject instance = UnityEngine.Object.Instantiate(prefab, base.transform);
			PrefabIdentifier identifier = instance.GetComponent<PrefabIdentifier>();
			if (identifier == null)
			{
				identifier = instance.AddComponent<PrefabIdentifier>();
			}
			identifier.OriginalPrefab = prefab;
			return instance;
		}

		private GameObject ResolveEffectPrefab()
		{
			GameObject candidate = ((effectPrefab != null) ? effectPrefab : singleLineEffectPrefab);
			SkeletonAnimation candidateSkeleton = null;
			if (candidate != null)
			{
				candidateSkeleton = candidate.GetComponentInChildren<SkeletonAnimation>(true);
				if (candidateSkeleton == null || candidateSkeleton.skeletonDataAsset != null)
				{
					return candidate;
				}
			}
			if (resourceFallbackAttempted)
			{
				return null;
			}
			resourceFallbackAttempted = true;
			GameObject resourcePrefab = Resources.Load<GameObject>("Effect prefabs/Preview/dan Preview");
			if (resourcePrefab != null)
			{
				effectPrefab = resourcePrefab;
				if (singleLineEffectPrefab == null)
				{
					singleLineEffectPrefab = resourcePrefab;
				}
				return resourcePrefab;
			}
			return (candidateSkeleton == null) ? candidate : null;
		}

		private void ReturnToPool(GameObject instance)
		{
			if (instance == null)
			{
				return;
			}
			PrefabIdentifier identifier = instance.GetComponent<PrefabIdentifier>();
			GameObject prefab = ((identifier != null) ? identifier.OriginalPrefab : effectPrefab);
			if (prefab == null)
			{
				UnityEngine.Object.Destroy(instance);
				return;
			}
			if (!effectPools.TryGetValue(prefab, out var pool))
			{
				pool = new Queue<GameObject>();
				effectPools[prefab] = pool;
			}
			instance.SetActive(false);
			pool.Enqueue(instance);
		}

		public void ClearPool()
		{
			ClearActiveEffects();
			while (effectPool.Count > 0)
			{
				GameObject obj = effectPool.Dequeue();
				if (obj != null)
				{
					UnityEngine.Object.Destroy(obj);
				}
			}
			foreach (Queue<GameObject> pool in effectPools.Values)
			{
				while (pool.Count > 0)
				{
					GameObject obj2 = pool.Dequeue();
					if (obj2 != null)
					{
						UnityEngine.Object.Destroy(obj2);
					}
				}
			}
			effectPools.Clear();
		}

		private void OnDestroy()
		{
			ClearPool();
		}
	}
}
