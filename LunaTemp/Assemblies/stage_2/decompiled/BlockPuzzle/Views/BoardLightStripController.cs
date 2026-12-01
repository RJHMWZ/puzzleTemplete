using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace BlockPuzzle.Views
{
	public class BoardLightStripController : MonoBehaviour
	{
		[Header("灯带预制体")]
		[SerializeField]
		private GameObject lightNodeOnPrefab;

		[SerializeField]
		private GameObject lightNodeOffPrefab;

		[Header("布局配置")]
		[SerializeField]
		private float nodeSpacing = 0.6f;

		[SerializeField]
		private float outwardOffset = 0.35f;

		[SerializeField]
		private float edgePadding = 0.05f;

		[SerializeField]
		private float nodeZOffset = 0f;

		[SerializeField]
		private float nodeWorldSize = 0.35f;

		[SerializeField]
		private float onNodeScale = 1f;

		[SerializeField]
		private float offNodeScale = 1f;

		[Header("渲染层级")]
		[SerializeField]
		private int baseSortingOrder = 1;

		[Header("动画配置")]
		[SerializeField]
		private float introStepDuration = 0.12f;

		[SerializeField]
		private float introStepGap = 0.04f;

		[SerializeField]
		private int clearFlashCount = 3;

		[SerializeField]
		private float clearFlashDuration = 0.08f;

		[SerializeField]
		private float idleMinAlpha = 0.15f;

		[SerializeField]
		private float idleMaxAlpha = 0.6f;

		[SerializeField]
		private float idlePulseDuration = 1.2f;

		private readonly List<BoardLightStripItem> lightNodes = new List<BoardLightStripItem>();

		private readonly List<Vector3> nodeLocalPositions = new List<Vector3>();

		private GridView targetGridView;

		private Transform stripContainer;

		private Tween idleTween;

		private Coroutine effectCoroutine;

		private Vector3 lastGridWorldPosition;

		private Quaternion lastGridWorldRotation;

		private Vector3 lastGridWorldScale;

		private bool hasLastGridWorldTransform;

		public void Bind(GridView gridView)
		{
			targetGridView = gridView;
			RebuildStrip();
		}

		public void PlayIntroSequence()
		{
			if (lightNodes.Count != 0)
			{
				RestartEffect(PlayIntroRoutine());
			}
		}

		public void PlayClearFlash()
		{
			if (lightNodes.Count != 0)
			{
				RestartEffect(PlayClearRoutine());
			}
		}

		public void PlayIdle()
		{
			StartIdle();
		}

		public void SetAllDark()
		{
			StopEffects();
			SetAllOnAlpha(0f);
		}

		public void ClearBinding()
		{
			targetGridView = null;
			hasLastGridWorldTransform = false;
			StopEffects();
			ClearNodes();
		}

		private void RebuildStrip()
		{
			StopEffects();
			ClearNodes();
			if (!(targetGridView == null) && !(lightNodeOnPrefab == null))
			{
				EnsureContainer();
				List<Vector3> positions = BuildPerimeterPositions();
				nodeLocalPositions.Clear();
				for (int i = 0; i < positions.Count; i++)
				{
					nodeLocalPositions.Add(positions[i]);
					lightNodes.Add(CreateLightNode(positions[i], i));
				}
				UpdateNodeTransforms();
				SetAllOnAlpha(0f);
				StartIdle();
			}
		}

		private void EnsureContainer()
		{
			if (!(targetGridView == null))
			{
				if (stripContainer == null)
				{
					GameObject container = new GameObject("BoardLightStrip");
					stripContainer = container.transform;
				}
				stripContainer.SetParent(base.transform, false);
				stripContainer.localPosition = Vector3.zero;
				stripContainer.localRotation = Quaternion.identity;
				stripContainer.localScale = Vector3.one;
			}
		}

		private List<Vector3> BuildPerimeterPositions()
		{
			List<Vector3> result = new List<Vector3>();
			if (targetGridView?.Chessboard?.Config == null)
			{
				return result;
			}
			float width = (float)targetGridView.Chessboard.Config.Width * targetGridView.CellSize + (float)(targetGridView.Chessboard.Config.Width - 1) * targetGridView.CellSpacing;
			float height = (float)targetGridView.Chessboard.Config.Height * targetGridView.CellSize + (float)(targetGridView.Chessboard.Config.Height - 1) * targetGridView.CellSpacing;
			float halfWidth = width * 0.5f;
			float halfHeight = height * 0.5f;
			int horizontalCount = Mathf.Max(2, Mathf.RoundToInt(width / Mathf.Max(0.1f, nodeSpacing)) + 1);
			int verticalCount = Mathf.Max(2, Mathf.RoundToInt(height / Mathf.Max(0.1f, nodeSpacing)) + 1);
			float minX = 0f - halfWidth - edgePadding;
			float maxX = halfWidth + edgePadding;
			float minY = 0f - halfHeight - edgePadding;
			float maxY = halfHeight + edgePadding;
			for (int l = 0; l < horizontalCount; l++)
			{
				float t = ((horizontalCount == 1) ? 0.5f : ((float)l / (float)(horizontalCount - 1)));
				float x = Mathf.Lerp(minX, maxX, t);
				result.Add(new Vector3(x, maxY + outwardOffset, nodeZOffset));
			}
			for (int k = 1; k < verticalCount - 1; k++)
			{
				float t2 = ((verticalCount == 1) ? 0.5f : ((float)k / (float)(verticalCount - 1)));
				float y = Mathf.Lerp(maxY, minY, t2);
				result.Add(new Vector3(maxX + outwardOffset, y, nodeZOffset));
			}
			for (int j = horizontalCount - 1; j >= 0; j--)
			{
				float t3 = ((horizontalCount == 1) ? 0.5f : ((float)j / (float)(horizontalCount - 1)));
				float x2 = Mathf.Lerp(minX, maxX, t3);
				result.Add(new Vector3(x2, minY - outwardOffset, nodeZOffset));
			}
			for (int i = verticalCount - 2; i >= 1; i--)
			{
				float t4 = ((verticalCount == 1) ? 0.5f : ((float)i / (float)(verticalCount - 1)));
				float y2 = Mathf.Lerp(maxY, minY, t4);
				result.Add(new Vector3(minX - outwardOffset, y2, nodeZOffset));
			}
			return result;
		}

		private BoardLightStripItem CreateLightNode(Vector3 localPosition, int index)
		{
			GameObject rootObject = new GameObject($"LightNode_{index}");
			rootObject.transform.SetParent(stripContainer, false);
			rootObject.transform.localPosition = Vector3.zero;
			BoardLightStripItem node = rootObject.AddComponent<BoardLightStripItem>();
			node.Initialize(lightNodeOnPrefab, lightNodeOffPrefab, baseSortingOrder, nodeWorldSize, onNodeScale, offNodeScale);
			node.SetOnAlpha(0f);
			return node;
		}

		private void RestartEffect(IEnumerator routine)
		{
			StopEffects();
			effectCoroutine = StartCoroutine(routine);
		}

		private void StopEffects()
		{
			if (effectCoroutine != null)
			{
				StopCoroutine(effectCoroutine);
				effectCoroutine = null;
			}
			if (idleTween != null)
			{
				idleTween.Kill();
				idleTween = null;
			}
		}

		private void StartIdle(bool startFromCurrentBright = false)
		{
			if (lightNodes.Count == 0)
			{
				return;
			}
			if (idleTween != null)
			{
				idleTween.Kill();
			}
			if (!startFromCurrentBright)
			{
				SetAllOnAlpha(idleMinAlpha);
				idleTween = DOVirtual.Float(idleMinAlpha, idleMaxAlpha, idlePulseDuration, SetAllOnAlpha).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
					.SetUpdate(true);
				return;
			}
			SetAllOnAlpha(1f);
			Sequence sequence = DOTween.Sequence().SetUpdate(true);
			sequence.AppendInterval(idlePulseDuration * 0.5f);
			sequence.AppendCallback(delegate
			{
				idleTween = DOVirtual.Float(idleMaxAlpha, idleMinAlpha, idlePulseDuration, SetAllOnAlpha).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
					.SetUpdate(true);
			});
			idleTween = sequence;
		}

		private IEnumerator PlayIntroRoutine()
		{
			SetAllOnAlpha(0f);
			for (int i = 0; i < lightNodes.Count; i++)
			{
				yield return AnimateNodeAlpha(lightNodes[i], 1f, introStepDuration);
				if (introStepGap > 0f)
				{
					yield return new WaitForSecondsRealtime(introStepGap);
				}
			}
			effectCoroutine = null;
			StartIdle(true);
		}

		private IEnumerator PlayClearRoutine()
		{
			for (int i = 0; i < clearFlashCount; i++)
			{
				yield return AnimateAllAlpha(1f, clearFlashDuration);
				yield return AnimateAllAlpha(0f, clearFlashDuration);
			}
			effectCoroutine = null;
			StartIdle();
		}

		private IEnumerator AnimateAllAlpha(float targetAlpha, float duration)
		{
			if (lightNodes.Count != 0)
			{
				float fromAlpha = ((lightNodes[0] != null) ? lightNodes[0].GetOnAlpha() : 0f);
				Tween tween = DOVirtual.Float(fromAlpha, targetAlpha, duration, SetAllOnAlpha).SetEase(Ease.InOutSine).SetUpdate(true);
				yield return tween.WaitForCompletion();
			}
		}

		private IEnumerator AnimateNodeAlpha(BoardLightStripItem node, float targetAlpha, float duration)
		{
			float fromAlpha = ((node != null) ? node.GetOnAlpha() : 0f);
			Tween tween = DOVirtual.Float(fromAlpha, targetAlpha, duration, delegate(float value)
			{
				SetNodeOnAlpha(node, value);
			}).SetEase(Ease.InOutSine).SetUpdate(true);
			yield return tween.WaitForCompletion();
		}

		private void SetAllOnAlpha(float alpha)
		{
			for (int i = 0; i < lightNodes.Count; i++)
			{
				SetNodeOnAlpha(lightNodes[i], alpha);
			}
		}

		private void SetNodeOnAlpha(BoardLightStripItem node, float alpha)
		{
			node?.SetOnAlpha(alpha);
		}

		private void LateUpdate()
		{
			if (!(targetGridView == null))
			{
				Transform gridTransform = targetGridView.transform;
				Vector3 worldPosition = gridTransform.position;
				Quaternion worldRotation = gridTransform.rotation;
				Vector3 worldScale = gridTransform.lossyScale;
				if (!hasLastGridWorldTransform || !(worldPosition == lastGridWorldPosition) || !(worldRotation == lastGridWorldRotation) || !(worldScale == lastGridWorldScale))
				{
					UpdateNodeTransforms();
				}
			}
		}

		private void UpdateNodeTransforms()
		{
			if (targetGridView == null)
			{
				return;
			}
			Transform gridTransform = targetGridView.transform;
			lastGridWorldPosition = gridTransform.position;
			lastGridWorldRotation = gridTransform.rotation;
			lastGridWorldScale = gridTransform.lossyScale;
			hasLastGridWorldTransform = true;
			for (int i = 0; i < lightNodes.Count && i < nodeLocalPositions.Count; i++)
			{
				BoardLightStripItem node = lightNodes[i];
				if (!(node == null))
				{
					Vector3 localPosition = nodeLocalPositions[i];
					Vector3 worldPosition = targetGridView.transform.TransformPoint(localPosition);
					node.SetWorldPosition(worldPosition);
				}
			}
		}

		private void ClearNodes()
		{
			for (int i = 0; i < lightNodes.Count; i++)
			{
				if (lightNodes[i] != null)
				{
					Object.Destroy(lightNodes[i].gameObject);
				}
			}
			lightNodes.Clear();
			nodeLocalPositions.Clear();
		}

		private void OnDestroy()
		{
			StopEffects();
			ClearNodes();
		}
	}
}
