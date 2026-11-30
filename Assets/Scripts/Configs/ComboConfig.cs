using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Configs
{
    public enum ComboRuleType
    {
        /// <summary>
        /// 连续单行连击：仅连续单行消除累计（连续2次为1）
        /// </summary>
        ContinuousSingleLine,
        
        /// <summary>
        /// 全量连续连击：任意连续消除，累计消除的行数
        /// </summary>
        TotalContinuousLine
    }

    /// <summary>
    /// 连击效果显示元素配置
    /// </summary>
    [System.Serializable]
    public class ComboElementConfig
    {
        public Vector2 Offset;
        public Vector3 Scale = Vector3.one;
    }

    /// <summary>
    /// 连击数字贴图映射
    /// </summary>
    [System.Serializable]
    public class ComboNumberSprite
    {
        public int Number;
        public Sprite Sprite;
    }

    /// <summary>
    /// 光效阶段配置
    /// </summary>
    [System.Serializable]
    public class ComboLightEffect
    {
        public int MinComboCount;
        
        [Tooltip("在范围内触发连击时显示的预制体")]
        [UnityEngine.Serialization.FormerlySerializedAs("LightPrefab")]
        public GameObject TriggerPrefab;

        [Tooltip("在触发范围内未触发消除特效时待机显示的预制体")]
        public GameObject IdlePrefab;
        
        public Vector2 Offset;
        public Vector3 Scale = Vector3.one;
    }

    /// <summary>
    /// 连击系统配置
    /// </summary>
    [CreateAssetMenu(fileName = "ComboConfig", menuName = "BlockPuzzle/Effects/ComboConfig")]
    public class ComboConfig : ScriptableObject
    {
        [Header("触发规则配置")]
        public ComboRuleType RuleType = ComboRuleType.TotalContinuousLine;
        
        [Tooltip("是否严格连续：\nTrue = 必须每次放置方块都触发消除才能保持连击，一旦有一次空放即中断；\nFalse = 允许空放，只要发生消除就会继续累加上次消除的连击数。")]
        public bool StrictContinuous = true;

        [Header("显示预制体配置")]
        public GameObject BaseComboPrefab; // 挂载SpriteRenderer的基底图案
        public GameObject NumberPrefab; // 挂载SpriteRenderer的数字图案预制体

        [Header("显示参数配置")]
        [Tooltip("Combo图案和数字在屏幕上的停留时间（秒）")]
        public float DisplayDuration = 1.5f;
        
        public ComboElementConfig BaseComboElement;
        public ComboElementConfig NumberElement;
        
        [Header("数字贴图映射")]
        public List<ComboNumberSprite> NumberSprites = new List<ComboNumberSprite>();

        [Header("特效切换配置")]
        public List<ComboLightEffect> LightEffects = new List<ComboLightEffect>();

        /// <summary>
        /// 获取对应连击数的光效预制体配置
        /// </summary>
        public ComboLightEffect GetLightEffectForCombo(int comboCount)
        {
            ComboLightEffect bestMatch = null;
            foreach (var effect in LightEffects)
            {
                if (comboCount >= effect.MinComboCount)
                {
                    if (bestMatch == null || effect.MinComboCount > bestMatch.MinComboCount)
                    {
                        bestMatch = effect;
                    }
                }
            }
            return bestMatch;
        }

        public Sprite GetNumberSprite(int number)
        {
            // 如果只有0-9的配置，但传入了大于9的数，降级返回9的贴图防止报错（如果有的话）
            Sprite fallback = null;
            
            foreach (var mapping in NumberSprites)
            {
                if (mapping.Number == number) return mapping.Sprite;
                if (mapping.Number == 9) fallback = mapping.Sprite;
            }
            
            // 如果没有找到精确匹配，也没有配9，返回列表中最大的那个
            if (fallback == null && NumberSprites.Count > 0)
            {
                int maxNum = -1;
                foreach(var m in NumberSprites)
                {
                    if (m.Number > maxNum)
                    {
                        maxNum = m.Number;
                        fallback = m.Sprite;
                    }
                }
            }
            
            return fallback;
        }
    }
}
