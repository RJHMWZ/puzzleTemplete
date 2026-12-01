using System.Collections;
using System.Collections.Generic;
using BlockPuzzle.Configs;
using BlockPuzzle.Views;
using UnityEngine;

namespace BlockPuzzle.Feedback
{
	public class LineClearFeedbackPlayer : FeedbackPlayer
	{
		[Header("特效配置")]
		[SerializeField]
		private GameObject effectPrefab;

		[SerializeField]
		private Vector3 offset = Vector3.zero;

		[Header("缩放配置")]
		[SerializeField]
		private bool scaleWithCell = true;

		[SerializeField]
		private float baseScale = 1f;

		[SerializeField]
		private float baseCellSize = 50f;

		[Tooltip("Number of cells covered by the prefab at its authored size.")]
		[SerializeField]
		private int baseLineCellCount = 8;

		[Tooltip("Stretch the prefab along the complete row or column.")]
		[SerializeField]
		private bool stretchToLineLength = true;

		private Queue<GameObject> effectPool = new Queue<GameObject>();

		public override void Play(FeedbackContext context)
		{
			if (effectPrefab == null || context.GridView == null)
			{
				return;
			}
			if (context.ClearedRows != null)
			{
				foreach (int row in context.ClearedRows)
				{
					SpawnRowEffect(context.GridView, row, context);
				}
			}
			if (context.ClearedColumns == null)
			{
				return;
			}
			foreach (int col in context.ClearedColumns)
			{
				SpawnColumnEffect(context.GridView, col, context);
			}
		}

		private void SpawnRowEffect(GridView gridView, int row, FeedbackContext context)
		{
			if (!(gridView?.Chessboard?.Config == null))
			{
				GridConfig boardConfig = gridView.Chessboard.Config;
				float cellSize = gridView.CellSize;
				float spacing = gridView.CellSpacing;
				float step = cellSize + spacing;
				int width = boardConfig.Width;
				int height = boardConfig.Height;
				float offsetX = (float)(width - 1) * step / 2f;
				float offsetY = (float)(height - 1) * step / 2f;
				float centerX = 0f;
				float centerY = (float)row * step - offsetY;
				Vector3 localPos = new Vector3(centerX, centerY, 0f);
				Vector3 worldPos = gridView.transform.TransformPoint(localPos) + offset;
				SpawnEffect(worldPos, Quaternion.Euler(0f, 0f, 90f), context, width);
			}
		}

		private void SpawnColumnEffect(GridView gridView, int col, FeedbackContext context)
		{
			if (!(gridView?.Chessboard?.Config == null))
			{
				GridConfig boardConfig = gridView.Chessboard.Config;
				float cellSize = gridView.CellSize;
				float spacing = gridView.CellSpacing;
				float step = cellSize + spacing;
				int width = boardConfig.Width;
				int height = boardConfig.Height;
				float offsetX = (float)(width - 1) * step / 2f;
				float offsetY = (float)(height - 1) * step / 2f;
				float centerX = (float)col * step - offsetX;
				float centerY = 0f;
				Vector3 localPos = new Vector3(centerX, centerY, 0f);
				Vector3 worldPos = gridView.transform.TransformPoint(localPos) + offset;
				SpawnEffect(worldPos, Quaternion.identity, context, height);
			}
		}

		private void SpawnEffect(Vector3 position, Quaternion rotation, FeedbackContext context, int lineCellCount)
		{
			GameObject effectObj = GetFromPool();
			if (effectObj == null)
			{
				return;
			}
			effectObj.transform.SetParent(base.transform, false);
			effectObj.transform.position = position;
			effectObj.transform.rotation = rotation;
			effectObj.transform.localScale = GetEffectScale(context, lineCellCount);
			GameplaySortingOrders.ApplyToHierarchy(effectObj, 600);
			effectObj.SetActive(true);
			AnimatorEffectPlayer player = effectObj.GetComponent<AnimatorEffectPlayer>();
			if (player != null)
			{
				player.Play(delegate
				{
					ReturnToPool(effectObj);
				});
				return;
			}
			ParticleSystem[] particleSystems = effectObj.GetComponentsInChildren<ParticleSystem>(true);
			if (particleSystems.Length != 0)
			{
				float duration = 0.1f;
				foreach (ParticleSystem ps in particleSystems)
				{
					if (!(ps == null))
					{
						ps.Clear();
						ps.Play();
						duration = Mathf.Max(duration, ps.main.duration + ps.main.startLifetime.constantMax);
					}
				}
				StartCoroutine(ReturnToPoolDelayed(effectObj, duration));
			}
			else
			{
				ReturnToPool(effectObj);
			}
		}

		private Vector3 GetEffectScale(FeedbackContext context, int lineCellCount)
		{
			float cellScale = baseScale;
			if (!scaleWithCell)
			{
				return BuildLineScale(cellScale, lineCellCount);
			}
			float currentCellSize = baseCellSize;
			if (context.GridView != null)
			{
				currentCellSize = context.GridView.CellSize * 100f;
			}
			float baseCellSizeValue = ((baseCellSize > 0f) ? baseCellSize : 50f);
			cellScale *= currentCellSize / baseCellSizeValue;
			return BuildLineScale(cellScale, lineCellCount);
		}

		private Vector3 BuildLineScale(float cellScale, int lineCellCount)
		{
			float lengthScale = 1f;
			if (stretchToLineLength)
			{
				int referenceCount = Mathf.Max(1, baseLineCellCount);
				lengthScale = (float)Mathf.Max(1, lineCellCount) / (float)referenceCount;
			}
			return new Vector3(cellScale, cellScale * lengthScale, cellScale);
		}

		private IEnumerator ReturnToPoolDelayed(GameObject instance, float delay)
		{
			yield return new WaitForSeconds(delay);
			ReturnToPool(instance);
		}

		private GameObject GetFromPool()
		{
			if (effectPrefab == null)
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
			return Object.Instantiate(effectPrefab, base.transform);
		}

		private void ReturnToPool(GameObject instance)
		{
			if (!(instance == null))
			{
				instance.SetActive(false);
				effectPool.Enqueue(instance);
			}
		}

		public void ClearPool()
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

		private void OnDestroy()
		{
			ClearPool();
		}
	}
}
