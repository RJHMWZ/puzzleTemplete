using UnityEngine;
using UnityEditor;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Editor
{
    /// <summary>
    /// ResponsiveLayoutController 自定义编辑器
    /// </summary>
    [CustomEditor(typeof(ResponsiveLayoutController))]
    public class ResponsiveLayoutControllerEditor : UnityEditor.Editor
    {
        private ResponsiveLayoutController controller;
        private SerializedProperty elementsProperty;
        private ScreenOrientationType previewOrientation = ScreenOrientationType.Landscape;

        private void OnEnable()
        {
            controller = (ResponsiveLayoutController)target;
            elementsProperty = serializedObject.FindProperty("elements");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawPreviewButtons();
            EditorGUILayout.Space(10);
            DrawQuickActions();
            EditorGUILayout.Space(10);
            DrawElementsList();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawPreviewButtons()
        {
            EditorGUILayout.LabelField("布局预览", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = previewOrientation == ScreenOrientationType.Landscape 
                ? new Color(0.3f, 0.7f, 1f) : Color.white;
            if (GUILayout.Button("📱 预览横屏", GUILayout.Height(30)))
            {
                previewOrientation = ScreenOrientationType.Landscape;
                controller.ApplyLayout(ScreenOrientationType.Landscape);
                SceneView.RepaintAll();
            }

            GUI.backgroundColor = previewOrientation == ScreenOrientationType.Portrait 
                ? new Color(0.3f, 0.7f, 1f) : Color.white;
            if (GUILayout.Button("📱 预览竖屏", GUILayout.Height(30)))
            {
                previewOrientation = ScreenOrientationType.Portrait;
                controller.ApplyLayout(ScreenOrientationType.Portrait);
                SceneView.RepaintAll();
            }

            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawQuickActions()
        {
            EditorGUILayout.LabelField("快捷操作", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = new Color(0.5f, 0.8f, 0.5f);
            if (GUILayout.Button("📷 捕获为横屏", GUILayout.Height(25)))
            {
                Undo.RecordObject(controller, "Capture Landscape");
                controller.CaptureAllAsLandscape();
                EditorUtility.SetDirty(controller);
            }

            GUI.backgroundColor = new Color(0.8f, 0.6f, 0.5f);
            if (GUILayout.Button("📷 捕获为竖屏", GUILayout.Height(25)))
            {
                Undo.RecordObject(controller, "Capture Portrait");
                controller.CaptureAllAsPortrait();
                EditorUtility.SetDirty(controller);
            }

            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.HelpBox(
                "使用方法：\n" +
                "1. 将需要响应式布局的 UI 对象拖入下方列表\n" +
                "2. 在 Scene 中调整好横屏位置，点击「捕获为横屏」\n" +
                "3. 调整好竖屏位置，点击「捕获为竖屏」\n" +
                "4. 运行时自动切换布局",
                MessageType.Info);
        }

        private void DrawElementsList()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"UI 元素 ({elementsProperty.arraySize}个)", EditorStyles.boldLabel);

            if (GUILayout.Button("+ 添加", GUILayout.Width(60)))
            {
                elementsProperty.InsertArrayElementAtIndex(elementsProperty.arraySize);
                var newElement = elementsProperty.GetArrayElementAtIndex(elementsProperty.arraySize - 1);
                newElement.FindPropertyRelative("Name").stringValue = $"Element_{elementsProperty.arraySize}";
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            // 拖放区域
            DrawDropArea();

            EditorGUILayout.Space(5);

            // 元素列表
            for (int i = 0; i < elementsProperty.arraySize; i++)
            {
                DrawElementEntry(i);
            }
        }

        private void DrawDropArea()
        {
            Rect dropArea = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));
            GUI.Box(dropArea, "拖拽 UI 对象到这里添加", EditorStyles.helpBox);

            Event evt = Event.current;
            if (dropArea.Contains(evt.mousePosition))
            {
                switch (evt.type)
                {
                    case EventType.DragUpdated:
                        DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                        evt.Use();
                        break;

                    case EventType.DragPerform:
                        DragAndDrop.AcceptDrag();

                        foreach (Object obj in DragAndDrop.objectReferences)
                        {
                            GameObject go = obj as GameObject;
                            if (go != null)
                            {
                                AddElement(go.transform);
                            }
                        }

                        evt.Use();
                        break;
                }
            }
        }

        private void AddElement(Transform target)
        {
            // 检查是否已存在
            for (int i = 0; i < elementsProperty.arraySize; i++)
            {
                var element = elementsProperty.GetArrayElementAtIndex(i);
                var targetProp = element.FindPropertyRelative("Target");
                if (targetProp.objectReferenceValue == target)
                {
                    Debug.LogWarning($"元素 {target.name} 已存在");
                    return;
                }
            }

            elementsProperty.InsertArrayElementAtIndex(elementsProperty.arraySize);
            var newElement = elementsProperty.GetArrayElementAtIndex(elementsProperty.arraySize - 1);

            newElement.FindPropertyRelative("Name").stringValue = target.name;
            newElement.FindPropertyRelative("Target").objectReferenceValue = target;

            // 初始化位置
            Vector2 pos = new Vector2(target.localPosition.x, target.localPosition.y);
            Vector3 scale = target.localScale;

            var landscape = newElement.FindPropertyRelative("Landscape");
            var portrait = newElement.FindPropertyRelative("Portrait");

            landscape.FindPropertyRelative("Position").vector2Value = pos;
            landscape.FindPropertyRelative("Scale").vector3Value = scale;
            landscape.FindPropertyRelative("IsActive").boolValue = true;

            portrait.FindPropertyRelative("Position").vector2Value = pos;
            portrait.FindPropertyRelative("Scale").vector3Value = scale;
            portrait.FindPropertyRelative("IsActive").boolValue = true;

            serializedObject.ApplyModifiedProperties();
            Debug.Log($"已添加元素: {target.name}");
        }

        private void DrawElementEntry(int index)
        {
            var element = elementsProperty.GetArrayElementAtIndex(index);
            var nameProp = element.FindPropertyRelative("Name");
            var targetProp = element.FindPropertyRelative("Target");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();

            // 名称
            EditorGUILayout.LabelField(nameProp.stringValue, EditorStyles.boldLabel, GUILayout.Width(100));

            // 目标
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(targetProp, GUIContent.none);
            if (EditorGUI.EndChangeCheck() && targetProp.objectReferenceValue != null)
            {
                nameProp.stringValue = ((Transform)targetProp.objectReferenceValue).name;
            }

            // 删除按钮
            GUI.backgroundColor = new Color(1f, 0.5f, 0.5f);
            if (GUILayout.Button("X", GUILayout.Width(22)))
            {
                elementsProperty.DeleteArrayElementAtIndex(index);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                return;
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();

            // 显示当前预览方向的数据
            var layoutProp = previewOrientation == ScreenOrientationType.Landscape
                ? element.FindPropertyRelative("Landscape")
                : element.FindPropertyRelative("Portrait");

            string orientationLabel = previewOrientation == ScreenOrientationType.Landscape ? "横屏" : "竖屏";

            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField($"当前显示: {orientationLabel}", EditorStyles.miniLabel);

            EditorGUILayout.PropertyField(layoutProp.FindPropertyRelative("Position"), new GUIContent("位置"));
            EditorGUILayout.PropertyField(layoutProp.FindPropertyRelative("Scale"), new GUIContent("缩放"));
            EditorGUILayout.PropertyField(layoutProp.FindPropertyRelative("IsActive"), new GUIContent("激活"));

            EditorGUI.indentLevel--;

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(2);
        }
    }
}
