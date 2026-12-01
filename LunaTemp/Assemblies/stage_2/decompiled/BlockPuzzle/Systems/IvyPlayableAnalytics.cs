using System;
using UnityEngine;

namespace BlockPuzzle.Systems
{
	public sealed class IvyPlayableAnalytics
	{
		private static readonly string[] ProgressEvents = new string[3] { "IvyChallengePass25", "IvyChallengePass50", "IvyChallengePass75" };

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

		public bool Started { get; private set; }

		public bool Ended { get; private set; }

		public bool IsConfigured { get; private set; }

		public bool DebugLog { get; set; }

		public int PlacementCount { get; private set; }

		public IvyAnalyticsProgressMode ProgressMode { get; private set; }

		public IvyPlayableAnalytics(Action<string> emit = null)
		{
			this.emit = emit;
		}

		public void BeginRound()
		{
			Started = false;
			Ended = false;
			IsConfigured = false;
			PlacementCount = 0;
			for (int i = 0; i < reportedProgress.Length; i++)
			{
				reportedProgress[i] = false;
			}
		}

		public void Configure(IvyAnalyticsProgressMode mode, double total, double startScore = 0.0, int unlimited25 = 15, int unlimited50 = 20, int unlimited75 = 25)
		{
			if (Started || Ended)
			{
				return;
			}
			ProgressMode = mode;
			this.total = total;
			this.startScore = startScore;
			this.unlimited25 = unlimited25;
			this.unlimited50 = unlimited50;
			this.unlimited75 = unlimited75;
			IsConfigured = false;
			switch (mode)
			{
			default:
				return;
			case IvyAnalyticsProgressMode.None:
				IsConfigured = true;
				return;
			case IvyAnalyticsProgressMode.UnlimitedSteps:
				if (unlimited25 <= 0 || unlimited50 <= unlimited25 || unlimited75 <= unlimited50)
				{
					return;
				}
				thresholds[0] = unlimited25;
				thresholds[1] = unlimited50;
				thresholds[2] = unlimited75;
				break;
			case IvyAnalyticsProgressMode.FixedSteps:
			case IvyAnalyticsProgressMode.CollectionGoals:
			case IvyAnalyticsProgressMode.Countdown:
			{
				if (!IsFinite(total) || total <= 0.0)
				{
					return;
				}
				for (int i = 0; i < thresholds.Length; i++)
				{
					double threshold = total * ((double)(i + 1) / 4.0);
					thresholds[i] = ((mode == IvyAnalyticsProgressMode.FixedSteps) ? Math.Ceiling(threshold) : threshold);
				}
				break;
			}
			case IvyAnalyticsProgressMode.Score:
			{
				if (!IsFinite(total) || !IsFinite(startScore) || total <= startScore)
				{
					return;
				}
				double range = total - startScore;
				if (!IsFinite(range))
				{
					return;
				}
				for (int j = 0; j < thresholds.Length; j++)
				{
					thresholds[j] = startScore + range * ((double)(j + 1) / 4.0);
				}
				break;
			}
			}
			IsConfigured = true;
		}

		public bool MatchesConfiguration(IvyAnalyticsProgressMode mode, double total, double startScore = 0.0, int unlimited25 = 15, int unlimited50 = 20, int unlimited75 = 25)
		{
			if (ProgressMode != mode)
			{
				return false;
			}
			switch (mode)
			{
			case IvyAnalyticsProgressMode.None:
				return true;
			case IvyAnalyticsProgressMode.UnlimitedSteps:
				return this.unlimited25 == unlimited25 && this.unlimited50 == unlimited50 && this.unlimited75 == unlimited75;
			default:
				return this.total.Equals(total) && (mode != IvyAnalyticsProgressMode.Score || this.startScore.Equals(startScore));
			}
		}

		public void IvyChallengeStarted()
		{
			IvyChallengeStarted(this);
		}

		public static void IvyChallengeStarted(IvyPlayableAnalytics session)
		{
			if (session != null && !session.Started && !session.Ended)
			{
				session.Started = true;
				Emit("IvyChallengeStarted", session);
			}
		}

		public void RecordPlacement()
		{
			if (PlacementCount < int.MaxValue)
			{
				UpdatePlacementCount(PlacementCount + 1);
			}
		}

		public void UpdatePlacementCount(int successfulPlacements)
		{
			if (Started && !Ended && successfulPlacements >= 0 && successfulPlacements >= PlacementCount)
			{
				PlacementCount = successfulPlacements;
				if (ProgressMode == IvyAnalyticsProgressMode.FixedSteps || ProgressMode == IvyAnalyticsProgressMode.UnlimitedSteps)
				{
					ReportProgress(PlacementCount);
				}
			}
		}

		public void UpdateProgress(double current)
		{
			if (ProgressMode == IvyAnalyticsProgressMode.CollectionGoals || ProgressMode == IvyAnalyticsProgressMode.Countdown || ProgressMode == IvyAnalyticsProgressMode.Score)
			{
				ReportProgress(current);
			}
		}

		public void IvyChallengeFailed()
		{
			IvyChallengeFailed(this);
		}

		public static void IvyChallengeFailed(IvyPlayableAnalytics session)
		{
			if (session != null && session.Started && !session.Ended)
			{
				session.Ended = true;
				Emit("IvyChallengeFailed", session);
			}
		}

		public void IvyChallengeSolved()
		{
			IvyChallengeSolved(this);
		}

		public static void IvyChallengeSolved(IvyPlayableAnalytics session)
		{
			if (session != null && session.Started && !session.Ended)
			{
				session.Ended = true;
				Emit("IvyChallengeSolved", session);
			}
		}

		public void StopChallenge()
		{
			Ended = true;
		}

		public void InvalidateProgress()
		{
			IsConfigured = false;
		}

		public void IvyCtaClicked()
		{
			IvyCtaClicked(this);
		}

		public static void IvyCtaClicked(IvyPlayableAnalytics session)
		{
			if (session != null)
			{
				int frame = Time.frameCount;
				if (session.lastCtaFrame != frame)
				{
					session.lastCtaFrame = frame;
					Emit("IvyCtaClicked", session);
				}
			}
		}

		public void IvyEndcardShown()
		{
			IvyEndcardShown(this);
		}

		public static void IvyEndcardShown(IvyPlayableAnalytics session)
		{
			if (session == null || session.endcardVisible)
			{
				return;
			}
			session.endcardVisible = true;
			if (session.emit != null)
			{
				if (session.endcardShown)
				{
					return;
				}
				session.endcardShown = true;
			}
			Emit("IvyEndcardShown", session);
		}

		public void EndcardVisibilityChanged(bool visible)
		{
			if (visible)
			{
				IvyEndcardShown(this);
			}
			else if (endcardVisible)
			{
				endcardVisible = false;
				if (emit == null)
				{
					Emit("EndcardHidden", this);
				}
			}
		}

		public void SceneReady()
		{
			if (!sceneReady)
			{
				sceneReady = true;
				Emit("SceneReady", this);
			}
		}

		private void ReportProgress(double current)
		{
			if (!IsConfigured || !Started || Ended || !IsFinite(current))
			{
				return;
			}
			for (int i = 0; i < reportedProgress.Length; i++)
			{
				if (!reportedProgress[i] && !(current < thresholds[i]))
				{
					reportedProgress[i] = true;
					Emit(ProgressEvents[i], this);
					if (Ended)
					{
						break;
					}
				}
			}
		}

		private static void Emit(string eventName, IvyPlayableAnalytics session)
		{
			try
			{
				if (session.DebugLog)
				{
					Debug.Log("[IvyAnalytics] " + eventName);
				}
				if (session.emit != null)
				{
					session.emit(eventName);
				}
				else
				{
					Evaluate(eventName);
				}
			}
			catch (Exception exception)
			{
				if (session.DebugLog)
				{
					Debug.LogWarning("[IvyAnalytics] Reporting failed: " + exception.Message);
				}
			}
		}

		private static void Evaluate(string eventName)
		{
			object obj;
			switch (eventName)
			{
			default:
				obj = "try{if(typeof window!=='undefined'&&typeof window['" + eventName + "']==='function'){window['" + eventName + "']();}}catch(e){}";
				break;
			case "IvyEndcardShown":
			case "EndcardHidden":
				obj = "try{if(typeof window!=='undefined'&&window.IvyAnalyticsRuntime&&typeof window.IvyAnalyticsRuntime.endcardReady==='function'){window.IvyAnalyticsRuntime.endcardReady(" + ((eventName == "IvyEndcardShown") ? "true" : "false") + ");}}catch(e){}";
				break;
			case "SceneReady":
				obj = "try{if(typeof window!=='undefined'&&window.IvyAnalyticsRuntime&&typeof window.IvyAnalyticsRuntime.sceneReady==='function'){window.IvyAnalyticsRuntime.sceneReady();}}catch(e){}";
				break;
			}
			string script = (string)obj;
			Application.ExternalEval(script);
		}

		private static bool IsFinite(double value)
		{
			return !double.IsNaN(value) && !double.IsInfinity(value);
		}
	}
}
