using System;
using System.Linq;
using UnityEngine;

namespace ChristmasBlockBlast
{
	public sealed class GameFlowController : MonoBehaviour
	{
		public ChristmasBlockBlastConfig Config;

		public ChristmasAssetCatalog Art;

		private PieceGenerator generator;

		private GameUIController view;

		public BoardController Board { get; private set; }

		public PieceData[] Tray { get; private set; }

		public CollectTargetController Targets { get; private set; }

		public ComboController Combo { get; private set; }

		public bool Ended { get; private set; }

		public bool Won { get; private set; }

		private void Start()
		{
			view = GetComponent<GameUIController>();
			view.Initialize(this);
			Restart();
		}

		public void Restart()
		{
			if (!Config || !Art)
			{
				throw new InvalidOperationException("Christmas config and original asset catalog are required");
			}
			System.Random random = new System.Random();
			int first = (Config.RandomTargetItems ? random.Next(8) : Config.FirstTargetItem);
			int second = (Config.RandomTargetItems ? random.Next(7) : Config.SecondTargetItem);
			if (Config.RandomTargetItems && second >= first)
			{
				second++;
			}
			if (first == second)
			{
				second = (first + 1) % 8;
			}
			Targets = new CollectTargetController(first, second, Config.RequiredCount(0), Config.RequiredCount(1));
			Board = new BoardController();
			Board.Prefill();
			Combo = new ComboController();
			generator = new PieceGenerator(Board, random);
			Tray = generator.GenerateTray(Targets.ItemIds);
			bool ended = (Won = false);
			Ended = ended;
			view.ResetView();
		}

		private void Update()
		{
			if (Combo != null)
			{
				Combo.Tick(Time.unscaledTimeAsDouble);
			}
		}

		public bool TryPlace(int slot, int x, int y)
		{
			if (Ended || slot < 0 || slot >= 3 || Tray[slot] == null)
			{
				return false;
			}
			PieceData piece = Tray[slot];
			if (!Board.Place(piece, x, y))
			{
				return false;
			}
			Tray[slot] = null;
			LineClearResult clear = Board.ClearLines();
			if (clear.LineCount > 0)
			{
				Board.AddScore(Combo.Clear(Time.unscaledTimeAsDouble));
			}
			foreach (int item in clear.CollectedItems)
			{
				Targets.Collect(item);
			}
			if (Targets.Complete)
			{
				Won = true;
				Ended = true;
			}
			else
			{
				if (Tray.All((PieceData p) => p == null))
				{
					Tray = generator.GenerateTray(Targets.ItemIds);
				}
				if (Board.IsGameOver(Tray))
				{
					Ended = true;
				}
			}
			view.Placed(piece, x, y, clear);
			return true;
		}
	}
}
