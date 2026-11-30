using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Editor
{
    [CustomEditor(typeof(BlockTypeCollection))]
    public class BlockTypeCollectionEditor : UnityEditor.Editor
    {
        private ReorderableList reorderableList;
        private BlockTypeCollection collection;

        private void OnEnable()
        {
            collection = (BlockTypeCollection)target;
            
            reorderableList = new ReorderableList(
                serializedObject,
                serializedObject.FindProperty("BlockTypes"),
                true, true, true, true
            );

            reorderableList.drawHeaderCallback = DrawHeader;
            reorderableList.drawElementCallback = DrawElement;
            reorderableList.elementHeightCallback = GetElementHeight;
            reorderableList.onAddCallback = OnAdd;
            reorderableList.onRemoveCallback = OnRemove;
        }

        private void DrawHeader(Rect rect)
        {
            EditorGUI.LabelField(rect, $"方块类型 ({collection.Count}个)");
        }

        private float GetElementHeight(int index)
        {
            return EditorGUIUtility.singleLineHeight * 5 + 12;
        }

        private void DrawElement(Rect rect, int index, bool isActive, bool isFocused)
        {
            var element = reorderableList.serializedProperty.GetArrayElementAtIndex(index);
            rect.y += 2;
            float lineHeight = EditorGUIUtility.singleLineHeight + 2;

            // TypeId
            var typeIdProp = element.FindPropertyRelative("TypeId");
            EditorGUI.PropertyField(
                new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight),
                typeIdProp, new GUIContent("类型ID")
            );
            rect.y += lineHeight;

            // Color + Preview
            var colorProp = element.FindPropertyRelative("Color");
            Rect colorRect = new Rect(rect.x, rect.y, rect.width - 50, EditorGUIUtility.singleLineHeight);
            EditorGUI.PropertyField(colorRect, colorProp, new GUIContent("颜色"));
            
            // 颜色预览方块
            Rect previewRect = new Rect(rect.x + rect.width - 45, rect.y, 40, EditorGUIUtility.singleLineHeight);
            EditorGUI.DrawRect(previewRect, colorProp.colorValue);
            rect.y += lineHeight;

            // Sprite
            var spriteProp = element.FindPropertyRelative("Sprite");
            EditorGUI.PropertyField(
                new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight),
                spriteProp, new GUIContent("精灵图")
            );
            rect.y += lineHeight;

            // BackgroundSprite
            var bgSpriteProp = element.FindPropertyRelative("BackgroundSprite");
            EditorGUI.PropertyField(
                new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight),
                bgSpriteProp, new GUIContent("背景精灵")
            );
        }

        private void OnAdd(ReorderableList list)
        {
            var index = list.serializedProperty.arraySize;
            list.serializedProperty.arraySize++;
            list.index = index;

            var element = list.serializedProperty.GetArrayElementAtIndex(index);
            element.FindPropertyRelative("TypeId").stringValue = $"Block_{index + 1}";
            element.FindPropertyRelative("Color").colorValue = GetRandomColor();
            element.FindPropertyRelative("Sprite").objectReferenceValue = null;
            
            collection.ClearCache();
        }

        private void OnRemove(ReorderableList list)
        {
            ReorderableList.defaultBehaviours.DoRemoveButton(list);
            collection.ClearCache();
        }

        private Color GetRandomColor()
        {
            Color[] presetColors = new Color[]
            {
                new Color(1f, 0.3f, 0.3f),    // 红
                new Color(0.3f, 0.8f, 0.3f),  // 绿
                new Color(0.3f, 0.5f, 1f),    // 蓝
                new Color(1f, 0.9f, 0.3f),    // 黄
                new Color(0.8f, 0.4f, 1f),    // 紫
                new Color(1f, 0.6f, 0.2f),    // 橙
                new Color(0.3f, 0.9f, 0.9f),  // 青
                new Color(1f, 0.5f, 0.7f),    // 粉
            };
            return presetColors[collection.Count % presetColors.Length];
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.Space(5);
            
            // 快捷操作
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("添加常用颜色", GUILayout.Height(25)))
            {
                AddCommonColors();
            }
            if (GUILayout.Button("清空所有", GUILayout.Height(25)))
            {
                if (EditorUtility.DisplayDialog("确认", "确定要清空所有方块类型吗？", "确定", "取消"))
                {
                    ClearAll();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);
            reorderableList.DoLayoutList();

            if (serializedObject.ApplyModifiedProperties())
            {
                collection.ClearCache();
            }
        }

        private void AddCommonColors()
        {
            Undo.RecordObject(collection, "Add Common Colors");
            
            var commonTypes = new (string id, Color color)[]
            {
                ("Red", new Color(1f, 0.3f, 0.3f)),
                ("Green", new Color(0.3f, 0.8f, 0.3f)),
                ("Blue", new Color(0.3f, 0.5f, 1f)),
                ("Yellow", new Color(1f, 0.9f, 0.3f)),
                ("Purple", new Color(0.8f, 0.4f, 1f)),
                ("Orange", new Color(1f, 0.6f, 0.2f)),
            };

            foreach (var (id, color) in commonTypes)
            {
                // 检查是否已存在
                bool exists = false;
                foreach (var bt in collection.BlockTypes)
                {
                    if (bt.TypeId == id) { exists = true; break; }
                }
                
                if (!exists)
                {
                    collection.BlockTypes.Add(new BlockTypeData
                    {
                        TypeId = id,
                        Color = color
                    });
                }
            }

            collection.ClearCache();
            EditorUtility.SetDirty(collection);
        }

        private void ClearAll()
        {
            Undo.RecordObject(collection, "Clear All");
            collection.BlockTypes.Clear();
            collection.ClearCache();
            EditorUtility.SetDirty(collection);
        }
    }
}
