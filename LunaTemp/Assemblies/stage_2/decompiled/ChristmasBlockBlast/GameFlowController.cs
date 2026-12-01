using System;
using System.Linq;
using BlockPuzzle.Systems;
using Luna.Unity;
using UnityEngine;

namespace ChristmasBlockBlast
{
	public sealed class GameFlowController : MonoBehaviour
	{
		public ChristmasBlockBlastConfig Config;

		public ChristmasAssetCatalog Art;

		[Min(0f)]
		[Tooltip("0 沿用关卡配置；正整数覆盖左侧收集目标数量，开局和重开时读取。")]
		[LunaPlaygroundField("左侧收集目标数量（0沿用关卡）", 60, "Collection Settings", false, null)]
		public int FirstTargetCountOverride;

		[Min(0f)]
		[Tooltip("0 沿用关卡配置；正整数覆盖右侧收集目标数量，开局和重开时读取。")]
		[LunaPlaygroundField("右侧收集目标数量（0沿用关卡）", 61, "Collection Settings", false, null)]
		public int SecondTargetCountOverride;

		[LunaPlaygroundField("输出收集打点日志", 62, "Collection Settings", false, null)]
		public bool AnalyticsDebugLog;

		private PieceGenerator generator;

		private GameUIController view;

		private IvyPlayableAnalytics analytics;

		private double analyticsTotal;

		private int lastCtaFrame = int.MinValue;

		public BoardController Board { get; private set; }

		public PieceData[] Tray { get; private set; }

		public CollectTargetController Targets { get; private set; }

		public ComboController Combo { get; private set; }

		public bool Ended { get; private set; }

		public bool Won { get; private set; }

		public IvyPlayableAnalytics Analytics => analytics ?? (analytics = new IvyPlayableAnalytics());

		public int RequiredTargetCount(int slot)
		{
			int count = ((slot == 0) ? FirstTargetCountOverride : SecondTargetCountOverride);
			return (count > 0) ? count : Config.RequiredCount(slot);
		}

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
			Targets = new CollectTargetController(first, second, RequiredTargetCount(0), RequiredTargetCount(1));
			analyticsTotal = (double)Targets.Remaining[0] + (double)Targets.Remaining[1];
			Analytics.BeginRound();
			Analytics.DebugLog = AnalyticsDebugLog;
			Analytics.Configure(IvyAnalyticsProgressMode.CollectionGoals, analyticsTotal);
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

		public void NotifyTargetPickup()
		{
			Analytics.IvyChallengeStarted();
		}

		public void OnCtaClicked()
		{
			if (lastCtaFrame != Time.frameCount)
			{
				lastCtaFrame = Time.frameCount;
				Analytics.IvyCtaClicked();
				Analytics.StopChallenge();
				Playable.InstallFullGame();
				LifeCycle.GameEnded();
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
			Analytics.RecordPlacement();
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
			Analytics.UpdateProgress(analyticsTotal - (double)Targets.Remaining[0] - (double)Targets.Remaining[1]);
			if (Ended)
			{
				if (Won)
				{
					Analytics.IvyChallengeSolved();
				}
				else
				{
					Analytics.IvyChallengeFailed();
				}
			}
			view.Placed(piece, x, y, clear);
			return true;
		}
	}
}
