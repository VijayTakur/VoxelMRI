using SynthVox.VoxelMRI.Core;
using TMPro;
using UnityEngine;

namespace SynthVox.VoxelMRI.UI
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  HUDOverlay.cs — Heads-up display for VoxelMRI VR
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //
    //  Renders a minimal floating panel showing: current protocol, acquisition
    //  status, chapter progress, session time, and frame cost (when enabled).
    //  On desktop the panel sits in front of the camera; in VR it attaches to
    //  the Strip control panel so it always faces the user.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    public sealed class HUDOverlay : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────
        public MRISimCore App;

        /// <summary>When false the overlay is invisible but still ticking.</summary>
        public bool IsVisible = true;

        // ── State ─────────────────────────────────────────────────────────
        TextMeshPro statusLine, protocolLine, progressLine, sessionLine, perfLine;
        float sessionTimerSec;
        bool  initialized;

        // ── Unity lifecycle ───────────────────────────────────────────────

        void Init()
        {
            var font = Resources.Load<TMP_FontAsset>("AtlasSansSDF")
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF")
                ?? TMP_Settings.defaultFontAsset;
            float lineH = 0.040f; // vertical spacing between lines

            statusLine   = MakeLabel("HUD_Status",   new Vector3(0,  lineH * 2, 0), 0.040f, font);
            protocolLine = MakeLabel("HUD_Protocol",  new Vector3(0,  lineH,     0), 0.035f, font);
            progressLine = MakeLabel("HUD_Progress",  new Vector3(0,  0,         0), 0.035f, font);
            sessionLine  = MakeLabel("HUD_Session",   new Vector3(0, -lineH,     0), 0.030f, font);
            perfLine     = MakeLabel("HUD_Perf",      new Vector3(0, -lineH * 2, 0), 0.028f, font);

            initialized = true;
        }

        TextMeshPro MakeLabel(string goName, Vector3 localPos, float size, TMP_FontAsset font)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font      = font;
            tmp.fontSize  = size;
            tmp.color     = new Color(0.90f, 0.95f, 1.00f, 0.88f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.rectTransform.sizeDelta = new Vector2(0.38f, 0.038f);
            return tmp;
        }

        void Update()
        {
            if (!App || !App.Ready) return;
            if (!initialized) Init();
            sessionTimerSec += Time.unscaledDeltaTime;
            SetVisible(IsVisible);
            if (!IsVisible) return;

            // Status line.
            if (statusLine)
            {
                string status = App.Status;
                if (string.IsNullOrEmpty(status))
                    status = App.Playing ? $"▶  {App.PlaybackRate}×" : "⏸  Paused";
                statusLine.text = status;
            }

            // Protocol line.
            if (protocolLine)
                protocolLine.text = $"{App.Protocol.ProtocolName}  |  B₀ = {App.Protocol.B0:F2} T  |  Slice = {App.Protocol.SliceThickness * 1000:F1} mm";

            // Progress line.
            if (progressLine)
            {
                int total = App.Lesson?.Steps?.Count ?? 0;
                progressLine.text = $"Chapter {App.StepIndex + 1} / {total}  |  Lang: {LocalizationManager.Instance.CurrentCode}";
            }

            // Session line.
            if (sessionLine)
                sessionLine.text = App.Tracker?.GetSessionSummary() ?? $"Session: {sessionTimerSec / 60f:F1} min";

            // Performance line (only when ShowFrameTimes).
            if (perfLine)
            {
                perfLine.gameObject.SetActive(App.ShowFrameTimes);
                if (App.ShowFrameTimes)
                {
                    var c = App.Cost;
                    perfLine.text = $"Clock {c.Clock:F1}ms  Sim {c.Sim:F1}ms  Scan {c.Scanner:F1}ms  Cube {c.Cube:F1}ms  Strip {c.Strip:F1}ms";
                }
            }
        }

        void SetVisible(bool show)
        {
            if (statusLine)   statusLine.gameObject.SetActive(show);
            if (protocolLine) protocolLine.gameObject.SetActive(show);
            if (progressLine) progressLine.gameObject.SetActive(show);
            if (sessionLine)  sessionLine.gameObject.SetActive(show);
        }
    }
}
