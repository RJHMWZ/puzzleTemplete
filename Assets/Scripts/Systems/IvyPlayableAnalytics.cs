using System;
using UnityEngine;

namespace BlockPuzzle.Systems
{
    public enum IvyAnalyticsProgressMode
    {
        None = 0,
        FixedSteps = 1,
        UnlimitedSteps = 2,
        CollectionGoals = 3,
        Countdown = 4,
        Score = 5
    }

    public enum IvyAnalyticsStepSource
    {
        LevelStepLimit = 0,
        EarlyEndStepLimit = 1,
        FirstStoreStep = 2,
        TailCardStep = 3,
        Auto = 4
    }

    public enum IvyAnalyticsTimeSource
    {
        TailCardTime = 0,
        StoreTime = 1,
        Auto = 2
    }

    /// <summary>
    /// Tracks one real challenge. It never changes gameplay rules or infers a
    /// victory from progress, and reporting errors cannot interrupt gameplay.
    /// </summary>
    public sealed class IvyPlayableAnalytics
    {
        private static readonly string[] ProgressEvents =
        {
            "IvyChallengePass25", "IvyChallengePass50", "IvyChallengePass75"
        };

        private readonly Action<string> emit;
        private readonly bool[] reportedProgress = new bool[3];
        private readonly double[] thresholds = new double[3];
        private double total;
        private double startScore;
        private int unlimited25;
        private int unlimited50;
        private int unlimited75;
        private bool sceneReady;
        private bool endcardShown;
        private bool endcardVisible;
        private int lastCtaFrame = int.MinValue;

        public IvyPlayableAnalytics(Action<string> emit = null)
        {
            this.emit = emit;
        }

        public bool Started { get; private set; }
        public bool Ended { get; private set; }
        public bool IsConfigured { get; private set; }
        public bool DebugLog { get; set; }
        public int PlacementCount { get; private set; }
        public IvyAnalyticsProgressMode ProgressMode { get; private set; }

        /// <summary>
        /// Only a real level rebuild starts a new round. Exposure-level state
        /// remains intact, and effective settings must be configured again.
        /// </summary>
        public void BeginRound()
        {
            Started = false;
            Ended = false;
            IsConfigured = false;
            PlacementCount = 0;
            for (int i = 0; i < reportedProgress.Length; i++) reportedProgress[i] = false;
        }

        /// <summary>
        /// Refreshes the effective settings before the first real interaction.
        /// Once started, configuration and deduplication remain frozen.
        /// Invalid settings disable progress instead of guessing a denominator.
        /// </summary>
        public void Configure(
            IvyAnalyticsProgressMode mode,
            double total,
            double startScore = 0,
            int unlimited25 = 15,
            int unlimited50 = 20,
            int unlimited75 = 25)
        {
            if (Started || Ended) return;

            ProgressMode = mode;
            this.total = total;
            this.startScore = startScore;
            this.unlimited25 = unlimited25;
            this.unlimited50 = unlimited50;
            this.unlimited75 = unlimited75;
            IsConfigured = false;

            switch (mode)
            {
                case IvyAnalyticsProgressMode.None:
                    IsConfigured = true;
                    return;
                case IvyAnalyticsProgressMode.UnlimitedSteps:
                    if (unlimited25 <= 0 || unlimited50 <= unlimited25 || unlimited75 <= unlimited50) return;
                    thresholds[0] = unlimited25;
                    thresholds[1] = unlimited50;
                    thresholds[2] = unlimited75;
                    break;
                case IvyAnalyticsProgressMode.FixedSteps:
                case IvyAnalyticsProgressMode.CollectionGoals:
                case IvyAnalyticsProgressMode.Countdown:
                    if (!IsFinite(total) || total <= 0) return;
                    for (int i = 0; i < thresholds.Length; i++)
                    {
                        double threshold = total * ((i + 1) / 4.0);
                        thresholds[i] = mode == IvyAnalyticsProgressMode.FixedSteps
                            ? Math.Ceiling(threshold)
                            : threshold;
                    }
                    break;
                case IvyAnalyticsProgressMode.Score:
                    if (!IsFinite(total) || !IsFinite(startScore) || total <= startScore) return;
                    double range = total - startScore;
                    if (!IsFinite(range)) return;
                    for (int i = 0; i < thresholds.Length; i++)
                    {
                        thresholds[i] = startScore + range * ((i + 1) / 4.0);
                    }
                    break;
                default:
                    return;
            }

            IsConfigured = true;
        }

        /// <summary>Lets the caller detect a changed setting after freezing.</summary>
        public bool MatchesConfiguration(
            IvyAnalyticsProgressMode mode,
            double total,
            double startScore = 0,
            int unlimited25 = 15,
            int unlimited50 = 20,
            int unlimited75 = 25)
        {
            if (ProgressMode != mode) return false;
            if (mode == IvyAnalyticsProgressMode.None) return true;
            if (mode == IvyAnalyticsProgressMode.UnlimitedSteps)
            {
                return this.unlimited25 == unlimited25
                    && this.unlimited50 == unlimited50
                    && this.unlimited75 == unlimited75;
            }

            return this.total.Equals(total)
                && (mode != IvyAnalyticsProgressMode.Score || this.startScore.Equals(startScore));
        }

        public void IvyChallengeStarted() => IvyChallengeStarted(this);

        public static void IvyChallengeStarted(IvyPlayableAnalytics session)
        {
            if (session == null || session.Started || session.Ended) return;
            session.Started = true;
            Emit("IvyChallengeStarted", session);
        }

        /// <summary>Call once for a completed, valid shape placement.</summary>
        public void RecordPlacement()
        {
            if (PlacementCount < int.MaxValue) UpdatePlacementCount(PlacementCount + 1);
        }

        /// <summary>
        /// Synchronizes the authoritative successful-placement count before a
        /// synchronous result event can overtake ShapePlaced notification.
        /// Repeated or older snapshots cannot count a placement twice.
        /// </summary>
        public void UpdatePlacementCount(int successfulPlacements)
        {
            if (!Started || Ended || successfulPlacements < 0 || successfulPlacements < PlacementCount) return;
            PlacementCount = successfulPlacements;
            if (ProgressMode == IvyAnalyticsProgressMode.FixedSteps
                || ProgressMode == IvyAnalyticsProgressMode.UnlimitedSteps)
            {
                ReportProgress(PlacementCount);
            }
        }

        /// <summary>
        /// Accepts completed collection amount, elapsed active seconds, or the
        /// current total score. Step modes exclusively use RecordPlacement.
        /// </summary>
        public void UpdateProgress(double current)
        {
            if (ProgressMode == IvyAnalyticsProgressMode.CollectionGoals
                || ProgressMode == IvyAnalyticsProgressMode.Countdown
                || ProgressMode == IvyAnalyticsProgressMode.Score)
            {
                ReportProgress(current);
            }
        }

        public void IvyChallengeFailed() => IvyChallengeFailed(this);

        public static void IvyChallengeFailed(IvyPlayableAnalytics session)
        {
            if (session == null || !session.Started || session.Ended) return;
            session.Ended = true;
            Emit("IvyChallengeFailed", session);
        }

        public void IvyChallengeSolved() => IvyChallengeSolved(this);

        public static void IvyChallengeSolved(IvyPlayableAnalytics session)
        {
            if (session == null || !session.Started || session.Ended) return;
            session.Ended = true;
            Emit("IvyChallengeSolved", session);
        }

        /// <summary>Advertising cutoffs do not imply a gameplay win or loss.</summary>
        public void StopChallenge()
        {
            Ended = true;
        }

        /// <summary>
        /// A rule changed after the first interaction. Keep the original
        /// signature and real outcome tracking, but stop subsequent progress.
        /// </summary>
        public void InvalidateProgress()
        {
            IsConfigured = false;
        }

        public void IvyCtaClicked() => IvyCtaClicked(this);

        public static void IvyCtaClicked(IvyPlayableAnalytics session)
        {
            if (session == null) return;
            int frame = Time.frameCount;
            if (session.lastCtaFrame == frame) return;
            session.lastCtaFrame = frame;
            Emit("IvyCtaClicked", session);
        }

        /// <summary>Call when the endcard has actually become visible.</summary>
        public void IvyEndcardShown() => IvyEndcardShown(this);

        public static void IvyEndcardShown(IvyPlayableAnalytics session)
        {
            if (session == null || session.endcardVisible) return;
            session.endcardVisible = true;
            if (session.emit != null)
            {
                if (session.endcardShown) return;
                session.endcardShown = true;
            }
            Emit("IvyEndcardShown", session);
        }

        /// <summary>
        /// Browser visibility is evaluated by the HTML gate. A hidden document
        /// retains readiness until both the document and endcard are visible.
        /// </summary>
        public void EndcardVisibilityChanged(bool visible)
        {
            if (visible)
            {
                IvyEndcardShown(this);
                return;
            }
            if (!endcardVisible) return;
            endcardVisible = false;
            if (emit == null) Emit("EndcardHidden", this);
        }

        /// <summary>
        /// The HTML lifecycle gate combines readiness with actual visibility.
        /// The optional test sink receives SceneReady, not an extra Ivy event.
        /// </summary>
        public void SceneReady()
        {
            if (sceneReady) return;
            sceneReady = true;
            Emit("SceneReady", this);
        }

        private void ReportProgress(double current)
        {
            if (!IsConfigured || !Started || Ended || !IsFinite(current)) return;
            for (int i = 0; i < reportedProgress.Length; i++)
            {
                if (reportedProgress[i] || current < thresholds[i]) continue;
                // Mark before invoking external code to prevent reentrant sends.
                reportedProgress[i] = true;
                Emit(ProgressEvents[i], this);
                if (Ended) return;
            }
        }

        private static void Emit(string eventName, IvyPlayableAnalytics session)
        {
            try
            {
                if (session.DebugLog) Debug.Log("[IvyAnalytics] " + eventName);
                if (session.emit != null)
                {
                    session.emit(eventName);
                    return;
                }

                Evaluate(eventName);
            }
            catch (Exception exception)
            {
                if (session.DebugLog) Debug.LogWarning("[IvyAnalytics] Reporting failed: " + exception.Message);
            }
        }

        private static void Evaluate(string eventName)
        {
#if !UNITY_EDITOR && !UNITY_STANDALONE
            string script = eventName == "SceneReady"
                ? "try{if(typeof window!=='undefined'&&window.IvyAnalyticsRuntime&&typeof window.IvyAnalyticsRuntime.sceneReady==='function'){window.IvyAnalyticsRuntime.sceneReady();}}catch(e){}"
                : (eventName == "IvyEndcardShown" || eventName == "EndcardHidden")
                    ? "try{if(typeof window!=='undefined'&&window.IvyAnalyticsRuntime&&typeof window.IvyAnalyticsRuntime.endcardReady==='function'){window.IvyAnalyticsRuntime.endcardReady(" + (eventName == "IvyEndcardShown" ? "true" : "false") + ");}}catch(e){}"
                    : "try{if(typeof window!=='undefined'&&typeof window['" + eventName + "']==='function'){window['" + eventName + "']();}}catch(e){}";
#pragma warning disable 0618
            Application.ExternalEval(script);
#pragma warning restore 0618
#endif
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
