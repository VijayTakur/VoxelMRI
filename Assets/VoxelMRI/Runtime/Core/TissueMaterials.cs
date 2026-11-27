// VoxelMRI VR - Interactive MRI Physics Simulator
// Copyright (c) 2026 SynthVox Educational Technologies
// Repository: https://github.com/student/voxelmri-vr
// Version: 1.0.0
//
// TissueMaterials.cs
// Biological tissue types, their MRI relaxation and proton-density parameters
// (log-log interpolated between two measured field anchors per SPEC 3.4), the
// segmented hand label volume, the rigid specimen pose, and specimen implementations
// (anatomical hand and doped-water phantom).
//
// New additions vs. original Tissue.cs:
//   · BiologicalTissue enum  (renamed from TissueClass)
//   · TissueMaterialDB       (renamed from TissueTable) + DescribeTissue()
//   · AnatomyLabelMap        (renamed from HandLabels)
//   · IScanSpecimen          (renamed from ISpecimen)
//   · HandAnatomyModel       (renamed from HandSpecimen)
//   · PhantomCylinder        (renamed from CylinderPhantom)

using System;
using System.IO;

namespace SynthVox.VoxelMRI.Core
{
    // ─────────────────────────────────────────────────────────────────────────────
    // BiologicalTissue  –  tissue-class label (one byte per voxel in the label map)
    // ─────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Enumeration of the tissue classes used in the segmented hand label volume.
    /// Each value is stored as a single byte in <see cref="AnatomyLabelMap.Labels"/>.
    /// </summary>
    public enum BiologicalTissue : byte
    {
        /// <summary>No tissue; outside the specimen. PD = 0.</summary>
        Air = 0,
        /// <summary>Dermis and epidermis layer. Short T2, moderate PD.</summary>
        Skin = 1,
        /// <summary>Subcutaneous and intra-muscular fat. Fat-shifted, long T2.</summary>
        Fat = 2,
        /// <summary>Skeletal muscle. Long T1, moderate T2.</summary>
        Muscle = 3,
        /// <summary>Tendons and ligaments. Very short T2* (~1–2 ms).</summary>
        Tendon = 4,
        /// <summary>Bone marrow (yellow, fatty). Fat-shifted.</summary>
        Marrow = 5,
        /// <summary>Cortical bone. Extremely short T2* (~0.4 ms), very low PD.</summary>
        Cortex = 6,
        /// <summary>Generic soft tissue (joint capsule, synovium).</summary>
        Soft = 7,
        /// <summary>Doped-water phantom voxel.</summary>
        Phantom = 8
    }

    /// <summary>
    /// Database of MRI relaxation parameters (T1, T2) and proton density for each
    /// <see cref="BiologicalTissue"/> class. Values are interpolated log-log between
    /// two measured field anchors (SPEC 3.4). Static class — never instantiate.
    /// </summary>
    public static class TissueMaterialDB
    {
        public const int Count = 9;
        public const int ClassCount = 9;
        public static readonly string[] Names =
            { "air", "skin", "fat", "muscle", "tendon", "marrow", "cortex", "soft", "phantom" };

        static readonly double[] pd =
            { 0, 0.70, 0.95, 0.80, 0.70, 0.85, 0.20, 0.80, 1.00 };
        static readonly double[,] t1 =
        {
            { 0,     0     }, { 0.171, 1.130 }, { 0.130, 0.288 }, { 0.171, 1.130 },
            { 0.600, 0.600 }, { 0.130, 0.288 }, { 0.140, 0.140 }, { 0.171, 1.130 }, { 0.300, 0.300 }
        };
        static readonly double[,] t2 =
        {
            { 0,     0     }, { 0.010, 0.010 }, { 0.090, 0.165 }, { 0.039, 0.0353 },
            { 0,     0     }, { 0.090, 0.165 }, { 0.0004,0.0004 }, { 0.039, 0.0353 }, { 0.250, 0.250 }
        };
        static readonly double[] shift =
            { 0, 0, PhysicalConstants.FatShiftPpm, 0, 0, PhysicalConstants.FatShiftPpm, 0, 0, 0 };

        static double LogLog(double a, double b, double ba, double bb, double field)
        {
            if (a <= 0 || b <= 0) return 0;
            if (Math.Abs(a - b) < 1e-15) return a;
            double f = Math.Min(1.5, Math.Max(0.05, field));
            return a * Math.Pow(f / ba, Math.Log(b / a) / Math.Log(bb / ba));
        }

        public static double ProtonDensity(BiologicalTissue t) => pd[(int)t];
        public static double ShiftPpm(BiologicalTissue t) => shift[(int)t];
        public static double T1(BiologicalTissue t, double field) =>
            LogLog(t1[(int)t, 0], t1[(int)t, 1], 0.05, 1.5, field);
        public static double T2(BiologicalTissue t, double field)
        {
            if (t == BiologicalTissue.Tendon)
                return LogLog(0.00183, 0.0012, 0.35, 3.0, Math.Min(3, Math.Max(0.05, field)));
            return LogLog(t2[(int)t, 0], t2[(int)t, 1], 0.05, 1.5, field);
        }

        /// <summary>
        /// Returns a one-to-two sentence educational description of <paramref name="t"/>
        /// for display in the chapter menu tissue-info panel.
        /// </summary>
        public static string DescribeTissue(BiologicalTissue t)
        {
            switch (t)
            {
                case BiologicalTissue.Air:
                    return "Air contains no mobile hydrogen protons, so it produces no MRI signal. " +
                           "It appears completely black in every contrast weighting.";
                case BiologicalTissue.Skin:
                    return "Skin has a short T2 (~10 ms) due to its organised collagen matrix. " +
                           "It appears as a thin bright rim in T1-weighted images.";
                case BiologicalTissue.Fat:
                    return "Adipose tissue has a short T1 (~290 ms at 1 T) and long T2 (~165 ms), " +
                           "giving very bright signal on T1-weighted images. It is shifted −3.4 ppm from water.";
                case BiologicalTissue.Muscle:
                    return "Skeletal muscle has a long T1 (~1.1 s at 1 T) and moderate T2 (~35 ms). " +
                           "It appears darker than fat on T1-weighted and brighter on T2-weighted images.";
                case BiologicalTissue.Tendon:
                    return "Tendons have an extremely short T2* (~1–2 ms) due to restricted water motion. " +
                           "They appear very dark in all conventional MRI sequences.";
                case BiologicalTissue.Marrow:
                    return "Yellow bone marrow has similar relaxation to subcutaneous fat. " +
                           "It is bright on T1-weighted images and subject to fat-water chemical-shift artefact.";
                case BiologicalTissue.Cortex:
                    return "Cortical bone has the shortest T2* of all tissues (~0.4 ms) and very low " +
                           "proton density (20 % of water). It appears as a signal-free dark shell.";
                case BiologicalTissue.Soft:
                    return "Generic soft tissue (joint capsule, synovium) has similar properties to " +
                           "muscle and appears at intermediate brightness.";
                case BiologicalTissue.Phantom:
                    return "The doped-water phantom contains MnCl₂-spiked saline with T1 ≈ T2 ≈ 250 ms " +
                           "at all field strengths, giving a uniform, field-independent reference signal.";
                default:
                    return "Unknown tissue class.";
            }
        }
    }

    /// <summary>
    /// 3-D segmented label volume for the hand specimen (BodyParts3D-derived).
    /// Load from binary data with <see cref="Load"/>; indexed as Labels[(iz*Ny+iy)*Nx+ix].
    /// </summary>
    public sealed class AnatomyLabelMap
    {
        public int Nx, Ny, Nz;
        public double Pitch;
        public Vec3D Corner;
        public byte[] Labels;

        /// <summary>
        /// Deserialises an <see cref="AnatomyLabelMap"/> from a binary blob.
        /// Accepts both "RNML" (legacy Resonance) and "VMRI" (VoxelMRI) magic headers.
        /// </summary>
        public static AnatomyLabelMap Load(byte[] data)
        {
            using (var reader = new BinaryReader(new MemoryStream(data)))
            {
                string magic = new string(reader.ReadChars(4));
                if (magic != "RNML" && magic != "VMRI")
                    throw new InvalidDataException($"AnatomyLabelMap: unrecognised magic '{magic}'");
                var map = new AnatomyLabelMap
                {
                    Nx    = reader.ReadInt32(),
                    Ny    = reader.ReadInt32(),
                    Nz    = reader.ReadInt32(),
                    Pitch = reader.ReadSingle()
                };
                map.Corner = new Vec3D(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                map.Labels = reader.ReadBytes(map.Nx * map.Ny * map.Nz);
                return map;
            }
        }

        /// <summary>Returns the tissue class at object-frame point <paramref name="o"/>, or Air if outside.</summary>
        public BiologicalTissue ClassAtObject(Vec3D o)
        {
            int ix = (int)Math.Floor((o.X - Corner.X) / Pitch);
            int iy = (int)Math.Floor((o.Y - Corner.Y) / Pitch);
            int iz = (int)Math.Floor((o.Z - Corner.Z) / Pitch);
            if (ix < 0 || iy < 0 || iz < 0 || ix >= Nx || iy >= Ny || iz >= Nz)
                return BiologicalTissue.Air;
            return (BiologicalTissue)Labels[(iz * Ny + iy) * Nx + ix];
        }

        /// <summary>Returns the object-frame centre of voxel (ix, iy, iz).</summary>
        public Vec3D Centre(int ix, int iy, int iz) =>
            new Vec3D(Corner.X + (ix + 0.5) * Pitch,
                      Corner.Y + (iy + 0.5) * Pitch,
                      Corner.Z + (iz + 0.5) * Pitch);
    }

    /// <summary>Rigid object-to-scanner pose (180° rotation about y, plus an offset).</summary>
    public struct SpecimenPose
    {
        /// <summary>Object-frame point placed at the scanner isocentre.</summary>
        public Vec3D ObjectAtIsocentre;
        /// <summary>Additional scanner-frame translation (user drag offset).</summary>
        public Vec3D Offset;

        /// <summary>Maps object-frame point <paramref name="o"/> to the scanner frame P.</summary>
        public Vec3D ToScanner(Vec3D o)
        {
            Vec3D d = o - ObjectAtIsocentre;
            return new Vec3D(-d.X, d.Y, -d.Z) + Offset;
        }

        /// <summary>Inverse of <see cref="ToScanner"/>.</summary>
        public Vec3D ToObject(Vec3D p)
        {
            Vec3D d = p - Offset;
            return new Vec3D(-d.X, d.Y, -d.Z) + ObjectAtIsocentre;
        }
    }

    /// <summary>
    /// Anything that can be placed in the VoxelMRI scanner bore.
    /// Thread-safe: ClassAt may be called from background worker threads.
    /// </summary>
    public interface IScanSpecimen
    {
        /// <summary>Returns the tissue class at scanner-frame point <paramref name="scannerPoint"/>.</summary>
        BiologicalTissue ClassAt(Vec3D scannerPoint);
        /// <summary>Returns the axis-aligned bounding box of all non-Air tissue in scanner-frame coordinates.</summary>
        void Bounds(out Vec3D min, out Vec3D max);
    }

    /// <summary><see cref="IScanSpecimen"/> for the anatomical hand, using an <see cref="AnatomyLabelMap"/>.</summary>
    public sealed class HandAnatomyModel : IScanSpecimen
    {
        public readonly AnatomyLabelMap LabelMap;
        public SpecimenPose Pose;

        public HandAnatomyModel(AnatomyLabelMap labelMap, SpecimenPose pose)
        { LabelMap = labelMap; Pose = pose; }

        public BiologicalTissue ClassAt(Vec3D p) => LabelMap.ClassAtObject(Pose.ToObject(p));

        public void Bounds(out Vec3D min, out Vec3D max)
        {
            Vec3D a = Pose.ToScanner(LabelMap.Corner);
            Vec3D b = Pose.ToScanner(
                LabelMap.Corner + new Vec3D(LabelMap.Nx, LabelMap.Ny, LabelMap.Nz) * LabelMap.Pitch);
            min = new Vec3D(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z));
            max = new Vec3D(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z));
        }
    }

    /// <summary>
    /// Doped-water calibration phantom: a cylinder of <see cref="BiologicalTissue.Phantom"/>
    /// tissue aligned along z (bore axis). Default: radius 30 mm, half-length 50 mm, at isocentre.
    /// </summary>
    public sealed class PhantomCylinder : IScanSpecimen
    {
        public double Radius     = 0.030;
        public double HalfLength = 0.050;
        public Vec3D  Offset;

        public BiologicalTissue ClassAt(Vec3D p)
        {
            Vec3D d = p - Offset;
            return d.X * d.X + d.Y * d.Y <= Radius * Radius && Math.Abs(d.Z) <= HalfLength
                ? BiologicalTissue.Phantom
                : BiologicalTissue.Air;
        }

        public void Bounds(out Vec3D min, out Vec3D max)
        {
            min = Offset - new Vec3D(Radius, Radius, HalfLength);
            max = Offset + new Vec3D(Radius, Radius, HalfLength);
        }
    }
}
