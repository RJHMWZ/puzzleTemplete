using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using BlockPuzzle.Configs;

namespace BlockPuzzle.Editor
{
    [CustomEditor(typeof(ShapeLibrary))]
    public class ShapeLibraryEditor : UnityEditor.Editor
    {
        private const int MaxGridSize = 8;
        private const float CellSize = 25f;
        private const float PreviewCellSize = 12f;
        private const float Spacing = 2f;

        private ShapeLibrary shapeLibrary;
        private int selectedTemplateIndex = -1;
        private int editGridWidth = 5;
        private int editGridHeight = 5;
        
        private bool isPainting = false;
        private bool isErasing = false;
        private HashSet<Vector2Int> paintedThisStroke = new HashSet<Vector2Int>();
        
        private Vector2 templateListScrollPos;
        private bool showTemplateList = true;

        private void OnEnable()
        {
            shapeLibrary = (ShapeLibrary)target;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawTemplateList();
            EditorGUILayout.Space(10);
            DrawTemplateEditor();
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawTemplateList()
        {
            EditorGUILayout.BeginHorizontal();
            showTemplateList = EditorGUILayout.Foldout(showTemplateList, "形状模板列表", true, EditorStyles.foldoutHeader);
            int count = shapeLibrary.Templates != null ? shapeLibrary.Templates.Length : 0;
            EditorGUILayout.LabelField($"({count}个)", EditorStyles.miniLabel, GUILayout.Width(50));
            EditorGUILayout.EndHorizontal();

            if (!showTemplateList) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (shapeLibrary.Templates == null || shapeLibrary.Templates.Length == 0)
                EditorGUILayout.HelpBox("暂无形状模板，点击下方按钮添加", MessageType.Info);
            else
            {
                templateListScrollPos = EditorGUILayout.BeginScrollView(templateListScrollPos, GUILayout.MaxHeight(200));
                int templatesPerRow = 6;
                for (int i = 0; i < shapeLibrary.Templates.Length; i += templatesPerRow)
                {
                    EditorGUILayout.BeginHorizontal();
                    for (int j = 0; j < templatesPerRow && i + j < shapeLibrary.Templates.Length; j++)
                        DrawTemplateItem(i + j);
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.Space(5);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 添加模板")) AddNewTemplate();
            if (GUILayout.Button("添加常用形状")) ShowCommonShapesMenu();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawTemplateItem(int index)
        {
            var template = shapeLibrary.Templates[index];
            bool isSelected = selectedTemplateIndex == index;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(70));
            if (isSelected)
            {
                Rect highlightRect = GUILayoutUtility.GetRect(65, 2);
                EditorGUI.DrawRect(highlightRect, Color.yellow);
            }
            DrawMiniTemplatePreview(template);
            
            string label = template?.TemplateId ?? "空";
            EditorGUILayout.LabelField(label, EditorStyles.centeredGreyMiniLabel, GUILayout.Width(65));

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("编辑", EditorStyles.miniButtonLeft, GUILayout.Width(32)))
            {
                selectedTemplateIndex = index;
                if (template?.Offsets != null && template.Offsets.Length > 0)
                    CalculateEditGridSize(template);
            }
            if (GUILayout.Button("X", EditorStyles.miniButtonRight, GUILayout.Width(20)))
                RemoveTemplate(index);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawMiniTemplatePreview(ShapeTemplate template)
        {
            Rect previewRect = GUILayoutUtility.GetRect(65, 40);
            EditorGUI.DrawRect(previewRect, new Color(0.2f, 0.2f, 0.2f));
            if (template?.Offsets == null || template.Offsets.Length == 0) return;

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var offset in template.Offsets)
            {
                minX = Mathf.Min(minX, offset.x); minY = Mathf.Min(minY, offset.y);
                maxX = Mathf.Max(maxX, offset.x); maxY = Mathf.Max(maxY, offset.y);
            }

            int width = maxX - minX + 1, height = maxY - minY + 1;
            float cellSize = Mathf.Min(previewRect.width / width, previewRect.height / height, PreviewCellSize);
            float startX = previewRect.x + (previewRect.width - width * cellSize) / 2;
            float startY = previewRect.y + (previewRect.height - height * cellSize) / 2;

            for (int i = 0; i < template.Offsets.Length; i++)
            {
                var offset = template.Offsets[i];
                int displayX = offset.x - minX, displayY = maxY - offset.y;
                Rect cellRect = new Rect(startX + displayX * cellSize, startY + displayY * cellSize, cellSize - 1, cellSize - 1);
                EditorGUI.DrawRect(cellRect, Color.white);
            }
        }

        private void CalculateEditGridSize(ShapeTemplate template)
        {
            if (template?.Offsets == null || template.Offsets.Length == 0) { editGridWidth = 5; editGridHeight = 5; return; }
            int maxX = 0, maxY = 0;
            foreach (var offset in template.Offsets) { maxX = Mathf.Max(maxX, offset.x + 1); maxY = Mathf.Max(maxY, offset.y + 1); }
            editGridWidth = Mathf.Max(5, maxX + 1);
            editGridHeight = Mathf.Max(5, maxY + 1);
        }

        private void DrawTemplateEditor()
        {
            if (selectedTemplateIndex < 0 || shapeLibrary.Templates == null || selectedTemplateIndex >= shapeLibrary.Templates.Length)
            {
                EditorGUILayout.HelpBox("选择一个模板进行编辑", MessageType.Info);
                return;
            }

            var template = shapeLibrary.Templates[selectedTemplateIndex];
            if (template == null) { shapeLibrary.Templates[selectedTemplateIndex] = new ShapeTemplate(); template = shapeLibrary.Templates[selectedTemplateIndex]; }

            EditorGUILayout.LabelField($"编辑模板: {template.TemplateId}", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // 基本属性
            EditorGUI.BeginChangeCheck();
            string newId = EditorGUILayout.TextField("模板ID", template.TemplateId);
            string newName = EditorGUILayout.TextField("显示名称", template.TemplateName);
            Vector2Int newPivot = EditorGUILayout.Vector2IntField("锚点", template.Pivot);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(shapeLibrary, "Edit Template");
                template.TemplateId = newId; template.TemplateName = newName; template.Pivot = newPivot;
                EditorUtility.SetDirty(shapeLibrary);
            }

            EditorGUILayout.Space(5);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("编辑网格:", GUILayout.Width(60));
            editGridWidth = EditorGUILayout.IntSlider(editGridWidth, 1, MaxGridSize);
            EditorGUILayout.LabelField("x", GUILayout.Width(15));
            editGridHeight = EditorGUILayout.IntSlider(editGridHeight, 1, MaxGridSize);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.HelpBox("左键绘制，右键擦除，中键设置锚点", MessageType.None);
            DrawEditGrid(template);
            EditorGUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("清空")) { Undo.RecordObject(shapeLibrary, "Clear"); template.Offsets = new Vector2Int[0]; EditorUtility.SetDirty(shapeLibrary); }
            if (GUILayout.Button("居中")) CenterTemplate(template);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawEditGrid(ShapeTemplate template)
        {
            float totalWidth = editGridWidth * (CellSize + Spacing);
            float totalHeight = editGridHeight * (CellSize + Spacing);
            Rect gridRect = GUILayoutUtility.GetRect(totalWidth, totalHeight);
            gridRect.x += (EditorGUIUtility.currentViewWidth - totalWidth) / 2 - 20;
            EditorGUI.DrawRect(new Rect(gridRect.x - 2, gridRect.y - 2, totalWidth + 4, totalHeight + 4), new Color(0.15f, 0.15f, 0.15f));

            // 创建位置到索引的映射
            HashSet<Vector2Int> offsetSet = new HashSet<Vector2Int>();
            if (template.Offsets != null)
            {
                foreach (var offset in template.Offsets)
                    offsetSet.Add(offset);
            }

            Event e = Event.current;
            if (e.type == EventType.MouseDown && gridRect.Contains(e.mousePosition))
            {
                if (e.button == 0) { isPainting = true; isErasing = false; paintedThisStroke.Clear(); e.Use(); }
                else if (e.button == 1) { isPainting = false; isErasing = true; paintedThisStroke.Clear(); e.Use(); }
            }
            if (e.type == EventType.MouseUp) { if (e.button == 0) isPainting = false; if (e.button == 1) isErasing = false; paintedThisStroke.Clear(); }

            for (int y = editGridHeight - 1; y >= 0; y--)
            {
                for (int x = 0; x < editGridWidth; x++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    int displayY = editGridHeight - 1 - y;
                    Rect cellRect = new Rect(gridRect.x + x * (CellSize + Spacing), gridRect.y + displayY * (CellSize + Spacing), CellSize, CellSize);

                    bool hasBlock = offsetSet.Contains(pos);
                    Color cellColor = hasBlock ? Color.white : new Color(0.4f, 0.4f, 0.4f);

                    // 锚点高亮
                    if (pos == template.Pivot)
                        EditorGUI.DrawRect(new Rect(cellRect.x - 2, cellRect.y - 2, cellRect.width + 4, cellRect.height + 4), Color.yellow);

                    bool isHovered = cellRect.Contains(e.mousePosition);
                    EditorGUI.DrawRect(cellRect, cellColor);
                    if (isHovered)
                    {
                        Color hoverColor = isPainting ? new Color(0.5f, 0.8f, 0.5f, 0.5f) : isErasing ? new Color(0.8f, 0.5f, 0.5f, 0.5f) : new Color(0.6f, 0.6f, 0.6f, 0.3f);
                        EditorGUI.DrawRect(cellRect, hoverColor);
                    }

                    // 锚点标记
                    if (pos == template.Pivot)
                    {
                        float ms = 6f;
                        EditorGUI.DrawRect(new Rect(cellRect.x + (cellRect.width - ms) / 2, cellRect.y + (cellRect.height - ms) / 2, ms, ms), Color.red);
                    }

                    // 笔刷操作
                    if (isHovered && !paintedThisStroke.Contains(pos))
                    {
                        if (isPainting && !hasBlock) { AddBlockAt(template, pos); paintedThisStroke.Add(pos); Repaint(); }
                        else if (isErasing && hasBlock) { RemoveBlockAt(template, pos); paintedThisStroke.Add(pos); Repaint(); }
                        else if (e.type == EventType.MouseDown && e.button == 2) { Undo.RecordObject(shapeLibrary, "Set Pivot"); template.Pivot = pos; EditorUtility.SetDirty(shapeLibrary); e.Use(); }
                    }
                }
            }
            if (isPainting || isErasing) Repaint();
        }

        private void AddBlockAt(ShapeTemplate template, Vector2Int pos)
        {
            Undo.RecordObject(shapeLibrary, "Add Block");
            var offsets = template.Offsets != null ? new List<Vector2Int>(template.Offsets) : new List<Vector2Int>();
            if (!offsets.Contains(pos))
                offsets.Add(pos);
            template.Offsets = offsets.ToArray();
            EditorUtility.SetDirty(shapeLibrary);
        }

        private void RemoveBlockAt(ShapeTemplate template, Vector2Int pos)
        {
            Undo.RecordObject(shapeLibrary, "Remove Block");
            if (template.Offsets == null) return;
            var offsets = new List<Vector2Int>(template.Offsets);
            offsets.Remove(pos);
            template.Offsets = offsets.ToArray();
            EditorUtility.SetDirty(shapeLibrary);
        }

        private void CenterTemplate(ShapeTemplate template)
        {
            if (template.Offsets == null || template.Offsets.Length == 0) return;
            Undo.RecordObject(shapeLibrary, "Center Template");
            int minX = int.MaxValue, minY = int.MaxValue;
            foreach (var offset in template.Offsets) { minX = Mathf.Min(minX, offset.x); minY = Mathf.Min(minY, offset.y); }
            for (int i = 0; i < template.Offsets.Length; i++)
                template.Offsets[i] = new Vector2Int(template.Offsets[i].x - minX, template.Offsets[i].y - minY);
            template.Pivot = new Vector2Int(Mathf.Max(0, template.Pivot.x - minX), Mathf.Max(0, template.Pivot.y - minY));
            EditorUtility.SetDirty(shapeLibrary);
        }

        private void AddNewTemplate()
        {
            Undo.RecordObject(shapeLibrary, "Add Template");
            var templates = shapeLibrary.Templates != null ? new List<ShapeTemplate>(shapeLibrary.Templates) : new List<ShapeTemplate>();
            int newIndex = templates.Count + 1;
            templates.Add(new ShapeTemplate { TemplateId = $"Shape_{newIndex}", TemplateName = $"形状 {newIndex}", Offsets = new Vector2Int[] { Vector2Int.zero }, Pivot = Vector2Int.zero });
            shapeLibrary.Templates = templates.ToArray();
            selectedTemplateIndex = templates.Count - 1;
            EditorUtility.SetDirty(shapeLibrary);
        }

        private void RemoveTemplate(int index)
        {
            Undo.RecordObject(shapeLibrary, "Remove Template");
            var templates = new List<ShapeTemplate>(shapeLibrary.Templates);
            templates.RemoveAt(index);
            shapeLibrary.Templates = templates.ToArray();
            if (selectedTemplateIndex >= templates.Count) selectedTemplateIndex = templates.Count - 1;
            EditorUtility.SetDirty(shapeLibrary);
        }

        private void ShowCommonShapesMenu()
        {
            GenericMenu menu = new GenericMenu();
            // I形变体
            menu.AddItem(new GUIContent("I形/I_H (横)"), false, () => AddCommonShape("I_H", new Vector2Int[] { new(0,0), new(1,0), new(2,0), new(3,0) }));
            menu.AddItem(new GUIContent("I形/I_V (竖)"), false, () => AddCommonShape("I_V", new Vector2Int[] { new(0,0), new(0,1), new(0,2), new(0,3) }));
            // O形
            menu.AddItem(new GUIContent("O形/O"), false, () => AddCommonShape("O", new Vector2Int[] { new(0,0), new(1,0), new(0,1), new(1,1) }));
            // T形变体
            menu.AddItem(new GUIContent("T形/T_0"), false, () => AddCommonShape("T_0", new Vector2Int[] { new(0,0), new(1,0), new(2,0), new(1,1) }));
            menu.AddItem(new GUIContent("T形/T_90"), false, () => AddCommonShape("T_90", new Vector2Int[] { new(0,0), new(0,1), new(0,2), new(1,1) }));
            menu.AddItem(new GUIContent("T形/T_180"), false, () => AddCommonShape("T_180", new Vector2Int[] { new(1,0), new(0,1), new(1,1), new(2,1) }));
            menu.AddItem(new GUIContent("T形/T_270"), false, () => AddCommonShape("T_270", new Vector2Int[] { new(1,0), new(1,1), new(1,2), new(0,1) }));
            // L形变体
            menu.AddItem(new GUIContent("L形/L_0"), false, () => AddCommonShape("L_0", new Vector2Int[] { new(0,0), new(0,1), new(0,2), new(1,0) }));
            menu.AddItem(new GUIContent("L形/L_90"), false, () => AddCommonShape("L_90", new Vector2Int[] { new(0,0), new(0,1), new(1,1), new(2,1) }));
            menu.AddItem(new GUIContent("L形/L_180"), false, () => AddCommonShape("L_180", new Vector2Int[] { new(0,2), new(1,0), new(1,1), new(1,2) }));
            menu.AddItem(new GUIContent("L形/L_270"), false, () => AddCommonShape("L_270", new Vector2Int[] { new(0,0), new(1,0), new(2,0), new(2,1) }));
            // J形变体
            menu.AddItem(new GUIContent("J形/J_0"), false, () => AddCommonShape("J_0", new Vector2Int[] { new(1,0), new(1,1), new(1,2), new(0,0) }));
            menu.AddItem(new GUIContent("J形/J_90"), false, () => AddCommonShape("J_90", new Vector2Int[] { new(0,0), new(1,0), new(2,0), new(2,1) }));
            menu.AddItem(new GUIContent("J形/J_180"), false, () => AddCommonShape("J_180", new Vector2Int[] { new(0,0), new(0,1), new(0,2), new(1,2) }));
            menu.AddItem(new GUIContent("J形/J_270"), false, () => AddCommonShape("J_270", new Vector2Int[] { new(0,0), new(0,1), new(1,1), new(2,1) }));
            // S形变体
            menu.AddItem(new GUIContent("S形/S_H"), false, () => AddCommonShape("S_H", new Vector2Int[] { new(1,0), new(2,0), new(0,1), new(1,1) }));
            menu.AddItem(new GUIContent("S形/S_V"), false, () => AddCommonShape("S_V", new Vector2Int[] { new(0,0), new(0,1), new(1,1), new(1,2) }));
            // Z形变体
            menu.AddItem(new GUIContent("Z形/Z_H"), false, () => AddCommonShape("Z_H", new Vector2Int[] { new(0,0), new(1,0), new(1,1), new(2,1) }));
            menu.AddItem(new GUIContent("Z形/Z_V"), false, () => AddCommonShape("Z_V", new Vector2Int[] { new(1,0), new(0,1), new(1,1), new(0,2) }));
            menu.AddSeparator("");
            // 小L形变体
            menu.AddItem(new GUIContent("小L形/SmallL_0"), false, () => AddCommonShape("SmallL_0", new Vector2Int[] { new(0,0), new(0,1), new(1,0) }));
            menu.AddItem(new GUIContent("小L形/SmallL_90"), false, () => AddCommonShape("SmallL_90", new Vector2Int[] { new(0,0), new(1,0), new(1,1) }));
            menu.AddItem(new GUIContent("小L形/SmallL_180"), false, () => AddCommonShape("SmallL_180", new Vector2Int[] { new(0,1), new(1,0), new(1,1) }));
            menu.AddItem(new GUIContent("小L形/SmallL_270"), false, () => AddCommonShape("SmallL_270", new Vector2Int[] { new(0,0), new(0,1), new(1,1) }));
            menu.AddSeparator("");
            // 基础形状
            menu.AddItem(new GUIContent("基础/Single"), false, () => AddCommonShape("Single", new Vector2Int[] { new(0,0) }));
            menu.AddItem(new GUIContent("基础/H2"), false, () => AddCommonShape("H2", new Vector2Int[] { new(0,0), new(1,0) }));
            menu.AddItem(new GUIContent("基础/V2"), false, () => AddCommonShape("V2", new Vector2Int[] { new(0,0), new(0,1) }));
            menu.AddItem(new GUIContent("基础/H3"), false, () => AddCommonShape("H3", new Vector2Int[] { new(0,0), new(1,0), new(2,0) }));
            menu.AddItem(new GUIContent("基础/V3"), false, () => AddCommonShape("V3", new Vector2Int[] { new(0,0), new(0,1), new(0,2) }));
            menu.ShowAsContext();
        }

        private void AddCommonShape(string id, Vector2Int[] offsets)
        {
            Undo.RecordObject(shapeLibrary, "Add Common Shape");
            var templates = shapeLibrary.Templates != null ? new List<ShapeTemplate>(shapeLibrary.Templates) : new List<ShapeTemplate>();
            foreach (var t in templates) if (t.TemplateId == id) { EditorUtility.DisplayDialog("提示", $"模板 '{id}' 已存在", "确定"); return; }
            templates.Add(new ShapeTemplate { TemplateId = id, TemplateName = id, Offsets = offsets, Pivot = Vector2Int.zero });
            shapeLibrary.Templates = templates.ToArray();
            selectedTemplateIndex = templates.Count - 1;
            EditorUtility.SetDirty(shapeLibrary);
        }
    }
}
