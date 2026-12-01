using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	[Serializable]
	public class MechanicVisualBinding
	{
		public int type;

		public int variant;

		public string blockTypeId;

		public Sprite boardSprite;

		public Sprite backgroundSprite;

		public Sprite contentSprite;

		public Sprite goalSprite;

		public Sprite flySprite;

		public GameObject spinePrefab;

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

		public GameObject stateChangeParticlePrefab;

		public GameObject dieParticlePrefab;

		public GameObject itemDieParticlePrefab;

		public GameObject collectionGetParticlePrefab;

		public GameObject deathEventParticlePrefab;

		public string deathParticleEventName;

		public string particleAnchorBoneName;

		public float particleDuration = 2f;

		public Vector2 particleOffset;

		public float particleScale = 1f;

		public bool stateChangeAsOverlayEffect;

		public bool loopIdle = true;

		public List<MechanicHpVisualState> hpStates = new List<MechanicHpVisualState>();

		public bool isMultiCell;

		public int width = 1;

		public int height = 1;

		public bool isOverlay;

		public bool Matches(int targetType, int targetVariant)
		{
			return type == targetType && variant == targetVariant;
		}

		public bool TryGetHpState(int hp, out MechanicHpVisualState state)
		{
			if (hpStates != null)
			{
				foreach (MechanicHpVisualState item in hpStates)
				{
					if (item != null && item.hp == hp)
					{
						state = item;
						return true;
					}
				}
			}
			state = null;
			return false;
		}
	}
}
