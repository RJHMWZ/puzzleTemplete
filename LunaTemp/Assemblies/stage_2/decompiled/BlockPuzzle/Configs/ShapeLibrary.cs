using UnityEngine;

namespace BlockPuzzle.Configs
{
	[CreateAssetMenu(fileName = "ShapeLibrary", menuName = "BlockPuzzle/ShapeLibrary")]
	public class ShapeLibrary : ScriptableObject
	{
		public ShapeTemplate[] Templates;

		public ShapeTemplate GetTemplate(string templateId)
		{
			if (Templates == null || string.IsNullOrEmpty(templateId))
			{
				return null;
			}
			ShapeTemplate[] templates = Templates;
			foreach (ShapeTemplate template in templates)
			{
				if (template != null && template.TemplateId == templateId)
				{
					return template;
				}
			}
			return null;
		}

		public string[] GetAllTemplateIds()
		{
			if (Templates == null)
			{
				return new string[0];
			}
			string[] ids = new string[Templates.Length];
			for (int i = 0; i < Templates.Length; i++)
			{
				ids[i] = Templates[i]?.TemplateId ?? "";
			}
			return ids;
		}
	}
}
