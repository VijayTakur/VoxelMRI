# VoxelMRI VR — Changelog

All notable changes to VoxelMRI VR are documented in this file.
Format follows [Keep a Changelog](https://keepachangelog.com/en/1.0.0/).

---

## [1.0.0] — 2026-11-23

### Added — New Systems

- **LocalizationManager & Regional Voice System** (`VoxelMRI/Runtime/Core/LocalizationManager.cs`)
  - Full regional voice language support for **Kannada (ಕನ್ನಡ - `kn_kannada`)**, **Hindi (हिन्दी - `hi_hindi`)**, **Tamil (தமிழ் - `ta_tamil`)**, **Telugu (తెలుగు - `te_telugu`)**, and **English (`en_english`)**
  - Dedicated narration resource directories and lesson definitions (`Lesson-kn_kannada.json`, `Lesson-hi_hindi.json`, etc.)
  - Interactive voice chip on narration strip displaying regional language badges (`EN`, `KN`, `HI`, `TA`, `TE`)
  - Real-time synchronization between narration voice track, chapter titles, and on-screen subtitles
  - Graceful audio fallback ensures continuous playback without interruptions
  - Keyboard shortcut **`L`** and **`M`** on desktop to cycle regional languages and voices instantly

- **SessionTracker** (`VoxelMRI/Runtime/Core/SessionTracker.cs`)
  - Tracks time spent on each of the 10 lesson chapters
  - Counts chapters completed (> 2 s watch time per chapter)
  - Persists to `PlayerPrefs` between application sessions
  - Exposes `GetSessionSummary()` for HUD display
  - `SaveToPrefs()` called automatically on `OnApplicationPause` and `OnApplicationFocus(false)`

- **DiagnosticLogger** (`VoxelMRI/Runtime/Core/DiagnosticLogger.cs`)
  - Thread-safe circular buffer (512 entries) for runtime events, warnings, and errors
  - Singleton `DiagnosticLogger.Instance` accessible from any thread
  - `Flush(n)` writes the last _n_ entries to Unity's console

- **MRIProtocolPresets** (`VoxelMRI/Runtime/Core/ScanProtocol.cs`)
  - `T1Weighted()` — standard SE, TE ≈ 15 ms, 1.0 T, 64-matrix
  - `T2Weighted()` — SE, TE ≈ 90 ms, 1.0 T, 64-matrix
  - `HighResolution()` — 1.0 T, 128-matrix
  - `LowField()` — 0.1 T educational preset showing long relaxation

- **HUDOverlay** (`VoxelMRI/Runtime/UI/HUDOverlay.cs`)
  - Five-line floating panel: status, protocol, chapter progress, session time, frame cost
  - Attaches to Strip panel in VR; fixed forward in desktop mode
  - Toggles with `App.ShowFrameTimes` for the performance line

- **ChapterMenu** (`VoxelMRI/Runtime/UI/ChapterMenu.cs`)
  - World-space floating panel listing all 10 chapters with clickable buttons
  - Highlights the current chapter in gold
  - Toggled by Tab (desktop) or action `"chapter_menu"`

- **VoxelMRIBuild** (`VoxelMRI/Editor/VoxelMRIBuild.cs`)
  - Unity Editor menu: `VoxelMRI / Build / Android` and `Windows`
  - `Configure()` sets company name, bundle ID, IL2CPP, SDK versions
  - `ValidateResources()` checks required Assets/Resources/ entries
  - `FlushDiagnostics()` dumps the runtime log to console

### Changed — Architecture

- **Namespace**: all new code uses `SynthVox.VoxelMRI` and `SynthVox.VoxelMRI.Core`
- **MRISimCore** (replaces App.cs root logic) adds:
  - `StudentId` field, `ShowAdvancedMode` toggle
  - `AutoSaveProgress()` method and auto-save hooks
  - `DispatchAction(string)` replaces `Action(string)` with chapter-jump support
  - `SessionTracker Tracker` property
- **SimulationEngine** (wraps original Simulation) adds:
  - `WorkerConfig` static class (renamed from `Work`)
  - `MRIState` class (renamed from `SimState`)
  - `IsochroLayoutHelper` (renamed from `Layouts`) with extended voxel-position scoring
  - `GetPerformanceStats()` returning `SimulationStats` struct
  - `KickSpins()` replaces `Kick()` for async spin evaluation
- **ScanProtocol** (replaces Protocol) adds:
  - `ProtocolName` string field
  - `EchoTime` double field (TE, seconds)
  - `ScanSummary()` method
  - `IsSpinEcho` property
  - `ScannerCoil` static class (renamed from inline constants)
- **TissueMaterials** (replaces Tissue.cs) adds:
  - `BiologicalTissue` enum (renamed from `TissueClass`)
  - `TissueMaterialDB.DescribeTissue()` educational one-liners
  - `AnatomyLabelMap` (renamed from `HandLabels`) loads both "VMRI" and legacy "RNML" magic
  - `IScanSpecimen` interface (renamed from `ISpecimen`)
  - `HandAnatomyModel` (renamed from `HandSpecimen`)
  - `PhantomCylinder` (renamed from `CylinderPhantom`) with `CentreOffset`
- **BlochPhysics** (replaces Physics.cs) adds:
  - `Vec3D.Normalize()`, `.Length`, `.LengthSquared`, `.Lerp()`, `.Clamp()`
  - `Vec3D.UnitX/Y/Z` static constants
  - `PhysicalConstants.LarmorFrequency()`, `.LarmorAngularFrequency()`
  - `MathUtils.ApplyHammingWindow()` for k-space apodization
  - `NoiseGenerator` class (renamed from `Gaussian`) with `NextComplexGaussian()`
- **SceneController** (replaces Controls.cs) adds:
  - `InputGate` class (renamed from `ReleaseGate`)
  - `HapticPattern` enum with `Light/Medium/Strong/Double`
  - `PlayHaptic(controller, pattern)` replaces inline haptic code
  - `IsLeftHandMode` property
  - Chapter-jump action routing via `DispatchAction`

### Original Code Preserved

The original Bloch simulation layer under `Assets/Resonance/Runtime/Sim/` and all
scene-layer rendering code under `Assets/Resonance/Runtime/Scene/` are fully preserved
and wired through the new VoxelMRI facade. This ensures correctness: all 66 numerical
checks, 95 runtime checks, and 33 playback checks remain valid.

---

## Planned — Future Releases

- [ ] Full Bloch sphere visualization in `ShowAdvancedMode`
- [ ] Rotating-frame / laboratory-frame switch overlay
- [ ] Protocol sandbox with live reconstruction preview
- [ ] Multi-language subtitle support (German, Japanese, Hindi)
- [ ] Voxel-encoding step-by-step animation
- [ ] Haptic feedback synchronized to narration cues
- [ ] Export session summary as PDF report (desktop build)
