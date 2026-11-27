# VoxelMRI VR — Interactive MRI Physics Simulator

An immersive, physics-accurate Magnetic Resonance Imaging (MRI) simulator and visualization platform built with Unity for **Meta Quest 3 (Mixed Reality & VR)** and **Windows Desktop (DirectX 12)**.

VoxelMRI VR interactively guides users through the entire physical chain of MRI acquisition — from static field Zeeman splitting and RF pulse resonance, through gradient encoding (slice selection, phase encoding, and frequency readout), to k-space trajectory traversal and 2D/3D image reconstruction.

---

## Key Features

- **Physics-Accurate Bloch Simulation**: 
  - Complete matrix propagator propagation of 288 isochromats per voxel across an 8-tissue anatomical hand model.
  - Full Biot-Savart magnet and gradient coil field calculations with slew rate constraints.
  - Comprehensive suite of 66 physics numerical unit tests with 100% pass rate.
- **Multi-Language Regional Indian Voice & Subtitles**:
  - Full narration and subtitle localization in **5 languages**:
    - **English (EN)**
    - **Kannada (KN)**
    - **Hindi (HI)**
    - **Tamil (TA)**
    - **Telugu (TE)**
  - Dynamic on-the-fly language cycling via bottom strip chip or keyboard shortcut (`L`).
  - Voice narration matching the selected regional language (`M`).
- **Enhanced 2D & 3D Imaging Visualizer**:
  - High-contrast clinical radiographic colormap displaying tissue contrast (bone cortex, marrow, muscle, tendon, skin, fat).
  - Real-time 2D reconstructed slice viewer with diagnostic HUD frame and anatomical orientation markers.
  - 3D volume reconstruction stacking slices in physical space as they are acquired.
- **Cinematic Scientific Studio Environment**:
  - Sleek midnight obsidian-indigo environment with holographic diagnostic alignment lattice.
  - Seamless toggle between Mixed Reality (Passthrough) and fully immersive VR mode.

---

## 10 Interactive Chapters

| # | Chapter Title | Core Physical Principle |
|---|---|---|
| **1** | **The Scanner** | Main B0 magnet (1.0 T), gradient coil geometry (Gx, Gy, Gz), RF transmit and receive loop antennas. |
| **2** | **From One Spin to Spatial Encoding** | Hydrogen nuclear magnetic moments, precession, Larmor frequency, quantum expectation vectors. |
| **3** | **Resonance** | 42.6 MHz RF excitation, rotating B1 magnetic field, Bloch net magnetization tipping. |
| **4** | **Signal Detection** | Faraday induction, magnetic flux variation, 122.88 MS/s receiver sampling, quadrature demodulation. |
| **5** | **Gradients** | Gz gradient coil activation, linear field variation along bore, spin dephasing and echo return. |
| **6** | **Slice Selection** | Sinc-modulated RF pulse coupled with Gz gradient, selective slice excitation, rephaser lobe. |
| **7** | **Readout** | Gx frequency encoding gradient, prephaser winding, receiver sampling during echo center. |
| **8** | **Phase Encoding** | Gy gradient pulses, spatial phase twisting across rows, k-space phase progression. |
| **9** | **Image Reconstruction** | Row-by-row k-space acquisition, 2D Discrete Fourier Transform (2D FFT), spatial image formation. |
| **10** | **3D Volume Scan** | Multi-slice whole-hand scanning, RF frequency offsetting, tissue T1/T2 relaxation contrast. |

---

## Controls

### Desktop Keyboard & Mouse
| Input | Action |
|---|---|
| **L** | Cycle Language (English → Kannada → Hindi → Tamil → Telugu) |
| **M** | Cycle Voice Narration |
| **Space** | Play / Pause narration and simulation |
| **C** | Toggle Subtitles (Closed Captions) |
| **F** | Toggle Frame-time / Performance HUD |
| **V** | Toggle VR Studio / Clean Background |
| **R** | Recenter View & Dashboard |
| **Left Click** | Interact with strip buttons, select individual proton isochromats, or scrub timeline |
| **Left Click + Drag** | Rotate or position 3D inspection components |

### Meta Quest 3 VR
| Input | Action |
|---|---|
| **Right Controller A** | Next Chapter |
| **Right Controller B** | Previous Chapter |
| **Left Controller X** | Play / Pause |
| **Index Trigger** | Select proton / click strip button |
| **Hand Grip** | Grab and inspect 3D components in space |

---

## Verification & Testing

The numerical core includes 66 standalone automated physics verification tests covering:
- Biot-Savart field integrals and Maxwell curl-free gradient verification
- Bloch equation analytical solutions for 90° and 180° RF nutation
- Sinc RF pulse slice profiles and Fourier transform bandwidths
- Gradient slew rate and current physical limitations
- Receiver chain CIC/FIR filter response and reciprocity sensitivity

Run all 66 tests locally with:
```bash
dotnet run --project Tools/simcore/simcore.csproj -c Release -- test
```
Result: **`0 failures, 66 checks — 100% PASS`**.

---

## Build Instructions

1. Open **Unity Hub** and add this folder.
2. Ensure Unity version **6000.5.5f1** is selected.
3. Open `Assets/Scenes/VoxelMRI.unity`.
4. To build for Windows Desktop: `File` → `Build Settings` → `Target: Windows` → `Build`.
5. To build for Meta Quest 3: `File` → `Build Settings` → `Platform: Android` → `Build and Run`.

---

## License & Academic Attribution
Developed as an advanced biomedical imaging educational simulator for MRI physics and visualization.
