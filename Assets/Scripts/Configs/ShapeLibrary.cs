using System;
using UnityEngine;

namespace BlockPuzzle.Configs
{
    /// <summary>
    /// 形状模板 - 定义方块形状（颜色在Level中配置）
    /// </summary>
    [Serializable]
    public class ShapeTemplate
    {
        public string TemplateId;           // 模板ID，如 "L", "T", "I", "L_90", "L_180"
        public string TemplateName;         // 显示名称
        public Vector2Int[] Offsets;        // 方块偏移位置
        public Vector2Int Pivot;            // 锚点
        
        public Vector2Int GetSize()
        {
            if (Offsets == null || Offsets.Length == 0)
                return Vector2Int.zero;

            int maxX = 0, maxY = 0;
            foreach (var offset in Offsets)
            {
                maxX = Mathf.Max(maxX, offset.x + 1);
                maxY = Mathf.Max(maxY, offset.y + 1);
            }
            return new Vector2Int(maxX, maxY);
        }
    }

    /// <summary>
    /// 形状模板库 - 存储多个形状模板（包含所有旋转变体，颜色在Level中配置）
    /// </summary>
    [CreateAssetMenu(fileName = "ShapeLibrary", menuName = "BlockPuzzle/ShapeLibrary")]
    public class ShapeLibrary : ScriptableObject
    {
        public ShapeTemplate[] Templates;
        
        /// <summary>
        /// 通过ID获取模板
        /// </summary>
        public ShapeTemplate GetTemplate(string templateId)
        {
            if (Templates == null || string.IsNullOrEmpty(templateId))
                return null;
                
            foreach (var template in Templates)
            {
                if (template != null && template.TemplateId == templateId)
                    return template;
            }
            return null;
        }
        
        /// <summary>
        /// 获取所有模板ID
        /// </summary>
        public string[] GetAllTemplateIds()
        {
            if (Templates == null)
                return new string[0];
                
            var ids = new string[Templates.Length];
            for (int i = 0; i < Templates.Length; i++)
            {
                ids[i] = Templates[i]?.TemplateId ?? "";
            }
            return ids;
        }
    }
}
