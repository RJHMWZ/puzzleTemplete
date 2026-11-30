using UnityEngine;
using UnityEditor;
using BlockPuzzle.Views;

namespace BlockPuzzle.Editor
{
    [CustomEditor(typeof(OrientationActiveSwitcher))]
    public class OrientationActiveSwitcherEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            
            EditorGUILayout.Space(10);
            
            var switcher = (OrientationActiveSwitcher)target;
            
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("记录为横屏布局", GUILayout.Height(30)))
            {
                switcher.RecordAsLandscape();
                EditorUtility.SetDirty(target);
            }
            
            if (GUILayout.Button("记录为竖屏布局", GUILayout.Height(30)))
            {
                switcher.RecordAsPortrait();
                EditorUtility.SetDirty(target);
            }
            
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.Space(5);
            
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("预览横屏", GUILayout.Height(25)))
            {
                switcher.PreviewLandscape();
            }
            
            if (GUILayout.Button("预览竖屏", GUILayout.Height(25)))
            {
                switcher.PreviewPortrait();
            }
            
            EditorGUILayout.EndHorizontal();
        }
    }
}
