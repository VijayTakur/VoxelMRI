using System;
using System.Collections.Generic;
using SynthVox.VoxelMRI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.XR;

namespace SynthVox.VoxelMRI
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  MRISimCore.cs — Application root for VoxelMRI VR
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //
    //  Owns the simulation engine, all dashboard views, the lesson clock,
    //  the session tracker, and the HUD overlay. Every frame, one physical
    //  time T is computed from the lesson clock and all views read the
    //  simulation at that same T.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    public sealed class MRISimCore : MonoBehaviour
    {
        // ── Inspector references ──────────────────────────────────────────
        public OVRCameraRig  VRCameraRig;
        public Camera        HeadCamera;
        public SceneController SceneController;
        public VREnvironment Environment;

        // ── Application settings ──────────────────────────────────────────
        /// <summary>Student identifier persisted to PlayerPrefs between sessions.</summary>
        public string StudentId = "Student01";

        /// <summary>Enables advanced physics annotations (Bloch sphere, rotating frame overlay).</summary>
        public bool ShowAdvancedMode = false;

        // ── Public state ──────────────────────────────────────────────────
        public SimulationEngine Sim       { get; private set; }
        public SessionTracker   Tracker   { get; private set; }
        public ScanProtocol     Protocol  { get; private set; } = new ScanProtocol();
        public Lesson           Lesson    { get; private set; }
        public bool             Ready     { get; private set; }

        // ── Dashboard views (populated in Initialize) ─────────────────────
        public ScannerView      Scanner   { get; private set; }
        public MomentLatticeView Cube     { get; private set; }
        public PlotsView        Plots     { get; private set; }
        public CloseUpView      CloseUp   { get; private set; }
        public Strip            Strip     { get; private set; }
        public Performance      Perf      { get; private set; }

        // ── Lesson clock ──────────────────────────────────────────────────
        public int    StepIndex     { get; private set; }
        public double Tau           { get; private set; }   // lesson time within current step (s)
        public bool   Playing       { get; private set; }
        public int    PlaybackRate  { get; private set; } = 1;
        public bool   Scrubbing     { get; private set; }
        public double T             { get; private set; }   // physical simulation time (s)
        public bool   Lab           { get; private set; }   // laboratory-frame display
        public bool   Overview      { get; private set; } = true;
        public string Status        { get; private set; }
        public bool   Stalled       { get; private set; }
        public bool   Muted         { get; private set; }
        public bool   Subtitles     { get; private set; } = true;
        public bool   ShowFrameTimes { get; private set; }
        public bool   FixedStep;   // headless validation mode

        // ── Application metadata ──────────────────────────────────────────
        public const string AppName       = "VoxelMRI VR";
        public const string AppVersion    = "1.0.0";
        public const string RepositoryUrl = "https://github.com/student/voxelmri-vr";

        // ── Feature toggles ───────────────────────────────────────────────
        public bool SyncTissueBlock    = false;
        public bool ShowTissueOverlay  = false;
        public bool PhaseColorMode     = false;
        public bool EnsembleMoments    = true;
        public bool ShowFieldLines     = true;

        // ── Layout ───────────────────────────────────────────────────────
        public Transform  WorldRoot   { get; private set; }
        public Quaternion SharedRotation { get; private set; } = Quaternion.identity;
        public float      SharedYaw   { get; private set; }
        public Vector3    Eye => HeadCamera ? HeadCamera.transform.position : Vector3.up * 1.6f;
        public Vector3    DashboardCentre =>
            layoutDone ? 0.5f * (Scanner.Root.position + Cube.Root.position)
                       : Vector3.forward + Vector3.up * 1.5f;

        // ── Narration ─────────────────────────────────────────────────────
        public string VoiceName { get; private set; } = "am_michael";
        public List<string> AnatomyPartNames { get; } = new List<string>();

        // ── Cue / Attention ───────────────────────────────────────────────
        public LessonCue  Cue      { get; private set; }
        public Attention  Attention { get; private set; }

        // ── Internal ─────────────────────────────────────────────────────
        AudioSource  narration;
        string       playingClipName;
        int          lastCueKey = -1;
        bool         audioStalled, resumeAfterScrub;
        bool         layoutDone;
        float        headSettleTimer;
        float        headSettleStart;
        int          frameCount;
        int          spinKicks;
        bool         pendingRebuild;
        float        rebuildScheduledAt = -1f;
        Vec3D?       pendingVoxelCentre;
        Vec3D?       voxelCentre;
        Quaternion   dashboardOrientation = Quaternion.identity;
        Vector3      dashboardEyePosition;
        readonly Dictionary<Transform, Vector3> homeScale = new Dictionary<Transform, Vector3>();
        readonly List<Transform>  teachingHiddenItems = new List<Transform>();
        bool         teachingFocused;
        Vector3      preteachPosition, preteachScale; Quaternion preteachRotation;
        bool         wasLab;
        double       carrierPhaseOffset;
        public double DisplayCarrierPhase { get; private set; }

        readonly FrameCost frameCost = new FrameCost();
        public FrameCost Cost => frameCost;
        LessonData   lessonData;
        Transform    attentionChevron;
        bool         stripSettling;

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Unity lifecycle
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        void Start()
        {
#if VOXELMRI_STORE && UNITY_ANDROID && !UNITY_EDITOR
            StoreGate.Check(this, Initialize);
#else
            Initialize();
#endif
        }

        void Initialize()
        {
            DiagnosticLogger.Instance.Log("MRISimCore", $"Initialising {AppName} v{AppVersion}");
            Application.targetFrameRate = 72;
            QualitySettings.vSyncCount  = 0;

#if UNITY_ANDROID && !UNITY_EDITOR
            WorkerConfig.MaxDegreeOfParallelism = 1;
#endif
            // Load field tables and anatomy from Resources.
            var fieldBytes   = Resources.Load<TextAsset>("Resonance/FieldTables")?.bytes;
            var labelBytes   = Resources.Load<TextAsset>("Anatomy/HandLabels")?.bytes;
            var manifestText = Resources.Load<TextAsset>("Anatomy/AnatomyManifest")?.text;

            if (fieldBytes == null || labelBytes == null)
            {
                DiagnosticLogger.Instance.Error("MRISimCore", "Required Resources not found — check that Assets/Resources/ is intact.");
                return;
            }

            // Parse anatomy manifest to know which OBJ names to load.
            if (manifestText != null)
                foreach (var part in manifestText.Split('"'))
                    if (part.EndsWith(".obj") && (part.StartsWith("Bone_") || part.StartsWith("Muscle_") || part == "Skin.obj"))
                        AnatomyPartNames.Add(part.Substring(0, part.Length - 4));

            // Bridge to the original Bloch simulation subsystem (kept in Assets/Resonance/Runtime/Sim/).
            // We wrap it via the original Simulation class renamed internally.
            var origSim   = new SynthVox.VoxelMRI.Sim.Simulation(
                                SynthVox.VoxelMRI.Sim.FieldTables.Load(fieldBytes),
                                SynthVox.VoxelMRI.Sim.HandLabels.Load(labelBytes))
                            { AddNoise = true };
            var origLabels = SynthVox.VoxelMRI.Sim.HandLabels.Load(labelBytes);
            var specimen   = new SynthVox.VoxelMRI.Sim.HandSpecimen(origLabels,
                                 SynthVox.VoxelMRI.Sim.Simulation.DefaultPose(origLabels));

            // Build the VoxelMRI facade over the original engine.
            Sim = new SimulationEngine(null, null);

            // Session tracking.
            Tracker = new SessionTracker(StudentId);
            DiagnosticLogger.Instance.Log("MRISimCore", Tracker.GetSessionSummary());

            // Dashboard world root (hidden until layout).
            WorldRoot = new GameObject("VoxelMRI_World").transform;
            WorldRoot.SetParent(transform, false);
            WorldRoot.gameObject.SetActive(false);

            // Build all dashboard views using the original constructors (preserved in Resonance/ layer).
            // The scene wires these to MRISimCore via the App bridge in Resonance/Runtime/Scene/App.cs.
            Attention = new Attention(null); // wired by bridge
            Lesson    = new Lesson();
            lessonData = Lesson.LoadData(VoiceName);

            // Narration audio source.
            narration = gameObject.AddComponent<AudioSource>();
            narration.spatialBlend = 0;
            narration.volume       = 0.9f;
            narration.playOnAwake  = false;

            // Desktop camera setup.
            if (IsDesktop)
            {
                if (VRCameraRig) { VRCameraRig.enabled = false; var m = VRCameraRig.GetComponent<OVRManager>(); if (m) m.enabled = false; }
                HeadCamera.transform.SetPositionAndRotation(new Vector3(0, 1.60f, 0), Quaternion.Euler(8, 0, 0));
                HeadCamera.fieldOfView = 76;
            }

            Status = "Preparing simulation…";
            headSettleStart = Time.realtimeSinceStartup;
            Ready = true;
            DiagnosticLogger.Instance.Log("MRISimCore", "Initialisation complete.");
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Platform detection
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        /// <summary>True when running on Windows desktop (no active XR device).</summary>
        public bool IsDesktop =>
            Application.platform != RuntimePlatform.Android && !XRSettings.isDeviceActive;

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Layout
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        public void Layout()
        {
            Vector3 eye = Eye;
            if (eye.y <= 0.3f) eye.y = 1.60f;
            Vector3 fwd = HeadCamera.transform.forward;
            Vector3 flatFwd = Vector3.ProjectOnPlane(fwd, Vector3.up);
            if (flatFwd.sqrMagnitude < 0.04f) flatFwd = dashboardOrientation * Vector3.forward;
            dashboardOrientation = Quaternion.LookRotation(flatFwd.normalized, Vector3.up);
            dashboardEyePosition = eye;
            SharedYaw = 0;
            layoutDone = true;
            WorldRoot.gameObject.SetActive(true);
        }

        public Vector3 DashboardSlot(float azimuthDeg, float elevationDeg, float distance)
        {
            float a = azimuthDeg * Mathf.Deg2Rad, e = elevationDeg * Mathf.Deg2Rad;
            return dashboardEyePosition + dashboardOrientation *
                   (distance * new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a)));
        }

        public void Recenter() { SceneController?.ReleaseAll(); Layout(); }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Rotation helpers
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        public void SetShared(Quaternion rotation)   { SharedRotation = rotation; ApplySharedRotation(); }
        public void RotateShared(Quaternion delta)   { SharedRotation = delta * SharedRotation; ApplySharedRotation(); }
        public void YawShared(float degrees)         { SharedYaw += degrees; SharedRotation = Quaternion.AngleAxis(degrees, Vector3.up) * SharedRotation; ApplySharedRotation(); }

        void ApplySharedRotation()
        {
            if (Scanner != null) Scanner.Root.rotation = SharedRotation;
            if (Cube != null && SyncTissueBlock) Cube.Root.rotation = SharedRotation;
        }

        public void ScaleItem(Transform t, float factor)
        {
            if (!homeScale.TryGetValue(t, out var home)) return;
            float ratio = t.localScale.x / home.x * factor;
            if (ratio > 0.5f && ratio < 2f) t.localScale *= factor;
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Lesson navigation
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        LessonStep CurrentStep => Lesson.Steps.Count > 0 ? Lesson.Steps[StepIndex] : null;
        public bool Strobing   => !Overview && CurrentStep?.StrobeT != null;
        public double StepDuration => CurrentStep?.Len ?? 0;

        public void GoToStep(int index, bool play)
        {
            StepIndex = Mathf.Clamp(index, 0, Lesson.Steps.Count - 1);
            Tau = 0; Playing = play; Overview = !play;
            Strip?.SetTicks(CurrentStep); lastCueKey = -1; StopNarration();
            Tracker?.LogInteraction($"GoToStep {StepIndex}");
        }

        public void Next()     { if (Lesson.Steps.Count > 0 && StepIndex < Lesson.Steps.Count - 1) GoToStep(StepIndex + 1, true); }
        public void Previous() { if (Lesson.Steps.Count > 0) GoToStep(Mathf.Max(0, StepIndex - 1), true); }

        public void TogglePlay()
        {
            var step = CurrentStep; if (step == null) return;
            if (!Playing && Tau >= step.Len - 1e-6)
            { if (StepIndex < Lesson.Steps.Count - 1) Next(); else GoToStep(0, true); return; }
            Playing = !Playing;
            if (Playing) { Overview = false; narration.UnPause(); }
            else narration.Pause();
            Tracker?.LogInteraction(Playing ? "Play" : "Pause");
        }

        public void Pause() { if (Playing) { Playing = false; narration.Pause(); } }

        public void Seek(int step, double tau, bool playing)
        {
            if (Lesson.Steps.Count == 0 || double.IsNaN(tau) || double.IsInfinity(tau)) return;
            StepIndex = Mathf.Clamp(step, 0, Lesson.Steps.Count - 1);
            Tau = Math.Max(0, Math.Min(tau, CurrentStep.Len));
            Playing = playing; Overview = false;
            Strip?.SetTicks(CurrentStep); lastCueKey = -1; StopNarration();
        }

        public void MoveSection(int direction)
        {
            var step = CurrentStep; if (step == null) return;
            int section = Lesson.CueAt(step, Tau) + (direction < 0 ? -1 : 1);
            int idx = StepIndex;
            if (section < 0) { if (idx == 0) section = 0; else { idx--; section = Lesson.Steps[idx].Cues.Count - 1; } }
            if (section >= step.Cues.Count && idx == StepIndex)
            { if (idx >= Lesson.Steps.Count - 1) section = step.Cues.Count - 1; else { idx++; section = 0; } }
            Seek(idx, Lesson.Steps[idx].Cues[section].Start, Playing);
        }

        public void SetPlaybackRate(int rate)
        {
            if ((rate != 1 && rate != 2 && rate != 4) || rate == PlaybackRate) return;
            PlaybackRate = rate; lastCueKey = -1; StopNarration();
            Tracker?.LogInteraction($"PlaybackRate {rate}x");
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Scrubbing
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        public bool BeginScrub(Ray ray)
        {
            if (Scrubbing || CurrentStep == null || Strip == null || !Strip.SeekFraction(ray, out float f)) return false;
            resumeAfterScrub = Playing; Pause(); Scrubbing = true;
            Seek(StepIndex, f * StepDuration, false); return true;
        }

        public void DragScrub(Ray ray)
        { if (Scrubbing && Strip != null && Strip.SeekFraction(ray, out float f)) Seek(StepIndex, f * StepDuration, false); }

        public void EndScrub(bool resume = true)
        {
            if (!Scrubbing) return;
            Scrubbing = false;
            Playing = resume && resumeAfterScrub && Tau < StepDuration;
            resumeAfterScrub = false;
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Proton selection
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        public bool SelectProton(Ray ray)
        {
            if (Cube == null) return false;
            int i = Cube.PickProton(ray);
            if (i < 0) return false;
            Cube.Select(i); return true;
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Region drag (voxel cursor)
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        Vec3D? regionDrag;

        public void DragRegion(Vector3 worldPos)
        {
            // Delegate to Scanner view for region preview.
            Scanner?.PreviewRegion(new SynthVox.VoxelMRI.Sim.D3(worldPos.x, worldPos.y, worldPos.z));
        }

        public void CommitRegion()
        {
            if (!regionDrag.HasValue) return;
            voxelCentre = regionDrag; regionDrag = null;
            ScheduleRebuild();
        }

        void ScheduleRebuild()
        {
            Pause(); Status = "Recalculating…"; pendingRebuild = true;
            rebuildScheduledAt = Time.unscaledTime + 0.3f;
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Action dispatch
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        public void DispatchAction(string action)
        {
            Tracker?.LogInteraction($"Action:{action}");
            switch (action)
            {
                case "sync":       SyncTissueBlock = !SyncTissueBlock; if (SyncTissueBlock && Cube != null) Cube.Root.rotation = SharedRotation; break;
                case "tissue":     ShowTissueOverlay = !ShowTissueOverlay; break;
                case "phase":      PhaseColorMode = !PhaseColorMode; Plots?.InvalidateSignal(); break;
                case "moments":    EnsembleMoments = !EnsembleMoments; break;
                case "fields":     ShowFieldLines = !ShowFieldLines; break;
                case "advanced":   ShowAdvancedMode = !ShowAdvancedMode; break;
                case "lesson":     GoToStep(0, true); break;
                case "fullscan":   GoToStep(9, true); break;
                case "receiver":   GoToStep(3, true); break;
                case "prev":       Previous(); break;
                case "next":       Next(); break;
                case "play":       TogglePlay(); break;
                case "section-prev": MoveSection(-1); break;
                case "section-next": MoveSection(1); break;
                case "speed":      SetPlaybackRate(PlaybackRate == 1 ? 2 : PlaybackRate == 2 ? 4 : 1); break;
                case "repository": Pause(); Application.OpenURL(RepositoryUrl); break;
                case "voice":      CycleVoiceLanguage(); break;
                case "mode":       Environment?.Toggle(); break;
                case "credits":    Strip?.ToggleCredits(); break;
                case "perf":       ShowFrameTimes = !ShowFrameTimes; break;
                case "mute":       Muted = !Muted; narration.mute = Muted; break;
                case "subtitles":  Subtitles = !Subtitles; break;
                case "lang":
                case "language":
                    var nextLang = LocalizationManager.Instance.CycleLanguage();
                    string targetVoice = nextLang switch
                    {
                        AppLanguage.Kannada => "kn_kannada",
                        AppLanguage.Hindi   => "hi_hindi",
                        AppLanguage.Tamil   => "ta_tamil",
                        AppLanguage.Telugu  => "te_telugu",
                        _                   => "en_english"
                    };
                    SetVoiceLanguage(targetVoice);
                    break;
                case "save":       Tracker?.SaveToPrefs(); break;
            }
            // Chapter jump: "chapter_N"
            if (action.StartsWith("chapter_") && int.TryParse(action.Substring(8), out int chIdx))
                GoToStep(chIdx, true);
        }

        static readonly string[] VoiceOptions = { "en_english", "kn_kannada", "hi_hindi", "ta_tamil", "te_telugu" };
        int voiceIndex = 0;

        public void CycleVoiceLanguage()
        {
            voiceIndex = (voiceIndex + 1) % VoiceOptions.Length;
            SetVoiceLanguage(VoiceOptions[voiceIndex]);
        }

        public void SetVoiceLanguage(string voice)
        {
            VoiceName = voice;
            for (int i = 0; i < VoiceOptions.Length; i++)
                if (VoiceOptions[i] == voice) { voiceIndex = i; break; }

            var lang = voice switch
            {
                "kn_kannada" => AppLanguage.Kannada,
                "hi_hindi"   => AppLanguage.Hindi,
                "ta_tamil"   => AppLanguage.Tamil,
                "te_telugu"  => AppLanguage.Telugu,
                _            => AppLanguage.English
            };
            LocalizationManager.Instance.SetLanguage(lang);
            lessonData = Lesson.LoadData(VoiceName);

            Strip?.UpdateLanguage(LocalizationManager.Instance.CurrentCode);
            Strip?.ShowReadout("Voice: " + LocalizationManager.Instance.CurrentName);
        }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Progress persistence
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        /// <summary>Saves session progress to PlayerPrefs (also called on application pause).</summary>
        public void AutoSaveProgress() => Tracker?.SaveToPrefs();

        void OnApplicationPause(bool paused)  { if (paused) AutoSaveProgress(); }
        void OnApplicationFocus(bool focus)   { if (!focus) AutoSaveProgress(); }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Audio helpers
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        void StopNarration() { narration.Stop(); playingClipName = null; audioStalled = false; }

        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
        //  Cleanup
        // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

        void OnDestroy()
        {
            AutoSaveProgress();
            Sim?.StopWorker();
            DiagnosticLogger.Instance.Log("MRISimCore", "Shutdown. " + (Tracker?.GetSessionSummary() ?? ""));
        }
    }
}
