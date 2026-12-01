using System;
using System.Collections.Generic;
using UnityEngine;

namespace MechanicPuzzle.Preview
{
	[CreateAssetMenu(fileName = "MechanicVisualRegistry", menuName = "Mechanic/Visual Registry")]
	public class MechanicVisualRegistry : ScriptableObject
	{
		public List<MechanicVisualBinding> bindings = new List<MechanicVisualBinding>();

		[NonSerialized]
		private Dictionary<long, MechanicVisualBinding> runtimeBindingLookup;

		[NonSerialized]
		private int runtimeBindingSourceCount = -1;

		public bool TryGetBinding(int type, int variant, out MechanicVisualBinding binding)
		{
			EnsureRuntimeBindingLookup();
			return runtimeBindingLookup.TryGetValue(MakeBindingKey(type, variant), out binding);
		}

		private bool TryGetBindingLinear(int type, int variant, out MechanicVisualBinding binding)
		{
			if (bindings != null)
			{
				foreach (MechanicVisualBinding item in bindings)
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
				if (item != null)
				{
					long key = MakeBindingKey(item.type, item.variant);
					if (!runtimeBindingLookup.ContainsKey(key))
					{
						runtimeBindingLookup.Add(key, item);
					}
				}
			}
		}

		private static long MakeBindingKey(int type, int variant)
		{
			return ((long)type << 32) | (uint)variant;
		}
	}
}
