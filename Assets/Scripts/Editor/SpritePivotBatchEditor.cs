using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace BlockPuzzle.Editor
{
    /// <summary>
    /// 批量修改精灵 Pivot 的编辑器工具
    /// </summary>
    public class SpritePivotBatchEditor : EditorWindow
    {
        private Vector2 targetPivot = new Vector2(0.5f, 0.5f);
        private string folderPath = "Assets";
        private bool includeSubfolders = true;
        private Vector2 scrollPosition;
        private List<string> selectedSprites = new List<string>();
        private bool showPreview = false;

        [MenuItem("Tools/BlockPuzzle/Sprite Pivot Batch Editor")]
        public static void ShowWindow()
        {
            GetWindow<SpritePivotBatchEditor>("Sprite Pivot Editor");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("批量修改精灵 Pivot", EditorStyles.boldLabel);
            EditorGUILayout.Space(10);

            // 目标 Pivot
            EditorGUILayout.LabelField("目标 Pivot", EditorStyles.boldLabel);
            targetPivot = EditorGUILayout.Vector2Field("Pivot (0-1)", targetPivot);
            
            EditorGUILayout.Space(5);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("左下")) targetPivot = new Vector2(0, 0);
            if (GUILayout.Button("中下")) targetPivot = new Vector2(0.5f, 0);
            if (GUILayout.Button("右下")) targetPivot = new Vector2(1, 0);
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("左中")) targetPivot = new Vector2(0, 0.5f);
            if (GUILayout.Button("居中")) targetPivot = new Vector2(0.5f, 0.5f);
            if (GUILayout.Button("右中")) targetPivot = new Vector2(1, 0.5f);
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("左上")) targetPivot = new Vector2(0, 1);
            if (GUILayout.Button("中上")) targetPivot = new Vector2(0.5f, 1);
            if (GUILayout.Button("右上")) targetPivot = new Vector2(1, 1);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            // 文件夹选择
            EditorGUILayout.LabelField("目标文件夹", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            folderPath = EditorGUILayout.TextField(folderPath);
            if (GUILayout.Button("选择", GUILayout.Width(60)))
            {
                string path = EditorUtility.OpenFolderPanel("选择文件夹", "Assets", "");
                if (!string.IsNullOrEmpty(path))
                {
                    // 转换为相对路径
                    if (path.StartsWith(Application.dataPath))
                    {
                        folderPath = "Assets" + path.Substring(Application.dataPath.Length);
                    }
                }
            }
            EditorGUILayout.EndHorizontal();
            
            includeSubfolders = EditorGUILayout.Toggle("包含子文件夹", includeSubfolders);

            EditorGUILayout.Space(10);

            // 操作按钮
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("扫描精灵"))
            {
                ScanSprites();
            }
            if (GUILayout.Button("修改选中项目的 Pivot"))
            {
                ModifySelectedSprites();
            }
            EditorGUILayout.EndHorizontal();

            // 快捷操作
            EditorGUILayout.Space(5);
            GUI.backgroundColor = Color.green;
            if (GUILayout.Button("一键修改文件夹内所有精灵", GUILayout.Height(30)))
            {
                ModifyAllSpritesInFolder();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(10);

            // 预览列表
            if (selectedSprites.Count > 0)
            {
                showPreview = EditorGUILayout.Foldout(showPreview, $"扫描到的精灵 ({selectedSprites.Count})");
                if (showPreview)
                {
                    scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(200));
                    foreach (var path in selectedSprites)
                    {
                        EditorGUILayout.LabelField(path);
                    }
                    EditorGUILayout.EndScrollView();
                }
            }
        }

        private void ScanSprites()
        {
            selectedSprites.Clear();
            
            string searchPattern = includeSubfolders ? "t:Sprite" : "t:Sprite";
            string[] guids = AssetDatabase.FindAssets(searchPattern, new[] { folderPath });
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                
                // 如果不包含子文件夹，检查路径
                if (!includeSubfolders)
                {
                    string directory = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
                    if (directory != folderPath)
                        continue;
                }
                
                selectedSprites.Add(path);
            }
            
            showPreview = true;
            Debug.Log($"扫描完成，找到 {selectedSprites.Count} 个精灵");
        }

        private void ModifySelectedSprites()
        {
            if (selectedSprites.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "请先扫描精灵", "确定");
                return;
            }
            
            ModifySprites(selectedSprites.ToArray());
        }

        private void ModifyAllSpritesInFolder()
        {
            string searchPattern = "t:Texture2D";
            string[] guids = AssetDatabase.FindAssets(searchPattern, new[] { folderPath });
            
            List<string> paths = new List<string>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                
                if (!includeSubfolders)
                {
                    string directory = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
                    if (directory != folderPath)
                        continue;
                }
                
                paths.Add(path);
            }
            
            if (paths.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "未找到任何图片", "确定");
                return;
            }
            
            if (!EditorUtility.DisplayDialog("确认", 
                $"将修改 {paths.Count} 个图片的 Pivot 为 ({targetPivot.x}, {targetPivot.y})\n\n是否继续？", 
                "确定", "取消"))
            {
                return;
            }
            
            ModifySprites(paths.ToArray());
        }

        private void ModifySprites(string[] paths)
        {
            int modifiedCount = 0;
            
            try
            {
                AssetDatabase.StartAssetEditing();
                
                for (int i = 0; i < paths.Length; i++)
                {
                    string path = paths[i];
                    
                    EditorUtility.DisplayProgressBar("修改 Pivot", 
                        $"处理中: {path}", 
                        (float)i / paths.Length);
                    
                    TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null)
                        continue;
                    
                    // 确保是 Sprite 类型
                    if (importer.textureType != TextureImporterType.Sprite)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                    }
                    
                    // 设置 Pivot
                    TextureImporterSettings settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = targetPivot;
                    importer.SetTextureSettings(settings);
                    
                    // 保存修改
                    importer.SaveAndReimport();
                    modifiedCount++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }
            
            AssetDatabase.Refresh();
            Debug.Log($"完成！已修改 {modifiedCount} 个精灵的 Pivot 为 ({targetPivot.x}, {targetPivot.y})");
            EditorUtility.DisplayDialog("完成", $"已修改 {modifiedCount} 个精灵", "确定");
        }
    }
}
