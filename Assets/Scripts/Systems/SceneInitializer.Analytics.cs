using System;
using UnityEngine;
using Manager;
using MechanicPuzzle.Preview;

namespace BlockPuzzle.Systems
{
    public partial class SceneInitializer
    {
        private IvyPlayableAnalytics playableAnalytics;
        private double analyticsStartingScore;
        private bool analyticsRulesChanged;
        private bool analyticsInvalidWarning;
        private ScoreWinCondition analyticsScoreCondition;
        private int lastAnalyticsCtaFrame = int.MinValue;
        private IvyAnalyticsTimeSource analyticsTimeSource;
        private IvyAnalyticsStepSource analyticsStepSource;
        private int analyticsReadyFrame = -1;

        public IvyPlayableAnalytics Analytics
        {
            get
            {
                EnsureAnalyticsInstance();
                return playableAnalytics;
            }
        }

        // All user-bound downloads use this entry. AdSkip also serves automatic
        // exits, so reporting a click inside AdSkip would misclassify them.
        public void OnCtaClicked()
        {
            if (lastAnalyticsCtaFrame == Time.frameCount) return;
            lastAnalyticsCtaFrame = Time.frameCount;
            IvyPlayableAnalytics.IvyCtaClicked(Analytics);
            AdSkip();
        }

        public void NotifyAnalyticsEndcardVisibility(bool visible)
        {
            EnsureAnalyticsInstance();
            playableAnalytics.EndcardVisibilityChanged(visible);
        }

        private void EnsureAnalyticsInstance()
        {
            if (playableAnalytics == null) playableAnalytics = new IvyPlayableAnalytics();
        }

        private bool AnalyticsSceneIsReady()
        {
            if (!isGameStarted || gameSession == null || gridViews == null
                || gridViews.Count == 0 || interactionController == null) return false;
            var mainView = FindGridViewForSessionIndex(0);
            if (mainView == null || !mainView.isActiveAndEnabled) return false;
            if (!IsChallengeScene()) return true;
            MechanicPreviewBridge bridge = GetComponent<MechanicPreviewBridge>();
            return bridge != null && bridge.IsReady;
        }

        // Re-read the actual runtime rules until the first meaningful pickup.
        // ConfigManager's raw values are not authoritative in ordinary scenes.
        private void RefreshAnalyticsConfiguration()
        {
            if (!AnalyticsSceneIsReady()) return;
            EnsureAnalyticsInstance();
            if (analyticsReadyFrame < 0) analyticsReadyFrame = Time.frameCount;
            if (Time.frameCount > analyticsReadyFrame) playableAnalytics.SceneReady();
            if (playableAnalytics.Ended) return;

            ConfigManager manager = ConfigManager.Instance;
            if (manager == null) return;
            playableAnalytics.DebugLog = manager.AnalyticsDebugLog;
            var mode = (IvyAnalyticsProgressMode)manager.AnalyticsProgressType;
            var timeSource = ResolveTimeSource((IvyAnalyticsTimeSource)manager.AnalyticsTimeSource, timeLimit, autoSkipStep6);
            double total = GetAnalyticsTotal(mode, manager, timeSource);
            if (!playableAnalytics.Started)
            {
                analyticsTimeSource = timeSource;
                analyticsStepSource = (IvyAnalyticsStepSource)manager.AnalyticsStepSource;
                analyticsStartingScore = gameSession.TotalScore;
                playableAnalytics.Configure(mode, total, analyticsStartingScore,
                    manager.AnalyticsUnlimited25, manager.AnalyticsUnlimited50, manager.AnalyticsUnlimited75);
                if (!playableAnalytics.IsConfigured && !analyticsInvalidWarning)
                {
                    analyticsInvalidWarning = true;
                    Debug.LogWarning("[IvyAnalytics] Progress configuration has no valid runtime baseline; progress is disabled until configured. Challenge/CTA reporting remains available.");
                }
                if (playableAnalytics.IsConfigured) analyticsInvalidWarning = false;
                ConfigureAnalyticsScoreWin(mode, manager.AnalyticsTargetScore);
            }
            else if (!analyticsRulesChanged && (!playableAnalytics.MatchesConfiguration(mode, total,
                analyticsStartingScore, manager.AnalyticsUnlimited25, manager.AnalyticsUnlimited50, manager.AnalyticsUnlimited75)
                || (mode == IvyAnalyticsProgressMode.Countdown && analyticsTimeSource != timeSource)
                || (mode == IvyAnalyticsProgressMode.FixedSteps && analyticsStepSource != (IvyAnalyticsStepSource)manager.AnalyticsStepSource)))
            {
                analyticsRulesChanged = true;
                playableAnalytics.InvalidateProgress();
                Debug.LogWarning("[IvyAnalytics] Rules changed during a challenge. Subsequent progress is disabled for this round; reopen the playable to validate the new configuration. No retry was reported.");
            }
        }

        private static double NearestPositiveLimit(double a, double b)
        {
            if (!(a > 0 && a < double.PositiveInfinity)) return b > 0 && b < double.PositiveInfinity ? b : 0;
            if (!(b > 0 && b < double.PositiveInfinity)) return a;
            return Math.Min(a, b);
        }

        private static IvyAnalyticsTimeSource ResolveTimeSource(IvyAnalyticsTimeSource requested, double tailLimit, double storeLimit)
        {
            if (requested != IvyAnalyticsTimeSource.Auto) return requested;
            double first = NearestPositiveLimit(tailLimit, storeLimit);
            if (first == 0) return IvyAnalyticsTimeSource.Auto;
            return first == tailLimit ? IvyAnalyticsTimeSource.TailCardTime : IvyAnalyticsTimeSource.StoreTime;
        }

        private double GetAnalyticsTotal(IvyAnalyticsProgressMode mode, ConfigManager manager, IvyAnalyticsTimeSource timeSource)
        {
            var runtimeLevel = gameSession != null ? gameSession.LevelConfig : null;
            switch (mode)
            {
                case IvyAnalyticsProgressMode.FixedSteps:
                    double levelSteps = runtimeLevel != null && runtimeLevel.EnableStepLimit ? runtimeLevel.StepLimit : 0;
                    double earlySteps = runtimeLevel != null && runtimeLevel.EnableEarlyEndStepLimit ? runtimeLevel.EarlyEndStepLimit : 0;
                    switch ((IvyAnalyticsStepSource)manager.AnalyticsStepSource)
                    {
                        case IvyAnalyticsStepSource.Auto:
                            double levelLimit = NearestPositiveLimit(levelSteps, earlySteps);
                            double adLimit = NearestPositiveLimit(Math.Ceiling(autoSkipStep), Math.Ceiling(autoSkipStep4));
                            return NearestPositiveLimit(levelLimit, adLimit);
                        case IvyAnalyticsStepSource.LevelStepLimit: return levelSteps;
                        case IvyAnalyticsStepSource.EarlyEndStepLimit: return earlySteps;
                        case IvyAnalyticsStepSource.FirstStoreStep: return Math.Ceiling(autoSkipStep);
                        case IvyAnalyticsStepSource.TailCardStep: return Math.Ceiling(autoSkipStep4);
                        default: return 0;
                    }
                case IvyAnalyticsProgressMode.CollectionGoals:
                    double required = 0;
                    if (gameSession.CollectionTracker != null)
                        foreach (var goal in gameSession.CollectionTracker.GetAllProgress()) required += Math.Max(0, goal.required);
                    return required;
                case IvyAnalyticsProgressMode.Countdown:
                    switch (timeSource)
                    {
                        case IvyAnalyticsTimeSource.TailCardTime: return timeLimit;
                        case IvyAnalyticsTimeSource.StoreTime: return autoSkipStep6;
                        default: return 0;
                    }
                case IvyAnalyticsProgressMode.Score: return manager.AnalyticsTargetScore;
                default: return 0;
            }
        }

        private void ConfigureAnalyticsScoreWin(IvyAnalyticsProgressMode mode, int target)
        {
            if (mode == IvyAnalyticsProgressMode.Score && target > analyticsStartingScore)
            {
                if (analyticsScoreCondition == null)
                {
                    analyticsScoreCondition = GetComponent<ScoreWinCondition>();
                    if (analyticsScoreCondition == null) analyticsScoreCondition = gameObject.AddComponent<ScoreWinCondition>();
                }
                analyticsScoreCondition.enabled = true;
                analyticsScoreCondition.SetTargetScore(target);
                analyticsScoreCondition.Bind(gameSession, eventBus);
            }
            else if (analyticsScoreCondition != null)
            {
                analyticsScoreCondition.enabled = false;
            }
        }

        private void FlushAnalyticsProgress()
        {
            if (playableAnalytics == null || !playableAnalytics.Started || playableAnalytics.Ended || gameSession == null) return;
            switch (playableAnalytics.ProgressMode)
            {
                case IvyAnalyticsProgressMode.FixedSteps:
                case IvyAnalyticsProgressMode.UnlimitedSteps:
                    playableAnalytics.UpdatePlacementCount(gameSession.SuccessfulPlacements);
                    break;
                case IvyAnalyticsProgressMode.CollectionGoals:
                    double collected = 0;
                    if (gameSession.CollectionTracker != null)
                        foreach (var goal in gameSession.CollectionTracker.GetAllProgress())
                            collected += Math.Min(Math.Max(0, goal.current), Math.Max(0, goal.required));
                    playableAnalytics.UpdateProgress(collected);
                    break;
                case IvyAnalyticsProgressMode.Countdown:
                    // Use the same timer as gameplay, including its existing
                    // start point, timeScale and pause behavior.
                    playableAnalytics.UpdateProgress(analyticsTimeSource == IvyAnalyticsTimeSource.StoreTime
                        ? currentTime6 : currentTime);
                    break;
                case IvyAnalyticsProgressMode.Score:
                    playableAnalytics.UpdateProgress(gameSession.TotalScore);
                    break;
            }
        }

        private void OnAnalyticsScoreChanged(ScoreChangedEvent evt)
        {
            FlushAnalyticsProgress();
        }

        private void OnAnalyticsCollectionChanged(CollectionProgressChangedEvent evt)
        {
            FlushAnalyticsProgress();
        }

        private void BeginAnalyticsRound()
        {
            if (timeLimitCoroutine != null)
            {
                StopCoroutine(timeLimitCoroutine);
                timeLimitCoroutine = null;
            }
            for (int i = 0; i < challengeGameOverFeedbackPlayers.Count; i++)
                if (challengeGameOverFeedbackPlayers[i] != null) challengeGameOverFeedbackPlayers[i].Reset();
            UnbindChallengeGameOverFeedback();
            if (endCardWindow != null) endCardWindow.SetActive(false);
            if (timeLimitImmediatePanel != null) timeLimitImmediatePanel.SetActive(false);
            if (timeLimitDelayedCanvas != null) timeLimitDelayedCanvas.gameObject.SetActive(false);
            EnsureAnalyticsInstance();
            playableAnalytics.BeginRound();
            analyticsReadyFrame = -1;
            analyticsRulesChanged = false;
            analyticsInvalidWarning = false;
            if (analyticsScoreCondition != null) analyticsScoreCondition.Reset();
            currentSteps = 0;
            currentPickups = 0;
            currentTime = currentTime6 = 0f;
            autoSkipStepTriggeredAt = -1;
            autoSkipStep7NextTrigger = 0;
            autoSkipStep7CurrentInterval = 0;
            specialRuleSnapshotInitialized = false;
            isGameEnded = false;
            isGameStarted = true;
        }
    }
}
