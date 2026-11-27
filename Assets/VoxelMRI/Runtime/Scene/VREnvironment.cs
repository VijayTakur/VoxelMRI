using System;
using System.Collections;
using SynthVox.VoxelMRI.Core;
using UnityEngine;

namespace SynthVox.VoxelMRI
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  VREnvironment.cs — Mixed Reality Passthrough & Immersive Studio
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //
    //  Orchestrates seamless transitions between physical passthrough (MR)
    //  and a distraction-free virtual radiology observatory (VR).
    //  Manages boundary suppression, background dome gradient, and lighting.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    public sealed class VREnvironment : MonoBehaviour
    {
        [Header("Scene References")]
        public Environment BaseEnvironment;
        public MRISimCore   App;

        [Header("Studio Theme")]
        public Color HorizonColor = new Color(0.27f, 0.36f, 0.40f); // #455C67
        public Color ZenithColor  = new Color(0.09f, 0.13f, 0.16f); // #17212A
        public Color FloorColor   = new Color(0.16f, 0.22f, 0.26f); // #293942

        [Header("State Readout")]
        public bool VirtualReality => BaseEnvironment != null && BaseEnvironment.VirtualReality;
        public string TransitionStatus => BaseEnvironment != null ? BaseEnvironment.TransitionStatus : "Passthrough";

        public void Initialize(MRISimCore app)
        {
            App = app;
            if (BaseEnvironment == null)
            {
                BaseEnvironment = GetComponent<Environment>() ?? gameObject.AddComponent<Environment>();
            }
        }

        /// <summary>Toggles between Mixed Reality passthrough and Immersive VR mode.</summary>
        public void Toggle()
        {
            if (BaseEnvironment != null)
            {
                BaseEnvironment.Toggle();
                DiagnosticLogger.Instance.Log("VREnvironment", $"Environment mode toggled: {TransitionStatus}");
            }
        }

        /// <summary>Restores Mixed Reality mode (called on headset focus loss or pause).</summary>
        public void RestoreMR()
        {
            if (BaseEnvironment != null)
            {
                BaseEnvironment.RestoreMR();
                DiagnosticLogger.Instance.Log("VREnvironment", "Restored Mixed Reality passthrough.");
            }
        }
    }
}
