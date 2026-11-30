using System;
using System.Collections.Generic;
using BlockPuzzle.Systems;
using NUnit.Framework;

namespace BlockPuzzle.Tests.Editor
{
    public class IvyPlayableAnalyticsTests
    {
        private List<string> events;
        private IvyPlayableAnalytics analytics;

        [SetUp]
        public void SetUp()
        {
            events = new List<string>();
            analytics = new IvyPlayableAnalytics(events.Add);
        }

        [Test]
        public void StaticGameCallbacksKeepChallengeAndExposureStatePerSession()
        {
            var otherEvents = new List<string>();
            var other = new IvyPlayableAnalytics(otherEvents.Add);

            IvyPlayableAnalytics.IvyChallengeStarted(analytics);
            analytics.IvyChallengeStarted();
            IvyPlayableAnalytics.IvyChallengeSolved(analytics);
            IvyPlayableAnalytics.IvyChallengeFailed(analytics);
            IvyPlayableAnalytics.IvyChallengeStarted(other);
            IvyPlayableAnalytics.IvyChallengeFailed(other);
            IvyPlayableAnalytics.IvyEndcardShown(analytics);
            IvyPlayableAnalytics.IvyEndcardShown(other);
            analytics.EndcardVisibilityChanged(false);
            analytics.EndcardVisibilityChanged(true);
            IvyPlayableAnalytics.IvyCtaClicked(analytics);
            IvyPlayableAnalytics.IvyCtaClicked(other);

            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengeSolved", "IvyEndcardShown", "IvyCtaClicked" }, events);
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengeFailed", "IvyEndcardShown", "IvyCtaClicked" }, otherEvents);
        }

        [TestCase(40, 10, 20, 30)]
        [TestCase(15, 4, 8, 12)]
        public void FixedStepsUsesEffectiveTotalAndRoundsThresholdsUp(int total, int first, int second, int third)
        {
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, total);
            analytics.IvyChallengeStarted();
            for (int step = 1; step <= total; step++)
            {
                analytics.RecordPlacement();
                Assert.AreEqual(step >= first, events.Contains("IvyChallengePass25"), "step " + step);
                Assert.AreEqual(step >= second, events.Contains("IvyChallengePass50"), "step " + step);
                Assert.AreEqual(step >= third, events.Contains("IvyChallengePass75"), "step " + step);
            }
            Assert.AreEqual(4, events.Count);
            Assert.IsFalse(analytics.Ended, "Statistical completion must not end gameplay.");
        }

        [Test]
        public void OneStepCanReachAllThreeThresholdsInOrder()
        {
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 1);
            analytics.IvyChallengeStarted();
            analytics.RecordPlacement();
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25", "IvyChallengePass50", "IvyChallengePass75" }, events);
        }

        [TestCase(15, 20, 25)]
        [TestCase(3, 7, 11)]
        public void UnlimitedStepsUsesStageSettingsWithoutTotalOrEnding(int first, int second, int third)
        {
            analytics.Configure(IvyAnalyticsProgressMode.UnlimitedSteps, 0, 0, first, second, third);
            analytics.IvyChallengeStarted();
            for (int step = 1; step <= third + 1; step++)
            {
                analytics.RecordPlacement();
                Assert.AreEqual(step >= first, events.Contains("IvyChallengePass25"));
                Assert.AreEqual(step >= second, events.Contains("IvyChallengePass50"));
                Assert.AreEqual(step >= third, events.Contains("IvyChallengePass75"));
            }
            Assert.AreEqual(4, events.Count);
            Assert.IsFalse(analytics.Ended);
        }

        [Test]
        public void StepProgressOnlyCountsRealPlacementCallsAfterStart()
        {
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 4);
            analytics.RecordPlacement();
            analytics.UpdateProgress(100);
            Assert.AreEqual(0, analytics.PlacementCount);
            analytics.IvyChallengeStarted();
            analytics.UpdateProgress(100);
            Assert.AreEqual(1, events.Count);
            analytics.RecordPlacement();
            Assert.AreEqual(1, analytics.PlacementCount);
            Assert.AreEqual("IvyChallengePass25", events[1]);
        }

        [Test]
        public void AuthoritativePlacementSnapshotFlushesFinalProgressBeforeSynchronousResult()
        {
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 4);
            analytics.IvyChallengeStarted();
            analytics.RecordPlacement();
            // The session has completed two more valid placements, but its
            // result callback arrives before the last ShapePlaced notification.
            analytics.UpdatePlacementCount(3);
            analytics.IvyChallengeSolved();
            analytics.UpdatePlacementCount(4);
            analytics.RecordPlacement();
            CollectionAssert.AreEqual(new[]
            {
                "IvyChallengeStarted", "IvyChallengePass25", "IvyChallengePass50",
                "IvyChallengePass75", "IvyChallengeSolved"
            }, events);
            Assert.AreEqual(3, analytics.PlacementCount);
        }

        [Test]
        public void AuthoritativePlacementSnapshotsIgnoreDuplicatesRegressionsAndInvalidValues()
        {
            analytics.Configure(IvyAnalyticsProgressMode.UnlimitedSteps, 0);
            analytics.UpdatePlacementCount(20);
            Assert.AreEqual(0, analytics.PlacementCount);
            analytics.IvyChallengeStarted();
            analytics.UpdatePlacementCount(-1);
            analytics.UpdatePlacementCount(15);
            analytics.UpdatePlacementCount(15);
            analytics.UpdatePlacementCount(14);
            Assert.AreEqual(15, analytics.PlacementCount);
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25" }, events);
            analytics.UpdatePlacementCount(25);
            analytics.UpdatePlacementCount(25);
            Assert.AreEqual(25, analytics.PlacementCount);
            CollectionAssert.AreEqual(new[]
            {
                "IvyChallengeStarted", "IvyChallengePass25", "IvyChallengePass50", "IvyChallengePass75"
            }, events);
        }

        [TestCase(IvyAnalyticsProgressMode.CollectionGoals)]
        [TestCase(IvyAnalyticsProgressMode.Countdown)]
        public void ContinuousProgressCrossesThresholdsInOrderAndNeverRepeats(IvyAnalyticsProgressMode mode)
        {
            analytics.Configure(mode, 100);
            analytics.IvyChallengeStarted();
            analytics.UpdateProgress(24.9);
            Assert.AreEqual(1, events.Count);
            analytics.UpdateProgress(80);
            analytics.UpdateProgress(10);
            analytics.UpdateProgress(100);
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25", "IvyChallengePass50", "IvyChallengePass75" }, events);
        }

        [Test]
        public void ScoreProgressMeasuresIncreaseFromOpeningScore()
        {
            analytics.Configure(IvyAnalyticsProgressMode.Score, 1100, 100);
            analytics.IvyChallengeStarted();
            analytics.UpdateProgress(349);
            Assert.AreEqual(1, events.Count);
            analytics.UpdateProgress(350);
            Assert.AreEqual("IvyChallengePass25", events[1]);
            analytics.UpdateProgress(600);
            Assert.AreEqual("IvyChallengePass50", events[2]);
            analytics.UpdateProgress(849);
            Assert.AreEqual(3, events.Count);
            analytics.UpdateProgress(850);
            Assert.AreEqual("IvyChallengePass75", events[3]);
        }

        [Test]
        public void ConfigurationCanRefreshBeforeStartAndFreezesAfterStart()
        {
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 40);
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 80);
            Assert.IsTrue(analytics.MatchesConfiguration(IvyAnalyticsProgressMode.FixedSteps, 80));
            analytics.IvyChallengeStarted();
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 4);
            Assert.IsTrue(analytics.MatchesConfiguration(IvyAnalyticsProgressMode.FixedSteps, 80));
            Assert.IsFalse(analytics.MatchesConfiguration(IvyAnalyticsProgressMode.FixedSteps, 4));
            for (int i = 0; i < 19; i++) analytics.RecordPlacement();
            Assert.AreEqual(1, events.Count);
            analytics.RecordPlacement();
            Assert.AreEqual("IvyChallengePass25", events[1]);
        }

        [TestCase(IvyAnalyticsProgressMode.FixedSteps, 0, 0)]
        [TestCase(IvyAnalyticsProgressMode.FixedSteps, -1, 0)]
        [TestCase(IvyAnalyticsProgressMode.CollectionGoals, double.NaN, 0)]
        [TestCase(IvyAnalyticsProgressMode.Countdown, double.PositiveInfinity, 0)]
        [TestCase(IvyAnalyticsProgressMode.Score, 100, 100)]
        [TestCase(IvyAnalyticsProgressMode.Score, 100, 101)]
        [TestCase(IvyAnalyticsProgressMode.Score, 100, double.NaN)]
        [TestCase((IvyAnalyticsProgressMode)999, 100, 0)]
        public void InvalidSettingsDisableProgressWithoutInventingDenominator(IvyAnalyticsProgressMode mode, double total, double start)
        {
            analytics.Configure(mode, total, start);
            Assert.IsFalse(analytics.IsConfigured);
            analytics.IvyChallengeStarted();
            analytics.RecordPlacement();
            analytics.UpdateProgress(double.MaxValue);
            analytics.IvyChallengeFailed();
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengeFailed" }, events);
        }

        [TestCase(0, 20, 25)]
        [TestCase(15, 15, 25)]
        [TestCase(15, 20, 19)]
        public void UnlimitedStagesMustBePositiveAndStrictlyIncreasing(int first, int second, int third)
        {
            analytics.Configure(IvyAnalyticsProgressMode.UnlimitedSteps, 0, 0, first, second, third);
            Assert.IsFalse(analytics.IsConfigured);
        }

        [Test]
        public void InvalidContinuousSamplesDoNotEmitOrPoisonLaterProgress()
        {
            analytics.Configure(IvyAnalyticsProgressMode.Countdown, 60);
            analytics.IvyChallengeStarted();
            analytics.UpdateProgress(double.NaN);
            analytics.UpdateProgress(double.PositiveInfinity);
            analytics.UpdateProgress(-2);
            Assert.AreEqual(1, events.Count);
            analytics.UpdateProgress(15);
            Assert.AreEqual("IvyChallengePass25", events[1]);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OutcomesAreMutuallyExclusiveAndDoNotBackfillProgress(bool won)
        {
            analytics.Configure(IvyAnalyticsProgressMode.CollectionGoals, 100);
            analytics.IvyChallengeFailed();
            analytics.IvyChallengeSolved();
            Assert.IsFalse(analytics.Ended);
            analytics.IvyChallengeStarted();
            analytics.UpdateProgress(25);
            if (won) analytics.IvyChallengeSolved();
            else analytics.IvyChallengeFailed();
            analytics.IvyChallengeFailed();
            analytics.IvyChallengeSolved();
            analytics.UpdateProgress(100);
            analytics.RecordPlacement();
            analytics.IvyChallengeStarted();
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25", won ? "IvyChallengeSolved" : "IvyChallengeFailed" }, events);
        }

        [Test]
        public void AdvertisingStopDoesNotEmitAResultOrAllowFurtherProgress()
        {
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 4);
            analytics.IvyChallengeStarted();
            analytics.StopChallenge();
            analytics.RecordPlacement();
            analytics.IvyChallengeFailed();
            analytics.IvyChallengeSolved();
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted" }, events);
            Assert.IsTrue(analytics.Ended);
        }

        [Test]
        public void NoneModeStillAllowsCoreEvents()
        {
            analytics.Configure(IvyAnalyticsProgressMode.None, 0);
            Assert.IsTrue(analytics.IsConfigured);
            analytics.IvyChallengeStarted();
            analytics.RecordPlacement();
            analytics.UpdateProgress(100);
            analytics.IvyChallengeSolved();
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengeSolved" }, events);
        }

        [Test]
        public void ChangedRuntimeSettingsCanDisableProgressWithoutLosingRealOutcome()
        {
            analytics.Configure(IvyAnalyticsProgressMode.Countdown, 60);
            analytics.IvyChallengeStarted();
            analytics.UpdateProgress(15);
            analytics.InvalidateProgress();
            analytics.Configure(IvyAnalyticsProgressMode.Countdown, 10);
            analytics.UpdateProgress(60);
            Assert.IsTrue(analytics.MatchesConfiguration(IvyAnalyticsProgressMode.Countdown, 60));
            Assert.IsFalse(analytics.IsConfigured);
            analytics.IvyChallengeFailed();
            CollectionAssert.AreEqual(new[] { "IvyChallengeStarted", "IvyChallengePass25", "IvyChallengeFailed" }, events);
            analytics.BeginRound();
            analytics.Configure(IvyAnalyticsProgressMode.Countdown, 10);
            Assert.IsTrue(analytics.IsConfigured);
            Assert.IsTrue(analytics.MatchesConfiguration(IvyAnalyticsProgressMode.Countdown, 10));
        }

        [Test]
        public void NewRoundResetsChallengeWhilePreservingExposureAndClickDeduplication()
        {
            analytics.SceneReady();
            analytics.IvyEndcardShown();
            analytics.IvyCtaClicked();
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 4);
            analytics.IvyChallengeStarted();
            analytics.RecordPlacement();
            analytics.IvyChallengeFailed();
            analytics.BeginRound();
            Assert.IsFalse(analytics.Started);
            Assert.IsFalse(analytics.Ended);
            Assert.IsFalse(analytics.IsConfigured);
            Assert.AreEqual(0, analytics.PlacementCount);
            analytics.SceneReady();
            analytics.EndcardVisibilityChanged(false);
            analytics.EndcardVisibilityChanged(true);
            analytics.IvyCtaClicked();
            analytics.Configure(IvyAnalyticsProgressMode.FixedSteps, 8);
            analytics.IvyChallengeStarted();
            analytics.RecordPlacement();
            analytics.RecordPlacement();
            Assert.AreEqual(1, events.FindAll(item => item == "SceneReady").Count);
            Assert.AreEqual(1, events.FindAll(item => item == "IvyEndcardShown").Count);
            Assert.AreEqual(1, events.FindAll(item => item == "IvyCtaClicked").Count);
            Assert.AreEqual(2, events.FindAll(item => item == "IvyChallengeStarted").Count);
            Assert.AreEqual(2, events.FindAll(item => item == "IvyChallengePass25").Count);
            Assert.IsFalse(events.Contains("IvyChallengeRetry"), "Configuration or loading is not evidence of a retry click.");
        }

        [Test]
        public void ReportingExceptionsDoNotBreakStateOrRepeatEvents()
        {
            int attempts = 0;
            analytics = new IvyPlayableAnalytics(eventName =>
            {
                attempts++;
                throw new InvalidOperationException("test reporting failure");
            });
            analytics.Configure(IvyAnalyticsProgressMode.CollectionGoals, 100);
            Assert.DoesNotThrow(() => analytics.IvyChallengeStarted());
            Assert.DoesNotThrow(() => analytics.UpdateProgress(100));
            Assert.DoesNotThrow(() => analytics.UpdateProgress(100));
            Assert.DoesNotThrow(() => analytics.IvyChallengeFailed());
            Assert.DoesNotThrow(() => analytics.IvyChallengeSolved());
            Assert.AreEqual(5, attempts);
            Assert.IsTrue(analytics.Started);
            Assert.IsTrue(analytics.Ended);
        }
    }
}
