using System;

namespace SynthVox.VoxelMRI.Core
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  ScanProtocol.cs — MRI acquisition parameters and derived quantities
    //  SynthVox VoxelMRI VR  |  v1.0.0
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// All adjustable acquisition parameters for the VoxelMRI simulator and every
    /// derived quantity. Instances are shallow-cloned before being handed to the
    /// background simulation thread to prevent race conditions.
    /// </summary>
    public sealed class ScanProtocol
    {
        // ── User-adjustable parameters ────────────────────────────────────

        /// <summary>Human-readable label for this protocol preset (e.g. "T1-Weighted SE").</summary>
        public string ProtocolName = "Standard SE";

        /// <summary>Main static field strength B0 (Tesla). Range: 0.05–1.0 T.</summary>
        public double B0 = 1.0;

        /// <summary>Nominal RF bandwidth of the slice-selective sinc pulse (Hz). Range: 500–5000 Hz.</summary>
        public double RfBandwidth = 1500.0;

        /// <summary>Slice-select gradient coil current (A). Determines Gss and slice thickness.</summary>
        public double GzCurrent = DefaultGzCurrent;

        /// <summary>Slice position in scanner z-direction (metres). Range: -40 to +40 mm.</summary>
        public double SliceZ = 0.0;

        /// <summary>Acquisition matrix size. Must be one of {32, 64, 128}.</summary>
        public int Matrix = 64;

        /// <summary>Echo time TE (s) — approximate, stored as teaching reference.</summary>
        public double EchoTime = 0.015;

        // ── Fixed acquisition constants ───────────────────────────────────
        public const double FieldOfView = 0.128;
        public const double ReceiverBandwidth = 32000.0;
        public const double RepetitionTime = 3.0;
        public const double TimingRaster = 10e-6;
        public const double TimeBandwidthProduct = 4.0;
        public const double HardPulseDuration = 0.5e-3;
        public const double HardPulseFlipAngle = Math.PI / 2.0;
        public const double MinB0 = 0.05, MaxB0 = 1.0;
        public const double MinRfBandwidth = 500.0, MaxRfBandwidth = 5000.0;
        public const double MinGzCurrent = 6.8, MaxGzCurrent = 100.0;
        public const double MaxSliceOffset = 0.040;
        public static readonly int[] SupportedMatrices = { 32, 64, 128 };

        // ── Derived quantities ────────────────────────────────────────────
        public static double DefaultGzCurrent =>
            1500.0 / (PhysicalConstants.GammaBar * 0.005) / ScannerCoil.EtaZ;

        public double MagnetCurrent   => B0 / ScannerCoil.FieldAtIsocentrePerAmpere;
        public double LarmorFrequency => PhysicalConstants.GammaBar * B0;
        public double PulseDuration   => Math.Max(20, Math.Round(TimeBandwidthProduct / RfBandwidth / TimingRaster)) * TimingRaster;
        public double EffectiveRfBandwidth => TimeBandwidthProduct / PulseDuration;
        public double SliceGradient   => GzCurrent * ScannerCoil.EtaZ;
        public double SliceThickness  => EffectiveRfBandwidth / (PhysicalConstants.GammaBar * SliceGradient);
        public double SliceFrequencyOffset => PhysicalConstants.GammaBar * SliceGradient * SliceZ;
        public double SampleDwellTime => 1.0 / ReceiverBandwidth;
        public double ReadoutGradient => 1.0 / (PhysicalConstants.GammaBar * FieldOfView * SampleDwellTime);
        public double ReadoutCurrent  => ReadoutGradient / ScannerCoil.EtaX;
        public double PixelSize       => FieldOfView / Matrix;
        public bool   IsSpinEcho      => true;
        public bool   IsDefault =>
            Math.Abs(B0 - 1.0) < 1e-9 &&
            Math.Abs(RfBandwidth - 1500.0) < 1e-6 &&
            Math.Abs(GzCurrent - DefaultGzCurrent) < 1e-6 &&
            Math.Abs(SliceZ) < 1e-9 && Matrix == 64;

        public ScanProtocol Clone() => (ScanProtocol)MemberwiseClone();

        /// <summary>Returns null when valid; otherwise a description of the violated constraint.</summary>
        public string Validate()
        {
            if (B0 < MinB0 - 1e-9 || B0 > MaxB0 + 1e-9) return $"B0 must be {MinB0}–{MaxB0} T";
            if (RfBandwidth < MinRfBandwidth || RfBandwidth > MaxRfBandwidth) return "RF bandwidth out of range";
            if (GzCurrent < MinGzCurrent - 1e-9 || GzCurrent > MaxGzCurrent + 1e-9) return "Gz current out of range";
            if (Math.Abs(SliceZ) > MaxSliceOffset + 1e-9) return "Slice offset out of range";
            if (Array.IndexOf(SupportedMatrices, Matrix) < 0) return "Matrix not supported";
            double dz = SliceThickness;
            if (dz < 0.001 - 1e-12 || dz > 0.040 + 1e-12) return $"Slice thickness {dz * 1000:F1} mm outside 1–40 mm";
            return null;
        }

        /// <summary>Compact human-readable summary for the HUD overlay.</summary>
        public string ScanSummary() =>
            $"{ProtocolName} | B0={B0:F2}T | Slice={SliceThickness * 1000:F1}mm | " +
            $"Matrix={Matrix}x{Matrix} | Pixel={PixelSize * 1000:F2}mm | TE~{EchoTime * 1000:F0}ms";

        public static double GradientRampTime(double g) =>
            Math.Max(1, Math.Ceiling(Math.Abs(g) / ScannerCoil.SlewRate / TimingRaster - 1e-9)) * TimingRaster;
    }

    /// <summary>Static parameters of the simulated scanner gradient and RF coils.</summary>
    public static class ScannerCoil
    {
        public const double FieldAtIsocentrePerAmpere = 0.001592;
        public const double EtaZ = 0.00232;   // T/m/A slice-select
        public const double EtaX = 0.00232;   // T/m/A readout
        public const double SlewRate = 50.0;  // T/m/s
    }

    /// <summary>Factory methods for common clinical MRI protocol presets.</summary>
    public static class MRIProtocolPresets
    {
        public static ScanProtocol T1Weighted()   => new ScanProtocol { ProtocolName = "T1-Weighted SE",    B0 = 1.0, EchoTime = 0.015, RfBandwidth = 1500, Matrix = 64 };
        public static ScanProtocol T2Weighted()   => new ScanProtocol { ProtocolName = "T2-Weighted SE",    B0 = 1.0, EchoTime = 0.090, RfBandwidth = 1200, Matrix = 64 };
        public static ScanProtocol HighResolution() => new ScanProtocol { ProtocolName = "High-Resolution", B0 = 1.0, EchoTime = 0.015, RfBandwidth = 1500, Matrix = 128 };
        public static ScanProtocol LowField()     => new ScanProtocol { ProtocolName = "Low-Field (0.1T)", B0 = 0.1, EchoTime = 0.025, RfBandwidth = 500,  Matrix = 32 };
    }
}
