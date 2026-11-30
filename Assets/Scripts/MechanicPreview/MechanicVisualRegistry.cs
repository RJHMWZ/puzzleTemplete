using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
    [CreateAssetMenu(fileName = "MechanicVisualRegistry", menuName = "Mechanic/Visual Registry")]
    public class MechanicVisualRegistry : ScriptableObject
    {
        public List<MechanicVisualBinding> bindings = new List<MechanicVisualBinding>();
        [NonSerialized] private Dictionary<long, MechanicVisualBinding> runtimeBindingLookup;
        [NonSerialized] private int runtimeBindingSourceCount = -1;

        public bool TryGetBinding(int type, int variant, out MechanicVisualBinding binding)
        {
#if UNITY_EDITOR
            // Inspectors can edit type/variant values without changing the list
            // count. Keep edit-time lookup live; Play Mode and Luna use the
            // allocation-free cache below.
            if (!Application.isPlaying)
            {
                return TryGetBindingLinear(type, variant, out binding);
            }
#endif
            EnsureRuntimeBindingLookup();
            return runtimeBindingLookup.TryGetValue(MakeBindingKey(type, variant), out binding);
        }

        private bool TryGetBindingLinear(int type, int variant, out MechanicVisualBinding binding)
        {
            if (bindings != null)
            {
                foreach (var item in bindings)
                {
                    if (item != null && item.Matches(type, variant))
                    {
                        binding = item;
                        return true;
                    }
                }
            }

            binding = null;
            return false;
        }

        private void EnsureRuntimeBindingLookup()
        {
            int sourceCount = bindings?.Count ?? 0;
            if (runtimeBindingLookup != null && runtimeBindingSourceCount == sourceCount)
            {
                return;
            }

            if (runtimeBindingLookup == null)
            {
                runtimeBindingLookup = new Dictionary<long, MechanicVisualBinding>(sourceCount);
            }
            else
            {
                runtimeBindingLookup.Clear();
            }

            runtimeBindingSourceCount = sourceCount;
            if (bindings == null)
            {
                return;
            }

            for (int i = 0; i < bindings.Count; i++)
            {
                MechanicVisualBinding item = bindings[i];
                if (item == null)
                {
                    continue;
                }

                long key = MakeBindingKey(item.type, item.variant);
                if (!runtimeBindingLookup.ContainsKey(key))
                {
                    // Preserve the old linear lookup's first-match behavior if
                    // an asset accidentally contains duplicate bindings.
                    runtimeBindingLookup.Add(key, item);
                }
            }
        }

        private static long MakeBindingKey(int type, int variant)
        {
            return ((long)type << 32) | (uint)variant;
        }
    }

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
                foreach (var item in hpStates)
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
