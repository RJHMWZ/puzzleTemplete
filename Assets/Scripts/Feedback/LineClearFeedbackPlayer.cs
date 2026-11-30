using System.Collections.Generic;
using UnityEngine;
using BlockPuzzle.Views;

namespace BlockPuzzle.Feedback
{
    /// <summary>
    /// 行列消除特效播放器 - 在行/列消除时沿消除线生成特效
    /// </summary>
    public class LineClearFeedbackPlayer : FeedbackPlayer
    {
        [Header("特效配置")]
        [SerializeField] private GameObject effectPrefab;
        [SerializeField] private Vector3 offset = Vector3.zero;
        
        [Header("缩放配置")]
        [SerializeField] private bool scaleWithCell = true;
        [SerializeField] private float baseScale = 1f;
        [SerializeField] private float baseCellSize = 50f;
        [Tooltip("Number of cells covered by the prefab at its authored size.")]
        [SerializeField] private int baseLineCellCount = 8;
        [Tooltip("Stretch the prefab along the complete row or column.")]
        [SerializeField] private bool stretchToLineLength = true;
        
        // 对象池
        private Queue<GameObject> effectPool = new Queue<GameObject>();
        
        public override void Play(FeedbackContext context)
        {
            if (effectPrefab == null || context.GridView == null) return;
            
            // 播放行消除特效
            if (context.ClearedRows != null)
            {
                foreach (int row in context.ClearedRows)
                {
                    SpawnRowEffect(context.GridView, row, context);
                }
            }
            
            // 播放列消除特效（旋转90度）
            if (context.ClearedColumns != null)
            {
                foreach (int col in context.ClearedColumns)
                {
                    SpawnColumnEffect(context.GridView, col, context);
                }
            }
        }
        
        private void SpawnRowEffect(GridView gridView, int row, FeedbackContext context)
        {
            if (gridView?.Chessboard?.Config == null) return;
            
            var boardConfig = gridView.Chessboard.Config;
            float cellSize = gridView.CellSize;
            float spacing = gridView.CellSpacing;
            float step = cellSize + spacing;
            
            int width = boardConfig.Width;
            int height = boardConfig.Height;
            
            // 计算中心偏移量（与GridView.GetCellWorldPosition一致）
            float offsetX = (width - 1) * step / 2f;
            float offsetY = (height - 1) * step / 2f;
            
            // 行中心位置：X在棋盘中心，Y在该行位置
            float centerX = 0; // 棋盘中心
            float centerY = row * step - offsetY;
            
            Vector3 localPos = new Vector3(centerX, centerY, 0);
            Vector3 worldPos = gridView.transform.TransformPoint(localPos) + offset;
            
            // 行特效旋转90度（从垂直变为水平）
            SpawnEffect(worldPos, Quaternion.Euler(0, 0, 90f), context, width);
        }
        
        private void SpawnColumnEffect(GridView gridView, int col, FeedbackContext context)
        {
            if (gridView?.Chessboard?.Config == null) return;
            
            var boardConfig = gridView.Chessboard.Config;
            float cellSize = gridView.CellSize;
            float spacing = gridView.CellSpacing;
            float step = cellSize + spacing;
            
            int width = boardConfig.Width;
            int height = boardConfig.Height;
            
            // 计算中心偏移量（与GridView.GetCellWorldPosition一致）
            float offsetX = (width - 1) * step / 2f;
            float offsetY = (height - 1) * step / 2f;
            
            // 列中心位置：X在该列位置，Y在棋盘中心
            float centerX = col * step - offsetX;
            float centerY = 0; // 棋盘中心
            
            Vector3 localPos = new Vector3(centerX, centerY, 0);
            Vector3 worldPos = gridView.transform.TransformPoint(localPos) + offset;
            
            // 列特效不旋转（预制体默认垂直）
            SpawnEffect(worldPos, Quaternion.identity, context, height);
        }

        
        private void SpawnEffect(Vector3 position, Quaternion rotation, FeedbackContext context, int lineCellCount)
        {
            var effectObj = GetFromPool();
            if (effectObj == null) return;
            
            // 修复预制体偏移：由于对象池在复用对象时，可能会受到父节点（Transform）在之前运行中被动画修改后的影响。
            effectObj.transform.SetParent(transform, false);
            effectObj.transform.position = position;
            effectObj.transform.rotation = rotation;
            effectObj.transform.localScale = GetEffectScale(context, lineCellCount);
            GameplaySortingOrders.ApplyToHierarchy(effectObj, GameplaySortingOrders.BoardEffect);
            effectObj.SetActive(true);
            
            var player = effectObj.GetComponent<AnimatorEffectPlayer>();
            if (player != null)
            {
                player.Play(() => ReturnToPool(effectObj));
            }
            else
            {
                // Imported effects commonly keep emitters below the prefab root.
                var particleSystems = effectObj.GetComponentsInChildren<ParticleSystem>(true);
                if (particleSystems.Length > 0)
                {
                    float duration = 0.1f;
                    for (int i = 0; i < particleSystems.Length; i++)
                    {
                        ParticleSystem ps = particleSystems[i];
                        if (ps == null) continue;
                        ps.Clear();
                        ps.Play();
                        duration = Mathf.Max(duration, ps.main.duration + ps.main.startLifetime.constantMax);
                    }

                    StartCoroutine(ReturnToPoolDelayed(effectObj, duration));
                }
                else
                {
                    ReturnToPool(effectObj);
                }
            }
        }
        
        private Vector3 GetEffectScale(FeedbackContext context, int lineCellCount)
        {
            float cellScale = baseScale;
            if (!scaleWithCell)
            {
                return BuildLineScale(cellScale, lineCellCount);
            }
            
            float currentCellSize = baseCellSize; // 默认使用基准大小
            if (context.GridView != null)
            {
                // GridView.CellSize 是世界单位，需要转换为像素单位进行比较
                currentCellSize = context.GridView.CellSize * 100f;
            }
            
            float baseCellSizeValue = baseCellSize > 0 ? baseCellSize : 50f;
            cellScale *= currentCellSize / baseCellSizeValue;
            return BuildLineScale(cellScale, lineCellCount);
        }

        private Vector3 BuildLineScale(float cellScale, int lineCellCount)
        {
            float lengthScale = 1f;
            if (stretchToLineLength)
            {
                int referenceCount = Mathf.Max(1, baseLineCellCount);
                lengthScale = Mathf.Max(1, lineCellCount) / (float)referenceCount;
            }

            // The prefab is vertical along local Y. A row effect is rotated 90 degrees,
            // therefore the same local-Y stretch covers either a complete row or column.
            return new Vector3(cellScale, cellScale * lengthScale, cellScale);
        }
        
        private System.Collections.IEnumerator ReturnToPoolDelayed(GameObject instance, float delay)
        {
            yield return new WaitForSeconds(delay);
            ReturnToPool(instance);
        }
        
        #region 对象池
        
        private GameObject GetFromPool()
        {
            if (effectPrefab == null) return null;
            
            if (effectPool.Count > 0)
            {
                var obj = effectPool.Dequeue();
                if (obj != null)
                {
                    return obj;
                }
            }
            
            return Instantiate(effectPrefab, transform);
        }
        
        private void ReturnToPool(GameObject instance)
        {
            if (instance == null) return;
            
            instance.SetActive(false);
            effectPool.Enqueue(instance);
        }
        
        public void ClearPool()
        {
            while (effectPool.Count > 0)
            {
                var obj = effectPool.Dequeue();
                if (obj != null) Destroy(obj);
            }
        }
        
        #endregion
        
        private void OnDestroy()
        {
            ClearPool();
        }
    }
}
