using System;
using System.Collections.Generic;

namespace MechanicPuzzle.Shared
{
	[Serializable]
	public class MechanicLevelConfig
	{
		public int version = 1;

		public MechanicTargetConfig target = new MechanicTargetConfig();

		public List<List<List<int>>> board = MechanicBoardFactory.CreateEmptyBoard();

		public int stepCount = 30;

		public List<MechanicCurtainConfig> curtains = new List<MechanicCurtainConfig>();

		public List<MechanicBlockGroupScatterConfig> blockGroupScatters = new List<MechanicBlockGroupScatterConfig>();

		public List<List<List<int>>> blockQueue = new List<List<List<int>>>();
	}
}
