using System.Collections.Generic;
using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "ComboConfig", menuName = "BlockPuzzle/Effects/ComboConfig")]
	public class ComboConfig : ScriptableObject
	{
		[Header("触发规则配置")]
		public ComboRuleType RuleType = ComboRuleType.TotalContinuousLine;

		[Tooltip("是否严格连续：\nTrue = 必须每次放置方块都触发消除才能保持连击，一旦有一次空放即中断；\nFalse = 允许空放，只要发生消除就会继续累加上次消除的连击数。")]
		public bool StrictContinuous = true;

		[Header("显示预制体配置")]
		public GameObject BaseComboPrefab;

		public GameObject NumberPrefab;

		[Header("显示参数配置")]
		[Tooltip("Combo图案和数字在屏幕上的停留时间（秒）")]
		public float DisplayDuration = 1.5f;

		public ComboElementConfig BaseComboElement;

		public ComboElementConfig NumberElement;

		[Header("数字贴图映射")]
		public List<ComboNumberSprite> NumberSprites = new List<ComboNumberSprite>();

		[Header("特效切换配置")]
		public List<ComboLightEffect> LightEffects = new List<ComboLightEffect>();

		public ComboLightEffect GetLightEffectForCombo(int comboCount)
		{
			ComboLightEffect bestMatch = null;
			foreach (ComboLightEffect effect in LightEffects)
			{
				if (comboCount >= effect.MinComboCount && (bestMatch == null || effect.MinComboCount > bestMatch.MinComboCount))
				{
					bestMatch = effect;
				}
			}
			return bestMatch;
		}

		public Sprite GetNumberSprite(int number)
		{
			Sprite fallback = null;
			foreach (ComboNumberSprite mapping in NumberSprites)
			{
				if (mapping.Number == number)
				{
					return mapping.Sprite;
				}
				if (mapping.Number == 9)
				{
					fallback = mapping.Sprite;
				}
			}
			if (fallback == null && NumberSprites.Count > 0)
			{
				int maxNum = -1;
				foreach (ComboNumberSprite i in NumberSprites)
				{
					if (i.Number > maxNum)
					{
						maxNum = i.Number;
						fallback = i.Sprite;
					}
				}
			}
			return fallback;
		}
	}
}
