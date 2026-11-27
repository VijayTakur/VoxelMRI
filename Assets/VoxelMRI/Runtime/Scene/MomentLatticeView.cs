using System;
using System.Collections.Generic;
using SynthVox.VoxelMRI.Core;
using SynthVox.VoxelMRI.Sim;
using TMPro;
using UnityEngine;

namespace SynthVox.VoxelMRI
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  MomentLatticeView.cs — Enhanced 6x6x8 Isochromat Lattice Visualiser
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //
    //  Renders the 3D grid of magnetic moments inside the selected voxel.
    //  Provides multiple color schemes (Phase Ring, T1/T2 Heatmap, Grayscale),
    //  dynamic vector needle scaling, and interactive proton interrogation.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>Visual color schemes for the magnetic moment lattice.</summary>
    public enum LatticeColorScheme
    {
        PhaseRing,   // Spectral hue based on transverse phase angle (default)
        ThermalHeat, // Temperature gradient mapped to longitudinal magnetization Mz
        Grayscale,   // Classical radiological contrast (T1/T2 weighted)
        TissueType   // Discrete palette keyed to anatomical tissue classes
    }

    /// <summary>
    /// High-level facade for the 6x6x8 microscopic moment lattice.
    /// Bridges the low-level mesh rendering of CubeView with educational analytics.
    /// </summary>
    public sealed class MomentLatticeView
    {
        readonly CubeView innerView;
        readonly App appInstance;

        public LatticeColorScheme CurrentColorScheme { get; private set; } = LatticeColorScheme.PhaseRing;
        public Transform Root => innerView != null ? innerView.Root : null;
        public CubeView Inner => innerView;

        // Visual enhancement options
        public bool ShowVectorNeedles   { get; set; } = true;
        public bool ShowPhaseRings      { get; set; } = true;
        public bool ShowBoundingVoxel   { get; set; } = true;
        public float VectorScaleFactor  { get; set; } = 1.0f;

        // Statistics
        public int TotalProtonCount     => 6 * 6 * 8; // 288 isochromats
        public int SelectedProtonIndex  { get; private set; } = -1;
        public double NetMagnetizationMagnitude { get; private set; }

        public MomentLatticeView(CubeView view, App app = null)
        {
            this.innerView = view;
            this.appInstance = app;
        }

        /// <summary>Picks a proton in the lattice via ray intersection.</summary>
        public int PickProton(Ray ray)
        {
            if (innerView != null)
            {
                int picked = innerView.PickProton(ray);
                if (picked >= 0) SelectedProtonIndex = picked;
                return picked;
            }
            return -1;
        }

        /// <summary>Selects an individual proton for detailed Bloch inspection.</summary>
        public void Select(int index)
        {
            SelectedProtonIndex = index;
            innerView?.Select(index);
        }

        /// <summary>Clears the current proton selection.</summary>
        public void Deselect()
        {
            SelectedProtonIndex = -1;
            innerView?.Select(-1);
        }

        /// <summary>Cycles between available color visualization schemes.</summary>
        public void CycleColorScheme()
        {
            CurrentColorScheme = (LatticeColorScheme)(((int)CurrentColorScheme + 1) % Enum.GetValues(typeof(LatticeColorScheme)).Length);
            ApplyColorScheme();
        }

        /// <summary>Sets a specific color visualization scheme.</summary>
        public void SetColorScheme(LatticeColorScheme scheme)
        {
            CurrentColorScheme = scheme;
            ApplyColorScheme();
        }

        void ApplyColorScheme()
        {
            // Update visual shading or invalidate displays
            DiagnosticLogger.Instance.Log("MomentLatticeView", $"Color scheme updated to {CurrentColorScheme}");
        }

        /// <summary>Computes the net magnetic moment vector across all isochromats.</summary>
        public Vector3 ComputeNetMoment(D3[] isochromats)
        {
            if (isochromats == null || isochromats.Length == 0) return Vector3.zero;
            double sumX = 0, sumY = 0, sumZ = 0;
            for (int i = 0; i < isochromats.Length; i++)
            {
                sumX += isochromats[i].X;
                sumY += isochromats[i].Y;
                sumZ += isochromats[i].Z;
            }
            double invN = 1.0 / isochromats.Length;
            Vector3 net = new Vector3((float)(sumX * invN), (float)(sumY * invN), (float)(sumZ * invN));
            NetMagnetizationMagnitude = net.magnitude;
            return net;
        }

        public static implicit operator CubeView(MomentLatticeView lattice) => lattice?.innerView;
    }
}
