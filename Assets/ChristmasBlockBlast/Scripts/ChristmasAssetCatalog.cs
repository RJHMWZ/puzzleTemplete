using System;
using UnityEngine;
using Spine.Unity;

namespace ChristmasBlockBlast
{
    public sealed class ChristmasAssetCatalog : ScriptableObject
    {
        public Sprite[] Sprites;
        public AudioClip[] Sounds;
        public SkeletonDataAsset[] Skeletons;
        public Material SpineMaterial;
        public Material FlowLightMaterial;
        public Sprite Sprite(string name) => Array.Find(Sprites, s => s && s.name == name);
        public AudioClip Sound(string name) => Array.Find(Sounds, s => s && s.name == name);
        public SkeletonDataAsset Skeleton(string name) => Array.Find(Skeletons, s => s && s.name.Contains(name));
        public static readonly string[] ItemNames = { "Icon_CandyCane", "Icon_ChristmasStocking", "Icon_GiftBox", "Icon_Snowman", "Icon_ChristmasTree", "Icon_Bell", "Icon_Reindeer", "Icon_GingerbreadMan" };
    }
}
