# VoxelMRI VR Developer & Agent Architecture Guide

## Project Overview
VoxelMRI VR is a physics-based educational simulation of Magnetic Resonance Imaging (MRI) built in Unity (Unity 6000.5.5f1) for Meta Quest 3 (Android/OpenXR) and Windows Desktop.

## Architectural Layers
1. **Simulation Core (`Assets/VoxelMRI/Runtime/Core/`)**:
   - `BlochPhysics.cs`: Mathematical primitives, rotating frame coordinate transformations, Bloch equation solvers, and RF pulse shapes.
   - `TissueMaterials.cs`: Multi-tissue relaxation parameters (T1, T2, proton density) across field strengths (0.05 T to 1.0 T).
   - `ScanProtocol.cs`: Spin-echo imaging sequence definition (TR, TE, flip angle, matrix resolution, field of view).
   - `SimulationEngine.cs`: High-level simulation facade and multi-threaded evaluation scheduler.
   - `SessionTracker.cs`: Student interaction telemetry, chapter progress tracking, and diagnostic persistence.
   - `DiagnosticLogger.cs`: Thread-safe diagnostics recorder.

2. **Scene & UI (`Assets/VoxelMRI/Runtime/Scene/`, `Assets/VoxelMRI/Runtime/UI/`)**:
   - `MRISimCore.cs`: Central scene coordinator, bridge between simulation engine and Unity GameObject views.
   - `SceneController.cs`: VR controller, hand tracking, and desktop mouse/keyboard input management.
   - `MomentLatticeView.cs`: Microscopic 6x6x8 isochromat visualizer with customizable color schemes.
   - `VREnvironment.cs`: Passthrough (Mixed Reality) and Virtual Observatory environment switching.
   - `HUDOverlay.cs`: Real-time on-screen telemetry and telemetry HUD.
   - `ChapterMenu.cs`: 10-chapter interactive lesson navigation overlay.

3. **Physics Verification (`Tools/simcore/`)**:
   - Standalone .NET test suite validating all 66 numerical physics checks (Biot-Savart coil fields, Bloch integration, gradient encoding, receiver decimation, and image reconstruction).
   - Run tests: `dotnet run --project Tools/simcore/simcore.csproj -c Release --no-build -- test`
