using System;
using System.Collections.Generic;
using UnityEngine;

namespace SynthVox.VoxelMRI.Core
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  SessionTracker.cs — Per-session learning progress and interaction log
    //  SynthVox VoxelMRI VR  |  v1.0.0
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// Tracks user learning session data: steps completed, time spent per chapter, and
    /// interaction events. Progress is persisted to PlayerPrefs between application
    /// sessions so a returning student continues where they left off.
    /// </summary>
    public sealed class SessionTracker
    {
        // ── Identity ──────────────────────────────────────────────────────
        /// <summary>Student identifier stored in PlayerPrefs (default "Student01").</summary>
        public string StudentId { get; private set; }

        /// <summary>UTC time when the current session began.</summary>
        public DateTime SessionStart { get; private set; }

        // ── Progress ──────────────────────────────────────────────────────
        /// <summary>
        /// Highest chapter index the student has watched for more than 2 seconds
        /// (1-based so that 0 means no step seen yet).
        /// </summary>
        public int TotalStepsCompleted { get; private set; }

        /// <summary>Cumulative playback time across all sessions (seconds).</summary>
        public float TotalWatchTimeSeconds { get; private set; }

        readonly Dictionary<int, float> stepSeconds = new Dictionary<int, float>();
        readonly List<string> interactionLog        = new List<string>();
        const int MaxLogEntries = 300;

        // ── PlayerPrefs keys ──────────────────────────────────────────────
        const string KeyStudent = "vmri_student";
        const string KeySteps   = "vmri_steps";
        const string KeyTime    = "vmri_time";

        // ─────────────────────────────────────────────────────────────────

        public SessionTracker(string studentId)
        {
            StudentId    = string.IsNullOrEmpty(studentId) ? "Student01" : studentId;
            SessionStart = DateTime.UtcNow;
            LoadFromPrefs();
        }

        // ── Progress recording ────────────────────────────────────────────

        /// <summary>
        /// Called each frame while a step is playing. <paramref name="stepIndex"/> is 0-based;
        /// <paramref name="durationSec"/> is Time.unscaledDeltaTime.
        /// Steps watched for more than 2 s advance TotalStepsCompleted.
        /// </summary>
        public void RecordStepView(int stepIndex, float durationSec)
        {
            if (!stepSeconds.ContainsKey(stepIndex)) stepSeconds[stepIndex] = 0f;
            stepSeconds[stepIndex] += durationSec;
            TotalWatchTimeSeconds  += durationSec;
            if (stepSeconds[stepIndex] > 2f)
                TotalStepsCompleted = Math.Max(TotalStepsCompleted, stepIndex + 1);
        }

        /// <summary>Returns the total seconds spent on the given step index (0-based).</summary>
        public float StepWatchTime(int stepIndex) =>
            stepSeconds.TryGetValue(stepIndex, out float v) ? v : 0f;

        // ── Interaction log ───────────────────────────────────────────────

        /// <summary>Appends an action entry to the circular interaction log.</summary>
        public void LogInteraction(string action)
        {
            var entry = $"{DateTime.UtcNow:HH:mm:ss} – {action}";
            interactionLog.Add(entry);
            if (interactionLog.Count > MaxLogEntries)
                interactionLog.RemoveAt(0);
        }

        // ── Persistence ───────────────────────────────────────────────────

        /// <summary>Writes progress to PlayerPrefs (call on application pause/quit).</summary>
        public void SaveToPrefs()
        {
            PlayerPrefs.SetString(KeyStudent, StudentId);
            PlayerPrefs.SetInt(KeySteps,      TotalStepsCompleted);
            PlayerPrefs.SetFloat(KeyTime,     TotalWatchTimeSeconds);
            PlayerPrefs.Save();
        }

        void LoadFromPrefs()
        {
            if (PlayerPrefs.HasKey(KeyStudent) &&
                PlayerPrefs.GetString(KeyStudent) == StudentId)
            {
                TotalStepsCompleted   = PlayerPrefs.GetInt(KeySteps, 0);
                TotalWatchTimeSeconds = PlayerPrefs.GetFloat(KeyTime, 0f);
            }
        }

        // ── Reporting ─────────────────────────────────────────────────────

        /// <summary>Returns a compact one-line summary suitable for display in the HUD overlay.</summary>
        public string GetSessionSummary()
        {
            var dur = DateTime.UtcNow - SessionStart;
            return $"Session: {dur.TotalMinutes:F1} min  |  Chapters seen: {TotalStepsCompleted}  |  Student: {StudentId}";
        }

        /// <summary>Returns the last <paramref name="n"/> interaction log entries as a single string.</summary>
        public string GetInteractionLog(int n = 20)
        {
            int start = Math.Max(0, interactionLog.Count - n);
            return string.Join("\n", interactionLog.GetRange(start, interactionLog.Count - start));
        }
    }
}
