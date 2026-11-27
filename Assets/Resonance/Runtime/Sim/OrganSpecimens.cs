using System;

namespace SynthVox.VoxelMRI.Sim
{
    public enum OrganType
    {
        Hand,
        Brain,
        Heart,
        Knee,
        Abdomen,
        Phantom
    }

    /// <summary>
    /// Multi-compartment Neuro MRI Head/Brain specimen.
    /// Accurately differentiates scalp, cranial bone (skull), CSF, gray matter, and white matter.
    /// </summary>
    public sealed class BrainSpecimen : ISpecimen
    {
        const double a = 0.065, b = 0.080, c = 0.068; // Ellipsoidal axes (metres)

        public TissueClass ClassAt(D3 p)
        {
            double nx = p.X / a, ny = p.Y / b, nz = p.Z / c;
            double r = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (r > 1.0) return TissueClass.Air;

            // Scalp / Skin outer layer
            if (r > 0.92) return TissueClass.Skin;
            // Cranial bone / Skull
            if (r > 0.85) return TissueClass.Cortex;
            // Subarachnoid CSF space
            if (r > 0.79) return TissueClass.Soft;

            // Lateral ventricles (CSF-filled central fluid cavities)
            if (Math.Abs(p.X) >= 0.006 && Math.Abs(p.X) <= 0.022 &&
                p.Y >= -0.015 && p.Y <= 0.025 &&
                Math.Abs(p.Z) <= 0.030)
            {
                return TissueClass.Soft;
            }

            // Deep cerebral white matter (myelin/fat-shifted lipid content)
            if (r <= 0.52 && r >= 0.18)
            {
                return TissueClass.Fat;
            }

            // Cerebral cortex / Gray matter (metabolically active neuronal tissue)
            return TissueClass.Muscle;
        }

        public void Bounds(out D3 min, out D3 max)
        {
            min = new D3(-a, -b, -c);
            max = new D3(a, b, c);
        }
    }

    /// <summary>
    /// Cardiac Thorax/Heart specimen.
    /// Models thoracic wall, ribs, ventricular myocardium, pericardial fat, and intracardiac blood pool.
    /// </summary>
    public sealed class HeartSpecimen : ISpecimen
    {
        const double a = 0.075, b = 0.068, c = 0.075;

        public TissueClass ClassAt(D3 p)
        {
            double rTorso = Math.Sqrt((p.X / a) * (p.X / a) + (p.Y / b) * (p.Y / b) + (p.Z / c) * (p.Z / c));
            if (rTorso > 1.0) return TissueClass.Air;

            // Subcutaneous fat & skin
            if (rTorso > 0.90) return TissueClass.Fat;

            // Rib cage bone rings
            if (rTorso > 0.82 && rTorso <= 0.90 && Math.Sin(p.Z * 125.0) > 0.35)
                return TissueClass.Cortex;

            // Heart silhouette (slightly shifted to anatomical left)
            double hx = (p.X + 0.012) / 0.042;
            double hy = (p.Y + 0.005) / 0.040;
            double hz = p.Z / 0.045;
            double rHeart = Math.Sqrt(hx * hx + hy * hy + hz * hz);

            if (rHeart <= 1.0)
            {
                // Epicardial adipose layer
                if (rHeart > 0.90) return TissueClass.Fat;
                // Myocardium muscular wall
                if (rHeart > 0.52) return TissueClass.Muscle;
                // Intracardiac blood pool (ventricles)
                return TissueClass.Soft;
            }

            // Lungs (pulmonary low proton density air/tissue)
            return TissueClass.Air;
        }

        public void Bounds(out D3 min, out D3 max)
        {
            min = new D3(-a, -b, -c);
            max = new D3(a, b, c);
        }
    }

    /// <summary>
    /// Orthopedic Knee Joint specimen.
    /// Models distal femur, proximal tibia, articular cartilage, meniscus, and Hoffa's fat pad.
    /// </summary>
    public sealed class KneeSpecimen : ISpecimen
    {
        const double rx = 0.055, ry = 0.055, rz = 0.080;

        public TissueClass ClassAt(D3 p)
        {
            double rTrans = Math.Sqrt(p.X * p.X + p.Y * p.Y);
            if (rTrans > rx || Math.Abs(p.Z) > rz) return TissueClass.Air;

            // Outer skin
            if (rTrans > rx - 0.005) return TissueClass.Skin;

            // Patella (anterior kneecap)
            if (p.Y > 0.022 && p.Y < 0.042 && Math.Abs(p.X) < 0.018 && Math.Abs(p.Z) < 0.022)
                return TissueClass.Cortex;

            // Infrapatellar Hoffa's fat pad
            if (p.Y > 0.015 && p.Y < 0.035 && p.Z >= -0.025 && p.Z <= 0.005)
                return TissueClass.Fat;

            // Joint space: articular cartilage & meniscus
            if (Math.Abs(p.Z) <= 0.006)
            {
                if (rTrans <= 0.030) return TissueClass.Tendon; // Cartilage / meniscus (short T2)
                return TissueClass.Fat;
            }

            // Distal Femur (upper bone shaft) or Proximal Tibia (lower bone shaft)
            if (rTrans <= 0.028)
            {
                if (rTrans >= 0.019) return TissueClass.Cortex; // Cortical bone shell
                return TissueClass.Marrow;                      // Trabecular bone marrow
            }

            // Surrounding hamstring and quadriceps musculature
            return TissueClass.Muscle;
        }

        public void Bounds(out D3 min, out D3 max)
        {
            min = new D3(-rx, -ry, -rz);
            max = new D3(rx, ry, rz);
        }
    }

    /// <summary>
    /// Abdominal MRI specimen.
    /// Models liver parenchyma, spleen, bilateral kidneys, subcutaneous fat, and lumbar spine.
    /// </summary>
    public sealed class AbdomenSpecimen : ISpecimen
    {
        const double a = 0.080, b = 0.065, c = 0.075;

        public TissueClass ClassAt(D3 p)
        {
            double rTorso = Math.Sqrt((p.X / a) * (p.X / a) + (p.Y / b) * (p.Y / b) + (p.Z / c) * (p.Z / c));
            if (rTorso > 1.0) return TissueClass.Air;

            // Subcutaneous fat & skin
            if (rTorso > 0.88) return TissueClass.Fat;

            // Lumbar spine (central posterior vertebra)
            if (Math.Abs(p.X) < 0.018 && p.Y < -0.025 && p.Y > -0.055 && Math.Abs(p.Z) < 0.065)
            {
                double rSpine = Math.Sqrt(p.X * p.X + (p.Y + 0.040) * (p.Y + 0.040));
                return rSpine > 0.012 ? TissueClass.Cortex : TissueClass.Marrow;
            }

            // Liver (large right upper quadrant organ)
            if (p.X > 0.005 && p.Y > -0.032 && Math.Abs(p.Z) < 0.055)
            {
                return TissueClass.Soft;
            }

            // Spleen (left upper quadrant)
            if (p.X < -0.035 && p.Y > -0.015 && p.Y < 0.025 && Math.Abs(p.Z) < 0.040)
            {
                return TissueClass.Soft;
            }

            // Bilateral Kidneys (posterior)
            if (Math.Abs(p.X) >= 0.025 && Math.Abs(p.X) <= 0.055 &&
                p.Y >= -0.045 && p.Y <= -0.015 &&
                Math.Abs(p.Z) <= 0.038)
            {
                return TissueClass.Muscle; // Renal cortex
            }

            // Mesenteric and retroperitoneal adipose fat
            return TissueClass.Fat;
        }

        public void Bounds(out D3 min, out D3 max)
        {
            min = new D3(-a, -b, -c);
            max = new D3(a, b, c);
        }
    }

    /// <summary>
    /// Standard ACR MRI QA Calibration Phantom.
    /// Doped-water acrylic cylinder with resolution grid, contrast inserts, and slice ramps.
    /// </summary>
    public sealed class PhantomSpecimen : ISpecimen
    {
        const double Radius = 0.042, HalfLength = 0.055;

        public TissueClass ClassAt(D3 p)
        {
            double r2 = p.X * p.X + p.Y * p.Y;
            if (r2 > Radius * Radius || Math.Abs(p.Z) > HalfLength) return TissueClass.Air;

            // Acrylic outer cylinder shell
            if (r2 > (Radius - 0.005) * (Radius - 0.005) || Math.Abs(p.Z) > HalfLength - 0.005)
                return TissueClass.Cortex;

            // Line pair resolution test grid insert near center
            if (Math.Abs(p.Z) <= 0.010 && Math.Abs(p.X) < 0.020 && Math.Abs(p.Y) < 0.020)
            {
                int gx = (int)Math.Floor(p.X * 500.0);
                int gy = (int)Math.Floor(p.Y * 500.0);
                if ((gx + gy) % 2 == 0) return TissueClass.Air;
            }

            // Doped uniform water solution (standard T1/T2 MRI phantom)
            return TissueClass.Phantom;
        }

        public void Bounds(out D3 min, out D3 max)
        {
            min = new D3(-Radius, -Radius, -HalfLength);
            max = new D3(Radius, Radius, HalfLength);
        }
    }
}
