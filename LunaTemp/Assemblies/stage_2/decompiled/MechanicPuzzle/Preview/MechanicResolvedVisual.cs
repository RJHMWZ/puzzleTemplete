using UnityEngine;

namespace MechanicPuzzle.Preview
{
	public struct MechanicResolvedVisual
	{
		public Sprite sprite;

		public Sprite backgroundSprite;

		public Sprite contentSprite;

		public GameObject spinePrefab;

		public bool preserveSpineAspect;

		public Vector2 spineScale;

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

		public GameObject stateChangeParticlePrefab;

		public GameObject dieParticlePrefab;

		public GameObject itemDieParticlePrefab;

		public GameObject collectionGetParticlePrefab;

		public GameObject deathEventParticlePrefab;

		public string deathParticleEventName;

		public string particleAnchorBoneName;

		public float particleDuration;

		public Vector2 particleOffset;

		public float particleScale;

		public bool stateChangeAsOverlayEffect;

		public bool loopIdle;

		public string blockTypeId;

		public int width;

		public int height;

		public bool isOverlay;

		public bool isMultiCell;
	}
}
