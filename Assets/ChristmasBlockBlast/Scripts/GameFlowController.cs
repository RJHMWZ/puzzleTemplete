using System;
using System.Linq;
using UnityEngine;
using BlockPuzzle.Systems;

namespace ChristmasBlockBlast
{
    public sealed class GameFlowController : MonoBehaviour
    {
        public ChristmasBlockBlastConfig Config;
        public ChristmasAssetCatalog Art;
        [Min(0), Tooltip("0 沿用关卡配置；正整数覆盖左侧收集目标数量，开局和重开时读取。")]
        [LunaPlaygroundField("左侧收集目标数量（0沿用关卡）", 60, "Collection Settings")]
        public int FirstTargetCountOverride;
        [Min(0), Tooltip("0 沿用关卡配置；正整数覆盖右侧收集目标数量，开局和重开时读取。")]
        [LunaPlaygroundField("右侧收集目标数量（0沿用关卡）", 61, "Collection Settings")]
        public int SecondTargetCountOverride;
        [LunaPlaygroundField("输出收集打点日志", 62, "Collection Settings")]
        public bool AnalyticsDebugLog;
        public BoardController Board { get; private set; }
        public PieceData[] Tray { get; private set; }
        public CollectTargetController Targets { get; private set; }
        public ComboController Combo { get; private set; }
        public bool Ended { get; private set; }
        public bool Won { get; private set; }
        private PieceGenerator generator;
        private GameUIController view;
        private IvyPlayableAnalytics analytics;
        private double analyticsTotal;
        private int lastCtaFrame = int.MinValue;
        public IvyPlayableAnalytics Analytics => analytics ?? (analytics = new IvyPlayableAnalytics());

        public int RequiredTargetCount(int slot)
        {
            int count = slot == 0 ? FirstTargetCountOverride : SecondTargetCountOverride;
            return count > 0 ? count : Config.RequiredCount(slot);
        }

        private void Start()
        {
            view = GetComponent<GameUIController>(); view.Initialize(this);
            Restart();
        }
        public void Restart()
        {
            if (!Config || !Art) throw new InvalidOperationException("Christmas config and original asset catalog are required");
            var random = new System.Random();
            int first = Config.RandomTargetItems ? random.Next(8) : Config.FirstTargetItem;
            int second = Config.RandomTargetItems ? random.Next(7) : Config.SecondTargetItem;
            if (Config.RandomTargetItems && second >= first) second++;
            if (first == second) second = (first + 1) % 8;
            Targets = new CollectTargetController(first, second, RequiredTargetCount(0), RequiredTargetCount(1));
            analyticsTotal = (double)Targets.Remaining[0] + Targets.Remaining[1];
            Analytics.BeginRound();
            Analytics.DebugLog = AnalyticsDebugLog;
            Analytics.Configure(IvyAnalyticsProgressMode.CollectionGoals, analyticsTotal);
            Board = new BoardController(); Board.Prefill();
            Combo = new ComboController(); generator = new PieceGenerator(Board, random);
            Tray = generator.GenerateTray(Targets.ItemIds); Ended = Won = false;
            view.ResetView();
        }
        private void Update() { if (Combo != null) Combo.Tick(Time.unscaledTimeAsDouble); }
        public void NotifyTargetPickup() => Analytics.IvyChallengeStarted();

        public void OnCtaClicked()
        {
            if (lastCtaFrame == Time.frameCount) return;
            lastCtaFrame = Time.frameCount;
            Analytics.IvyCtaClicked();
            Analytics.StopChallenge();
            // Match the template's AdSkip chain on every build target. Luna's
            // own SDK supplies the Editor stub and exported store-link routing.
            Luna.Unity.Playable.InstallFullGame();
            Luna.Unity.LifeCycle.GameEnded();
        }
        public bool TryPlace(int slot, int x, int y)
        {
            if (Ended || slot < 0 || slot >= 3 || Tray[slot] == null) return false;
            var piece = Tray[slot];
            if (!Board.Place(piece, x, y)) return false;
            Analytics.RecordPlacement();
            Tray[slot] = null;
            var clear = Board.ClearLines();
            if (clear.LineCount > 0) Board.AddScore(Combo.Clear(Time.unscaledTimeAsDouble));
            // Model results are committed before any presentation work starts.
            foreach (int item in clear.CollectedItems) Targets.Collect(item);
            if (Targets.Complete) { Won = true; Ended = true; }
            else
            {
                if (Tray.All(p => p == null)) Tray = generator.GenerateTray(Targets.ItemIds);
                if (Board.IsGameOver(Tray)) Ended = true;
            }
            // Read the committed model before reporting the real outcome. Excess
            // items and cosmetic flight callbacks never advance this progress.
            Analytics.UpdateProgress(analyticsTotal - Targets.Remaining[0] - Targets.Remaining[1]);
            if (Ended)
            {
                if (Won) Analytics.IvyChallengeSolved();
                else Analytics.IvyChallengeFailed();
            }
            view.Placed(piece, x, y, clear);
            return true;
        }
    }
}
