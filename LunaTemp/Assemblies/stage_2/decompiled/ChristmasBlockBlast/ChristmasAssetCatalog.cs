using System;
using Spine.Unity;
using UnityEngine;

namespace ChristmasBlockBlast
{
	public sealed class ChristmasAssetCatalog : ScriptableObject
	{
		public Sprite[] Sprites;

		public AudioClip[] Sounds;

		public SkeletonDataAsset[] Skeletons;

		public Material SpineMaterial;

		public Material FlowLightMaterial;

		public static readonly string[] ItemNames = new string[8] { "Icon_CandyCane", "Icon_ChristmasStocking", "Icon_GiftBox", "Icon_Snowman", "Icon_ChristmasTree", "Icon_Bell", "Icon_Reindeer", "Icon_GingerbreadMan" };

		public Sprite Sprite(string name)
		{
			return Array.Find(Sprites, (Sprite s) => (bool)s && s.name == name);
		}

		public AudioClip Sound(string name)
		{
			return Array.Find(Sounds, (AudioClip s) => (bool)s && s.name == name);
		}

		public SkeletonDataAsset Skeleton(string name)
		{
			return Array.Find(Skeletons, (SkeletonDataAsset s) => (bool)s && s.name.Contains(name));
		}
	}
}
