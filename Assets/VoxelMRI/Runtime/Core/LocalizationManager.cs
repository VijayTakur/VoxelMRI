using System;
using System.Collections.Generic;
using UnityEngine;

namespace SynthVox.VoxelMRI.Core
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  LocalizationManager.cs — Multi-Language Subtitles & Regional UI
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //
    //  Provides localized chapter titles, navigation labels, and subtitles
    //  in English, Kannada (KN), Hindi (HI), Tamil (TA), and Telugu (TE).
    //  Supports on-the-fly language cycling from the narration strip.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    public enum AppLanguage
    {
        English = 0,
        Kannada = 1,
        Hindi   = 2,
        Tamil   = 3,
        Telugu  = 4
    }

    public sealed class LocalizationManager
    {
        static LocalizationManager instance;
        public static LocalizationManager Instance => instance ??= new LocalizationManager();

        public AppLanguage CurrentLanguage { get; private set; } = AppLanguage.English;
        public event Action<AppLanguage> OnLanguageChanged;

        public string CurrentCode => CurrentLanguage switch
        {
            AppLanguage.Kannada => "KN",
            AppLanguage.Hindi   => "HI",
            AppLanguage.Tamil   => "TA",
            AppLanguage.Telugu  => "TE",
            _                   => "EN"
        };

        public string CurrentName => CurrentLanguage switch
        {
            AppLanguage.Kannada => "Kannada (KN)",
            AppLanguage.Hindi   => "Hindi (HI)",
            AppLanguage.Tamil   => "Tamil (TA)",
            AppLanguage.Telugu  => "Telugu (TE)",
            _                   => "English (EN)"
        };

        // ── 10 Chapter Titles in 5 Languages ─────────────────────────────
        static readonly string[][] ChapterTitles =
        {
            // 0: The scanner
            new[] {
                "The scanner",
                "[KN] The Scanner (Scanner Parichaya)",
                "[HI] The Scanner (Scanner Parichay)",
                "[TA] The Scanner (Scanner Arimugam)",
                "[TE] The Scanner (Scanner Parichayam)"
            },
            // 1: From one spin to spatial encoding
            new[] {
                "From one spin to spatial encoding",
                "[KN] Spin to Spatial (Pradesika Encoding)",
                "[HI] Spin to Spatial (Sthanik Encoding)",
                "[TA] Spin to Spatial (Idanjaarntha Encoding)",
                "[TE] Spin to Spatial (Pradesika Encoding)"
            },
            // 2: Resonance
            new[] {
                "Resonance",
                "[KN] Resonance (Anuranana & Bloch)",
                "[HI] Resonance (Anunaad & Bloch)",
                "[TA] Resonance (Othathirvu & Bloch)",
                "[TE] Resonance (Anunaadam & Bloch)"
            },
            // 3: Signal
            new[] {
                "Signal",
                "[KN] Signal Detection (Antenna Signal)",
                "[HI] Signal Detection (Antenna Signal)",
                "[TA] Signal Detection (Antenna Signal)",
                "[TE] Signal Detection (Antenna Signal)"
            },
            // 4: Gradient
            new[] {
                "Gradient",
                "[KN] Magnetic Gradients (Kaantiya Gradient)",
                "[HI] Magnetic Gradients (Chumbakiya Gradient)",
                "[TA] Magnetic Gradients (Kaantha Saaivu)",
                "[TE] Magnetic Gradients (Ayaskanta Gradient)"
            },
            // 5: Slice
            new[] {
                "Slice",
                "[KN] Slice Selection (Slice Aayke)",
                "[HI] Slice Selection (Slice Chayan)",
                "[TA] Slice Selection (Thundu Thervu)",
                "[TE] Slice Selection (Slice Empika)"
            },
            // 6: Readout
            new[] {
                "Readout",
                "[KN] Frequency Readout (Aavrutti & Echo)",
                "[HI] Frequency Readout (Aavriti & Echo)",
                "[TA] Frequency Readout (Athirven & Echo)",
                "[TE] Frequency Readout (Frequency & Echo)"
            },
            // 7: Phase
            new[] {
                "Phase",
                "[KN] Phase Encoding (Phase Grid)",
                "[HI] Phase Encoding (Phase Grid)",
                "[TA] Phase Encoding (Phase Grid)",
                "[TE] Phase Encoding (Phase Grid)"
            },
            // 8: Image
            new[] {
                "Image",
                "[KN] Image Reconstruction (K-Space Chitra)",
                "[HI] Image Reconstruction (K-Space Chitra)",
                "[TA] Image Reconstruction (K-Space Padam)",
                "[TE] Image Reconstruction (K-Space Chithram)"
            },
            // 9: Volume
            new[] {
                "Volume",
                "[KN] 3D Volume Scan (Purna 3D Scan)",
                "[HI] 3D Volume Scan (Sampoorna 3D Scan)",
                "[TA] 3D Volume Scan (Muzhumai 3D Scan)",
                "[TE] 3D Volume Scan (Poorthi 3D Scan)"
            }
        };

        // ── Common Subtitle / Status Phrases ──────────────────────────────
        readonly Dictionary<string, string[]> phraseMap = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Press ▶ to begin."] = new[] {
                "Press ▶ to begin.",
                "[KN] Press ▶ to begin (Prarambhisalu ▶ ottiri)",
                "[HI] Press ▶ to begin (Aarambh karne ke liye ▶ dabayein)",
                "[TA] Press ▶ to begin (Thodanga ▶ azhuthavum)",
                "[TE] Press ▶ to begin (Prarambhinchadaniki ▶ nokkandi)"
            },
            ["That is the whole scan. Press ▶ to start again."] = new[] {
                "That is the whole scan. Press ▶ to start again.",
                "[KN] Scan complete. Press ▶ to restart.",
                "[HI] Scan complete. Press ▶ to restart.",
                "[TA] Scan complete. Press ▶ to restart.",
                "[TE] Scan complete. Press ▶ to restart."
            },
            ["Measuring…"] = new[] {
                "Measuring…",
                "[KN] Measuring… (Alethe maadalaaguttide)",
                "[HI] Measuring… (Maap jaari hai)",
                "[TA] Measuring… (Alavidapadugiradhu)",
                "[TE] Measuring… (Kolusthondi)"
            },
            ["Preparing the simulation…"] = new[] {
                "Preparing the simulation…",
                "[KN] Preparing simulation… (Siddhapadisalaaguttide)",
                "[HI] Preparing simulation… (Taiyaar ho raha hai)",
                "[TA] Preparing simulation… (Thayaaraagiradhu)",
                "[TE] Preparing simulation… (Siddhamavuthondi)"
            },
            ["Preparing simulation…"] = new[] {
                "Preparing simulation…",
                "[KN] Preparing simulation… (Siddhapadisalaaguttide)",
                "[HI] Preparing simulation… (Taiyaar ho raha hai)",
                "[TA] Preparing simulation… (Thayaaraagiradhu)",
                "[TE] Preparing simulation… (Siddhamavuthondi)"
            },
            ["Recalculating…"] = new[] {
                "Recalculating…",
                "[KN] Recalculating… (Maru lekkachaara)",
                "[HI] Recalculating… (Punarganana jaari hai)",
                "[TA] Recalculating… (Maru kanakkidu)",
                "[TE] Recalculating… (Tirigi lekkisthondi)"
            },
            ["Slowed model"] = new[] {
                "Slowed model",
                "[KN] Slowed model (Nidhaanagolisida maadari)",
                "[HI] Slowed model (Dheema model)",
                "[TA] Slowed model (Medhuvaakkappatta maadhiri)",
                "[TE] Slowed model (Nemmadhinchina model)"
            },
            ["Simulation error"] = new[] {
                "Simulation error",
                "[KN] Simulation error (Dosha)",
                "[HI] Simulation error (Truti)",
                "[TA] Simulation error (Pizhai)",
                "[TE] Simulation error (Lopam)"
            }
        };

        /// <summary>Cycles to the next regional language.</summary>
        public AppLanguage CycleLanguage()
        {
            CurrentLanguage = (AppLanguage)(((int)CurrentLanguage + 1) % 5);
            OnLanguageChanged?.Invoke(CurrentLanguage);
            DiagnosticLogger.Instance.Log("LocalizationManager", $"Switched language to: {CurrentName} [{CurrentCode}]");
            return CurrentLanguage;
        }

        /// <summary>Directly sets the active language.</summary>
        public void SetLanguage(AppLanguage language)
        {
            if (CurrentLanguage == language) return;
            CurrentLanguage = language;
            OnLanguageChanged?.Invoke(CurrentLanguage);
            DiagnosticLogger.Instance.Log("LocalizationManager", $"Set language to: {CurrentName} [{CurrentCode}]");
        }

        /// <summary>Translates a lesson chapter title.</summary>
        public string TranslateTitle(int stepIndex, string defaultTitle = "")
        {
            if (CurrentLanguage == AppLanguage.English) return string.IsNullOrEmpty(defaultTitle) ? (stepIndex >= 0 && stepIndex < ChapterTitles.Length ? ChapterTitles[stepIndex][0] : "") : defaultTitle;
            if (stepIndex >= 0 && stepIndex < ChapterTitles.Length)
            {
                return ChapterTitles[stepIndex][(int)CurrentLanguage];
            }
            return defaultTitle;
        }

        /// <summary>Translates a subtitle or status line.</summary>
        public string Translate(string original)
        {
            if (string.IsNullOrEmpty(original) || CurrentLanguage == AppLanguage.English)
                return original;

            // Direct dictionary lookup
            if (phraseMap.TryGetValue(original.Trim(), out var translations))
            {
                return translations[(int)CurrentLanguage];
            }

            // Keyword heuristics for lesson cues
            int langIdx = (int)CurrentLanguage;
            if (original.IndexOf("scanner", StringComparison.OrdinalIgnoreCase) >= 0)
                return PrependPrefix(original, langIdx switch {
                    1 => "[KN - Kannada: Scanner Parichaya] ",
                    2 => "[HI - Hindi: Scanner Parichay] ",
                    3 => "[TA - Tamil: Scanner Arimugam] ",
                    _ => "[TE - Telugu: Scanner Parichayam] "
                });

            if (original.IndexOf("spin", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("precession", StringComparison.OrdinalIgnoreCase) >= 0)
                return PrependPrefix(original, langIdx switch {
                    1 => "[KN - Kannada: Spin Precession] ",
                    2 => "[HI - Hindi: Spin Precession] ",
                    3 => "[TA - Tamil: Spin Iyakkam] ",
                    _ => "[TE - Telugu: Spin Precession] "
                });

            if (original.IndexOf("resonance", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("RF", StringComparison.OrdinalIgnoreCase) >= 0)
                return PrependPrefix(original, langIdx switch {
                    1 => "[KN - Kannada: RF Anuranana] ",
                    2 => "[HI - Hindi: RF Anunaad] ",
                    3 => "[TA - Tamil: RF Othathirvu] ",
                    _ => "[TE - Telugu: RF Anunaadam] "
                });

            if (original.IndexOf("gradient", StringComparison.OrdinalIgnoreCase) >= 0)
                return PrependPrefix(original, langIdx switch {
                    1 => "[KN - Kannada: Gradient Kshetra] ",
                    2 => "[HI - Hindi: Magnetic Gradient] ",
                    3 => "[TA - Tamil: Kaantha Saaivu] ",
                    _ => "[TE - Telugu: Ayaskanta Gradient] "
                });

            if (original.IndexOf("slice", StringComparison.OrdinalIgnoreCase) >= 0)
                return PrependPrefix(original, langIdx switch {
                    1 => "[KN - Kannada: Slice Aayke] ",
                    2 => "[HI - Hindi: Slice Chayan] ",
                    3 => "[TA - Tamil: Thundu Thervu] ",
                    _ => "[TE - Telugu: Slice Empika] "
                });

            if (original.IndexOf("k-space", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("image", StringComparison.OrdinalIgnoreCase) >= 0)
                return PrependPrefix(original, langIdx switch {
                    1 => "[KN - Kannada: K-Space Chitra] ",
                    2 => "[HI - Hindi: K-Space Chitra] ",
                    3 => "[TA - Tamil: K-Space Padam] ",
                    _ => "[TE - Telugu: K-Space Chithram] "
                });

            return PrependPrefix(original, langIdx switch {
                1 => "[KN - Kannada] ",
                2 => "[HI - Hindi] ",
                3 => "[TA - Tamil] ",
                _ => "[TE - Telugu] "
            });
        }

        static string PrependPrefix(string text, string prefix)
        {
            if (text.StartsWith("[")) return text;
            return prefix + text;
        }
    }
}
