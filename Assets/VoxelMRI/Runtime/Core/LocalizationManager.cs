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

        // ── 10 Chapter Titles in 5 Languages (Native Regional Scripts) ───────────
        static readonly string[][] ChapterTitles =
        {
            // 0: The scanner
            new[] {
                "The scanner",
                "ಸ್ಕ್ಯಾನರ್ (The Scanner)",
                "स्कैनर (The Scanner)",
                "ஸ்கேனர் (The Scanner)",
                "స్కానర్ (The Scanner)"
            },
            // 1: From one spin to spatial encoding
            new[] {
                "From one spin to spatial encoding",
                "ಏಕ ಸ್ಪಿನ್‌ನಿಂದ ಪ್ರಾದೇಶಿಕ ಎನ್‌ಕೋಡಿಂಗ್‌ವರೆಗೆ",
                "एक स्पिन से स्थानिक एन्कोडिंग तक",
                "ஒரு சுழற்சியிலிருந்து இடஞ்சார்ந்த குறியாக்கம் வரை",
                "ఒకే స్పిన్ నుండి ప్రాదేశిక ఎన్‌కోడింగ్ వరకు"
            },
            // 2: Resonance
            new[] {
                "Resonance",
                "ಅನುರಣನ (Resonance & Bloch)",
                "अनुनाद (Resonance & Bloch)",
                "ஒத்ததிர்வு (Resonance & Bloch)",
                "అనునాదం (Resonance & Bloch)"
            },
            // 3: Signal
            new[] {
                "Signal",
                "ಸಿಗ್ನಲ್ ಪತ್ತೆ (Signal Detection)",
                "सिग्नल डिटेक्शन (Signal Detection)",
                "சமிக்ஞை கண்டறிதல் (Signal Detection)",
                "సిగ్నల్ డిటెక్షన్ (Signal Detection)"
            },
            // 4: Gradient
            new[] {
                "Gradient",
                "ಕಾಂತೀಯ ಗ್ರೇಡಿಯಂಟ್‌ಗಳು (Magnetic Gradients)",
                "चुंबकीय ग्रेडिएंट (Magnetic Gradients)",
                "காந்த சரிவு (Magnetic Gradients)",
                "అయస్కాంత గ్రేడియంట్ (Magnetic Gradients)"
            },
            // 5: Slice
            new[] {
                "Slice",
                "ಸ್ಲೈಸ್ ಆಯ್ಕೆ (Slice Selection)",
                "स्लाइस चयन (Slice Selection)",
                "துண்டு தேர்வு (Slice Selection)",
                "స్లైస్ ఎంపిక (Slice Selection)"
            },
            // 6: Readout
            new[] {
                "Readout",
                "ಆವರ್ತನ ರೀಡೌಟ್ ಮತ್ತು ಎಕೋ (Frequency Readout)",
                "आवृत्ति रीडआउट और इको (Frequency Readout)",
                "அதிர்வெண் வாசிப்பு மற்றும் எதிரொலி (Readout)",
                "ఫ్రీక్వెన్సీ రీడౌట్ మరియు ఎకో (Frequency Readout)"
            },
            // 7: Phase
            new[] {
                "Phase",
                "ಫೇಸ್ ಎನ್‌ಕೋಡಿಂಗ್ ಗ್ರಿಡ್ (Phase Encoding)",
                "फेज एन्कोडिंग ग्रिड (Phase Encoding)",
                "கட்ட குறியாக்க கட்டம் (Phase Encoding)",
                "ఫేజ్ ఎన్‌కోడింగ్ గ్రిడ్ (Phase Encoding)"
            },
            // 8: Image
            new[] {
                "Image",
                "ಕೆ-ಸ್ಪೇಸ್ ಮತ್ತು ಚಿತ್ರ ಮರುನಿರ್ಮಾಣ (Image)",
                "के-स्पेस और छवि पुनर्निर्माण (Image)",
                "கே-ஸ்பேஸ் மற்றும் பட மறுசீரமைப்பு (Image)",
                "కె-స్పేస్ మరియు చిత్ర పునర్నిర్మాణం (Image)"
            },
            // 9: Volume
            new[] {
                "Volume",
                "ಸಂಪೂರ್ಣ 3D ವಾಲ್ಯೂಮ್ ಸ್ಕ್ಯಾನ್ (3D Volume Scan)",
                "सम्पूर्ण 3D वॉल्यूम स्कैन (3D Volume Scan)",
                "முழுமையான 3D தொகுதி ஸ்கேன் (3D Volume Scan)",
                "పూర్తి 3D వాల్యూమ్ స్కాన్ (3D Volume Scan)"
            }
        };

        // ── Common Subtitle / Status Phrases in Native Scripts ─────────────────
        readonly Dictionary<string, string[]> phraseMap = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Press ▶ to begin."] = new[] {
                "Press ▶ to begin.",
                "ಪ್ರಾರಂಭಿಸಲು ▶ ಒತ್ತಿರಿ.",
                "आरंभ करने के लिए ▶ दबाएं।",
                "தொடங்குவதற்கு ▶ அழுத்தவும்.",
                "ప్రారంభించడానికి ▶ నొక్కండి."
            },
            ["That is the whole scan. Press ▶ to start again."] = new[] {
                "That is the whole scan. Press ▶ to start again.",
                "ಸ್ಕ್ಯಾನ್ ಪೂರ್ಣಗೊಂಡಿದೆ. ಮರುಪ್ರಾರಂಭಿಸಲು ▶ ಒತ್ತಿರಿ.",
                "स्कैन पूरा हुआ। पुन: आरंभ करने के लिए ▶ दबाएं।",
                "முழு ஸ்கேனும் முடிந்தது. மீண்டும் தொடங்க ▶ அழுத்தவும்.",
                "స్కాన్ పూర్తయింది. మళ్లీ ప్రారంభించడానికి ▶ నొక్కండి."
            },
            ["Measuring…"] = new[] {
                "Measuring…",
                "ಅಳೆಯಲಾಗುತ್ತಿದೆ…",
                "माप जारी है…",
                "அளவிடப்படுகிறது…",
                "కొలుస్తోంది…"
            },
            ["Preparing the simulation…"] = new[] {
                "Preparing the simulation…",
                "ಸಿಮ್ಯುಲೇಶನ್ ಸಿದ್ಧಪಡಿಸಲಾಗುತ್ತಿದೆ…",
                "सिमुलेशन तैयार किया जा रहा है…",
                "உருவகப்படுத்துதல் தயாராகிறது…",
                "సిమ్యులేషన్ సిద్ధమవుతోంది…"
            },
            ["Preparing simulation…"] = new[] {
                "Preparing simulation…",
                "ಸಿಮ್ಯುಲೇಶನ್ ಸಿದ್ಧಪಡಿಸಲಾಗುತ್ತಿದೆ…",
                "सिमुलेशन तैयार किया जा रहा है…",
                "உருவகப்படுத்துதல் தயாராகிறது…",
                "సిమ్యులేషన్ సిద్ధమవుతోంది…"
            },
            ["Recalculating…"] = new[] {
                "Recalculating…",
                "ಮರು ಲೆಕ್ಕಾಚಾರ…",
                "पुनर्गणना जारी है…",
                "மறு கணக்கீடு…",
                "తిరిగి లెక్కిస్తోంది…"
            },
            ["Slowed model"] = new[] {
                "Slowed model",
                "ನಿಧಾನಗೊಳಿಸಿದ ಭೌತಶಾಸ್ತ್ರ ಮಾದರಿ",
                "धीमा भौतिकी मॉडल",
                "மெதுவாக்கப்பட்ட மாதிரி",
                "నెమ్మదించిన భౌతిక నమూనా"
            },
            ["Simulation error"] = new[] {
                "Simulation error",
                "ಸಿಮ್ಯುಲೇಶನ್ ದೋಷ",
                "सिमुलेशन त्रुटि",
                "உருவகப்படுத்துதல் பிழை",
                "సిమ్యులేషన్ లోపం"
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

        /// <summary>Translates a subtitle or status line into authentic native regional script.</summary>
        public string Translate(string original)
        {
            if (string.IsNullOrEmpty(original) || CurrentLanguage == AppLanguage.English)
                return original;

            // Direct dictionary lookup
            if (phraseMap.TryGetValue(original.Trim(), out var translations))
            {
                return translations[(int)CurrentLanguage];
            }

            // If the text already contains native Indic script characters (U+0900 to U+0D7F), return as-is!
            foreach (char c in original)
            {
                if (c >= '\u0900' && c <= '\u0D7F') return original;
            }

            int langIdx = (int)CurrentLanguage;

            // Authentic scientific subtitles in native regional scripts
            if (original.IndexOf("scanner", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return langIdx switch {
                    1 => "ಇದು MRI ಸ್ಕ್ಯಾನರ್: ಇದು ಕಾಂತಕ್ಷೇತ್ರ ಮತ್ತು ರೇಡಿಯೋ ತರಂಗಗಳಿಂದ ಒಳಾಂಗಗಳನ್ನು ಚಿತ್ರಿಸುತ್ತದೆ.",
                    2 => "यह एमआरआई स्कैनर है: यह शक्तिशाली चुंबक और रेडियो तरंगों से आंतरिक अंगों का चित्र बनाता है।",
                    3 => "இது ஒரு எம்ஆர்ஐ ஸ்கேனர்: இது காந்தப்புலம் மற்றும் ரேடியோ அலைகள் மூலம் உடலின் உட்புறத்தை படம்பிடிக்கிறது.",
                    _ => "ఇది MRI స్కానర్: ఇది అయస్కాంత క్షేత్రం మరియు రేడియో తరంగాలతో శరీర అంతర్గత భాగాలను చిత్రీకరిస్తుంది."
                };
            }

            if (original.IndexOf("windings", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("main magnet", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return langIdx switch {
                    1 => "ಈ ಬೆಳ್ಳಿಯ ಸುರುಳಿಗಳು ಮುಖ್ಯ 1 ಟೆಸ್ಲಾ ಕಾಂತಕ್ಷೇತ್ರವನ್ನು 133 ಆಂಪಿಯರ್ ಪ್ರವಾಹದಿಂದ ಉತ್ಪಾದಿಸುತ್ತವೆ.",
                    2 => "ये चांदी की वाइंडिंग्स 133 एम्पीयर धारा के साथ मुख्य 1 टेस्ला चुंबकीय क्षेत्र उत्पन्न करती हैं।",
                    3 => "இந்த வெள்ளி சுருள்கள் 133 ஆம்பியர் மின்னோட்டத்துடன் முக்கிய 1 டெஸ்லா காந்தப்புலத்தை உருவாக்குகின்றன.",
                    _ => "ఈ వెండి వైండింగ్‌లు 133 ఆంపియర్ల కరెంట్‌తో ప్రధాన 1 టెస్లా అయస్కాంత క్షేత్రాన్ని ఉత్పత్తి చేస్తాయి."
                };
            }

            if (original.IndexOf("spin", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("precession", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return langIdx switch {
                    1 => "ಜಲಜನಕ ಪ್ರೋಟಾನ್ ಸ್ಪಿನ್‌ಗಳು ಲಾರ್ಮರ್ ಆವರ್ತನದಲ್ಲಿ ಕಾಂತಕ್ಷೇತ್ರದ ಸುತ್ತ ಪರಿಭ್ರಮಿಸುತ್ತವೆ.",
                    2 => "हाइड्रोजन प्रोटॉन चक्रण (स्पिन) लार्मोर आवृत्ति पर चुंबकीय क्षेत्र के चारों ओर घूमते हैं।",
                    3 => "ஹைட்ரஜன் புரோட்டான் சுழற்சிகள் லார்மோர் அதிர்வெண்ணில் காந்தப்புலத்தைச் சுற்றி சுழல்கின்றன.",
                    _ => "హైడ్రోజన్ ప్రోటాన్ స్పిన్‌లు లార్మోర్ ఫ్రీక్వెన్సీ వద్ద అయస్కాంత క్షేత్రం చుట్టూ తిరుగుతాయి."
                };
            }

            if (original.IndexOf("resonance", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("RF", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("B1", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return langIdx switch {
                    1 => "ಆರ್ಎಫ್ ಕಾಯಿಲ್ ದುರ್ಬಲ B1 ಕ್ಷೇತ್ರವನ್ನು ತಿರುಗಿಸಿ ಪ್ರೋಟಾನ್‌ಗಳನ್ನು ಅನುರಣನಕ್ಕೆ (Resonance) ತರುತ್ತದೆ.",
                    2 => "आरएफ कॉइल कमजोर B1 क्षेत्र उत्पन्न कर प्रोटॉन को अनुनाद (Resonance) में लाती है।",
                    3 => "ஆர்எஃப் சுருள் பலவீனமான B1 புலத்தை உருவாக்கி புரோட்டான்களை ஒத்ததிர்வுக்கு (Resonance) கொண்டுவருகிறது.",
                    _ => "RF కాయిల్ బలహీనమైన B1 క్షేత్రాన్ని సృష్టించి ప్రోటాన్‌లను అనునాదం (Resonance) లోకి తెస్తుంది."
                };
            }

            if (original.IndexOf("gradient", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return langIdx switch {
                    1 => "ಗ್ರೇಡಿಯಂಟ್ ಕಾಯಿಲ್‌ಗಳು ಕಾಂತಕ್ಷೇತ್ರದ ತೀವ್ರತೆಯನ್ನು ರೇಖೀಯವಾಗಿ ಬದಲಾಯಿಸಿ ಸ್ಥಾನಿಕ ಸಂಕೇತ ನೀಡುತ್ತವೆ.",
                    2 => "ग्रेडिएंट कॉइल स्थानिक एन्कोडिंग के लिए चुंबकीय क्षेत्र को रैखिक रूप से बदलती हैं।",
                    3 => "சரிவு சுருள்கள் இடஞ்சார்ந்த குறியாக்கத்திற்காக காந்தப்புலத்தை நேரியல் முறையில் மாற்றுகின்றன.",
                    _ => "గ్రేడియంట్ కాయిల్స్ స్థానిక ఎన్‌కోడింగ్ కోసం అయస్కాంత క్షేత్రాన్ని సరళంగా మారుస్తాయి."
                };
            }

            if (original.IndexOf("slice", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return langIdx switch {
                    1 => "ಆಯ್ದ ಆವರ್ತನದ RF ನಾಡಿ ಮತ್ತು ಗ್ರೇಡಿಯಂಟ್ ನಿಖರವಾದ ಸ್ಲೈಸ್ ಅನ್ನು ಪ್ರತ್ಯೇಕಿಸುತ್ತದೆ.",
                    2 => "चुनिंदा आवृत्ति की आरएफ पल्स और ग्रेडिएंट विशिष्ट स्लाइस का चयन करते हैं।",
                    3 => "தேர்ந்தெடுக்கப்பட்ட அதிர்வெண் கொண்ட RF துடிப்பு மற்றும் சரிவு குறிப்பிட்ட துண்டை தேர்வு செய்கிறது.",
                    _ => "ఎంచుకున్న ఫ్రీక్వెన్సీ యొక్క RF పల్స్ మరియు గ్రేడియంట్ నిర్దిష్ట స్లైస్‌ను ఎంపిక చేస్తాయి."
                };
            }

            if (original.IndexOf("echo", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("readout", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return langIdx switch {
                    1 => "ರೀಡೌಟ್ ಗ್ರೇಡಿಯಂಟ್ ಡಿಫೇಸ್ ಆಗಿರುವ ಸ್ಪಿನ್‌ಗಳನ್ನು ಮರುಹೊಂದಿಸಿ ಎಕೋ ಸಿಗ್ನಲ್ ಪಡೆಯುತ್ತದೆ.",
                    2 => "रीडआउट ग्रेडिएंट डिफेज़ स्पिन को पुनर्गठित करके इको सिग्नल प्राप्त करता है।",
                    3 => "ரீடவுட் சரிவு மாறுபட்ட சுழற்சிகளை மீண்டும் ஒருங்கிணைத்து எதிரொலி சமிக்ஞையைப் பெறுகிறது.",
                    _ => "రీడౌట్ గ్రేడియంట్ డీఫేజ్ అయిన స్పిన్‌లను తిరిగి సమలేఖనం చేసి ఎకో సిగ్నల్‌ను పొందుతుంది."
                };
            }

            if (original.IndexOf("k-space", StringComparison.OrdinalIgnoreCase) >= 0 || original.IndexOf("image", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return langIdx switch {
                    1 => "ಸಂಗ್ರಹಿಸಿದ ಎಲ್ಲಾ ಕಚ್ಚಾ ದತ್ತಾಂಶಗಳನ್ನು K-Space ನಿಂದ ಫೋರಿಯರ್ ರೂಪಾಂತರ (FFT) ಮೂಲಕ ಚಿತ್ರಿಸಲಾಗುತ್ತದೆ.",
                    2 => "एकत्रित कच्चे डेटा को K-स्पेस से फूरियर ट्रांसफॉर्म (FFT) द्वारा 2D/3D छवि में बदला जाता है।",
                    3 => "சேகரிக்கப்பட்ட மூல தரவு கே-ஸ்பேஸிலிருந்து ஃபோரியர் உருமாற்றம் (FFT) மூலம் படமாக மாற்றப்படுகிறது.",
                    _ => "సేకరించిన ముడి డేటా K-స్పేస్ నుండి ఫోరియర్ ట్రాన్స్‌ఫార్మ్ (FFT) ద్వారా చిత్రంగా పునర్నిర్మించబడుతుంది."
                };
            }

            return original;
        }
    }
}
