using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Spine.Unity;

namespace ChristmasBlockBlast.Editor
{
    // Invoked explicitly through Unity MCP. Never runs automatically on import.
    public static class ChristmasSceneBuilder
    {
        private const string Root = "Assets/ChristmasBlockBlast/";
        public static string Build()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop play mode before building");
            if (File.Exists("Assets/Scenes/ChristmasBlockBlast.unity")) throw new InvalidOperationException("Scene exists; refusing to overwrite");
            foreach (string path in Directory.GetFiles(Root + "Art", "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
            var catalog = AssetDatabase.LoadAssetAtPath<ChristmasAssetCatalog>(Root + "Config/OriginalAssets.asset");
            if (!catalog) { catalog = ScriptableObject.CreateInstance<ChristmasAssetCatalog>(); AssetDatabase.CreateAsset(catalog, Root + "Config/OriginalAssets.asset"); }
            var sprites = Directory.GetFiles(Root + "Art", "*.png").Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p)).Where(p => p).ToList();
            var digits = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/current.png");
            for (int i = 0; i < 10; i++)
            {
                var sprite = Sprite.Create(digits, new Rect(i * 58, 0, 58, 85), new Vector2(.5f, .5f), 100);
                sprite.name = "Digit_" + i; AssetDatabase.AddObjectToAsset(sprite, catalog); sprites.Add(sprite);
            }
            catalog.Sprites = sprites.ToArray();
            catalog.Sounds = Directory.GetFiles(Root + "Audio", "*.mp3").Select(p => AssetDatabase.LoadAssetAtPath<AudioClip>(p)).ToArray();
            string[] names = { "playgame_elimination", "gameplay_combo_054", "gameplay_word_054", "gameplay_clear_unbelievable_054" };
            var skeletons = new System.Collections.Generic.List<SkeletonDataAsset>();
            foreach (string name in names)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Animations/" + name + ".png");
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
                importer.mipmapEnabled = false; importer.alphaIsTransparency = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 4096; importer.SaveAndReimport();
                var material = new Material(Shader.Find("Spine/Skeleton")); material.name = name; material.mainTexture = texture;
                material.SetFloat("_StraightAlphaInput", 1); material.EnableKeyword("_STRAIGHT_ALPHA_INPUT");
                AssetDatabase.CreateAsset(material, Root + "Materials/" + name + ".mat");
                var atlas = SpineAtlasAsset.CreateRuntimeInstance(AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Animations/" + name + ".atlas.txt"), new[] { material }, true);
                AssetDatabase.CreateAsset(atlas, Root + "Animations/" + name + "_Atlas.asset");
                var file = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Animations/" + name + (name == "playgame_elimination" ? ".json" : ".skel.bytes"));
                // SkeletonGraphic multiplies mesh vertices by Canvas.referencePixelsPerUnit (100).
                // Original Laya coordinates are pixels, so use the standard 0.01 Unity import scale.
                var skeleton = SkeletonDataAsset.CreateRuntimeInstance(file, atlas, true, .01f);
                skeleton.name = name; AssetDatabase.CreateAsset(skeleton, Root + "Animations/" + name + "_SkeletonData.asset");
                if (skeleton.GetSkeletonData(false) == null) throw new InvalidOperationException("Invalid original Spine: " + name);
                skeletons.Add(skeleton);
            }
            catalog.Skeletons = skeletons.ToArray();
            catalog.SpineMaterial = new Material(Shader.Find("Spine/SkeletonGraphic"));
            catalog.SpineMaterial.SetFloat("_StraightAlphaInput", 1); catalog.SpineMaterial.EnableKeyword("_STRAIGHT_ALPHA_INPUT");
            AssetDatabase.CreateAsset(catalog.SpineMaterial, Root + "Materials/SpineGraphic.mat");
            var config = ScriptableObject.CreateInstance<ChristmasBlockBlastConfig>();
            AssetDatabase.CreateAsset(config, Root + "Config/ChristmasBlockBlastConfig.asset");
            // Open a separate empty scene additively, preserving all original in-memory scenes.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var camera = new GameObject("ChristmasCamera", typeof(Camera), typeof(AudioListener)); camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = new Color(.1f, .2f, .15f);
            var root = new GameObject("ChristmasBlockBlast");
            var flow = root.AddComponent<GameFlowController>(); flow.Config = config; flow.Art = catalog;
            var view = root.AddComponent<GameUIController>();
            var serializedView = new SerializedObject(view);
            serializedView.FindProperty("font").objectReferenceValue = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            serializedView.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/ChristmasBlockBlast.prefab");
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/ChristmasBlockBlast.unity");
            return "Created isolated scene, config, catalog, prefab; 4 original Spine skeletons validated";
        }
    }
}
