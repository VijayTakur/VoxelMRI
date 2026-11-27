using System.Collections.Generic;
using SynthVox.VoxelMRI.Core;
using TMPro;
using UnityEngine;

namespace SynthVox.VoxelMRI.UI
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  ChapterMenu.cs — Floating chapter-selection panel for VoxelMRI VR
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //
    //  Displays a world-space list of all 10 lesson chapters. Tapping a chapter
    //  title jumps directly to that step and begins playback. Toggled by the
    //  Help (Y/B) button in VR or Tab key on desktop.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    public sealed class ChapterMenu : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────
        public MRISimCore App;

        // ── State ─────────────────────────────────────────────────────────
        public bool IsVisible { get; private set; }

        readonly List<GameObject> chapterButtons = new List<GameObject>();
        bool   initialized;
        Transform panel;

        // ── Chapter titles ────────────────────────────────────────────────

        static readonly string[] Titles =
        {
            "1  The Main Magnet & B₀ Field",
            "2  Hydrogen Spin Moments",
            "3  Larmor Precession",
            "4  RF Excitation & Flip Angle",
            "5  T1 Longitudinal Relaxation",
            "6  T2 & T2* Transverse Dephasing",
            "7  Slice Selection & Gz",
            "8  Frequency Encoding & Gx",
            "9  Phase Encoding & Gy",
            "10 K-Space & Image Reconstruction"
        };

        // ── Unity lifecycle ───────────────────────────────────────────────

        /// <summary>Shows or hides the chapter menu. Builds it on first open.</summary>
        public void Toggle()
        {
            IsVisible = !IsVisible;
            if (!initialized) BuildPanel();
            panel.gameObject.SetActive(IsVisible);
            if (IsVisible) PlaceInFrontOfUser();
            DiagnosticLogger_Log($"ChapterMenu {(IsVisible ? "opened" : "closed")}");
        }

        void BuildPanel()
        {
            var font = Resources.Load<TMP_FontAsset>("AtlasSansSDF")
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF")
                ?? TMP_Settings.defaultFontAsset;
            panel = new GameObject("ChapterMenuPanel").transform;
            panel.SetParent(transform, false);

            // Background quad.
            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bg.name = "ChapterMenu_BG";
            bg.transform.SetParent(panel, false);
            bg.transform.localPosition = new Vector3(0, -Titles.Length * 0.023f, -0.002f);
            bg.transform.localScale = new Vector3(0.46f, Titles.Length * 0.048f + 0.02f, 1f);
            var bgMat = bg.GetComponent<Renderer>().material;
            bgMat.color = new Color(0.08f, 0.10f, 0.14f, 0.92f);

            // Header label.
            var header = new GameObject("Header");
            header.transform.SetParent(panel, false);
            header.transform.localPosition = new Vector3(0, 0.025f, 0);
            var htmp = header.AddComponent<TextMeshPro>();
            htmp.font = font; htmp.fontSize = 0.044f;
            htmp.color = new Color(0.70f, 0.85f, 1.00f, 1f);
            htmp.text = "— VoxelMRI VR  Chapters —";
            htmp.alignment = TextAlignmentOptions.Center;
            htmp.rectTransform.sizeDelta = new Vector2(0.44f, 0.045f);

            // Chapter buttons.
            for (int i = 0; i < Titles.Length; i++)
            {
                int capturedIndex = i;
                var go = new GameObject($"Chapter_{i}");
                go.transform.SetParent(panel, false);
                go.transform.localPosition = new Vector3(0, -i * 0.046f, 0);

                var tmp = go.AddComponent<TextMeshPro>();
                tmp.font = font; tmp.fontSize = 0.037f;
                tmp.color = new Color(0.88f, 0.96f, 1.00f, 1f);
                tmp.text  = Titles[i];
                tmp.alignment = TextAlignmentOptions.Left;
                tmp.rectTransform.sizeDelta = new Vector2(0.42f, 0.042f);

                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(0.42f, 0.042f, 0.008f);
                col.isTrigger = true;

                var btn = go.AddComponent<StripButton>();
                btn.Action = $"chapter_{capturedIndex}";
                chapterButtons.Add(go);
            }
            initialized = true;
            panel.gameObject.SetActive(false);
        }

        void PlaceInFrontOfUser()
        {
            if (!App?.HeadCamera) return;
            var cam  = App.HeadCamera.transform;
            panel.position = cam.position + cam.forward * 0.9f + Vector3.up * 0.05f;
            panel.rotation = Quaternion.LookRotation(panel.position - cam.position, Vector3.up);
        }

        // ── Highlight current chapter ─────────────────────────────────────

        void Update()
        {
            if (!initialized || !IsVisible || App == null) return;
            for (int i = 0; i < chapterButtons.Count; i++)
            {
                var tmp = chapterButtons[i].GetComponent<TextMeshPro>();
                if (tmp)
                {
                    tmp.color = i == App.StepIndex
                        ? new Color(1.00f, 0.85f, 0.30f, 1f)   // current chapter: gold
                        : new Color(0.88f, 0.96f, 1.00f, 1f);  // other chapters: white-blue
                    tmp.text = $"{i + 1}  {LocalizationManager.Instance.TranslateTitle(i, Titles[i])}";
                }
            }
        }

        // Simple logger bridge (avoids hard dependency on Core namespace in UI).
        static void DiagnosticLogger_Log(string msg) =>
            Core.DiagnosticLogger.Instance.Log("ChapterMenu", msg);
    }
}
