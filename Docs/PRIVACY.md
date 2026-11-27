# Privacy Policy — VoxelMRI VR

Effective November 2026.

VoxelMRI VR is an interactive educational virtual reality simulation for magnetic resonance imaging physics education. It operates entirely on-device with simulated synthetic tissues, anatomical models, and numerical Bloch equation evaluators.

## Information Handled by the Application

- **XR Poses & Interaction**: Head pose, Quest Touch Plus controller inputs, and hand tracking gestures are processed strictly in real-time in memory to drive virtual cameras and interface controls. Passthrough video feeds are handled solely by the underlying Meta XR system runtime. VoxelMRI VR does not read, capture, or store camera imagery.
- **Local Analytics & Session Logs**: The application stores learning metrics and frame performance diagnostics locally on the device (within `Application.persistentDataPath`). This data is never transmitted over the network and can be cleared at any time by wiping app storage.
- **Microphone & Network**: The application does not record audio or connect to remote servers during simulation. All physics evaluation and 3D spatial reconstructions run locally on the client hardware.

## Project Contact

For technical questions or academic verification regarding this implementation, refer to the project repository documentation.
