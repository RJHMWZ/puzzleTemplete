using System;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	[Serializable]
	public class MechanicHpVisualState
	{
		public int hp;

		public Sprite boardSprite;

		public Sprite contentSprite;

		public Sprite goalSprite;

		public Sprite flySprite;

		public GameObject spinePrefab;

		public bool overridePreserveSpineAspect;

		public bool preserveSpineAspect;

		public Vector2 spineScale = Vector2.one;

		public Vector2 spineOffset;

		public string anchorBoneName;

		public string idleAnimation;

		public string idleLayerAnimations;

		public string stateChangeAnimation;

		public string blockedHitAnimation;

		public string clickAnimation;

		public string clickOverlayEffectAnimation;

		public string previewTipAnimation;

		public string flyAnimation;

		public GameObject collectionEffectSpinePrefab;

		public string collectionShowAnimation;

		public string collectionFlyAnimation;

		public string collectionGetAnimation;

		public string landAnimation;

		public string flyStartBoneName;

		public string fallStartAnimation;

		public string fallLoopAnimation;

		public string fallLandAnimation;

		public string relocateAnimation;

		public string relocateSwitchEvent;

		public string dieAnimation;

		public string dieNoDestroyAnimation;

		public bool stateChangeAsOverlayEffect;

		public bool loopIdle = true;
	}
}
