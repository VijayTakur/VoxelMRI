using System;

namespace SynthVox.VoxelMRI.Core
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  BlochPhysics.cs — Core mathematical and physical primitives
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //  Implements the Bloch-equation building blocks used by the MRI simulator.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// Double-precision three-component vector defined in the right-handed scanner
    /// coordinate frame P: x = left-right, y = anterior-posterior (up), z = bore
    /// axis = B0 direction. All physics calculations use this frame exclusively to
    /// avoid the float precision loss that affects Unity's Vector3.
    /// </summary>
    public struct Vec3D
    {
        public double X, Y, Z;

        public Vec3D(double x, double y, double z) { X = x; Y = y; Z = z; }

        public static readonly Vec3D Zero  = new Vec3D(0, 0, 0);
        public static readonly Vec3D UnitX = new Vec3D(1, 0, 0);
        public static readonly Vec3D UnitY = new Vec3D(0, 1, 0);
        public static readonly Vec3D UnitZ = new Vec3D(0, 0, 1);

        // Arithmetic operators
        public static Vec3D operator +(Vec3D a, Vec3D b) => new Vec3D(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3D operator -(Vec3D a, Vec3D b) => new Vec3D(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3D operator -(Vec3D a)          => new Vec3D(-a.X, -a.Y, -a.Z);
        public static Vec3D operator *(Vec3D a, double s) => new Vec3D(a.X * s, a.Y * s, a.Z * s);
        public static Vec3D operator *(double s, Vec3D a) => new Vec3D(a.X * s, a.Y * s, a.Z * s);
        public static Vec3D operator /(Vec3D a, double s) => new Vec3D(a.X / s, a.Y / s, a.Z / s);

        /// <summary>Euclidean length of this vector.</summary>
        public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);

        /// <summary>Squared Euclidean length (avoids square root; useful for comparisons).</summary>
        public double LengthSquared => X * X + Y * Y + Z * Z;

        /// <summary>Returns this vector scaled to unit length. Returns Zero if too small.</summary>
        public Vec3D Normalize()
        {
            double len = Length;
            return len > 1e-30 ? this / len : Zero;
        }

        /// <summary>Dot product: a*b = |a||b|cos(theta).</summary>
        public static double Dot(Vec3D a, Vec3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        /// <summary>Cross product a x b, perpendicular to both inputs.</summary>
        public static Vec3D Cross(Vec3D a, Vec3D b) =>
            new Vec3D(a.Y * b.Z - a.Z * b.Y,
                      a.Z * b.X - a.X * b.Z,
                      a.X * b.Y - a.Y * b.X);

        /// <summary>Linear interpolation between two vectors; t clamped to [0,1].</summary>
        public static Vec3D Lerp(Vec3D a, Vec3D b, double t)
        {
            double tc = Math.Max(0, Math.Min(1, t));
            return a + (b - a) * tc;
        }

        public override string ToString() => $"({X:G6}, {Y:G6}, {Z:G6})";
    }

    // -------------------------------------------------------------------------

    /// <summary>
    /// Fundamental MRI-relevant physical constants (CODATA 2022) and derived
    /// magnetization quantities. All values are in SI units.
    /// </summary>
    public static class PhysicalConstants
    {
        /// <summary>Shielded proton gyromagnetic ratio in water: gamma-prime/2pi (Hz/T).</summary>
        public const double GammaBar = 42.57638543e6;

        /// <summary>Proton gyromagnetic ratio: gamma (rad/s/T).</summary>
        public const double GammaProton = 2.6752218708e8;

        /// <summary>Permeability of free space mu_0 (T m/A).</summary>
        public const double Mu0 = 1.25663706127e-6;

        /// <summary>Boltzmann constant k_B (J/K).</summary>
        public const double BoltzmannK = 1.380649e-23;

        /// <summary>Reduced Planck constant hbar (J s).</summary>
        public const double HBar = 1.054571817e-34;

        /// <summary>Normal body core temperature (K).</summary>
        public const double BodyTemperatureK = 310.15;

        /// <summary>Water hydrogen nuclei number density at 37 C (m^-3).</summary>
        public const double WaterProtonDensity = 6.641e28;

        /// <summary>Fat resonance offset relative to water (ppm). Negative = upfield.</summary>
        public const double FatChemicalShiftPpm = -3.4;
        public const double FatShiftPpm = -3.4;

        /// <summary>2*pi, used frequently in angular frequency conversions.</summary>
        public const double TwoPi = 2.0 * Math.PI;

        /// <summary>
        /// Equilibrium longitudinal magnetisation of pure water at field b0 (T).
        /// Uses high-temperature Curie approximation: M0 = rho_N gamma^2 hbar^2 B0 / (4 k_B T).
        /// Returns A/m.
        /// </summary>
        public static double EquilibriumMagnetization(double b0) =>
            WaterProtonDensity * GammaProton * GammaProton * HBar * HBar * b0
            / (4.0 * BoltzmannK * BodyTemperatureK);

        /// <summary>
        /// Fractional spin polarisation at field b0 (T) and body temperature.
        /// P = hbar * gamma * B0 / (2 * k_B * T). ~10^-6 at 1 T.
        /// </summary>
        public static double SpinPolarization(double b0) =>
            HBar * GammaProton * b0 / (2.0 * BoltzmannK * BodyTemperatureK);

        /// <summary>Larmor precession frequency in Hz at field b0 (T). ~42.6 MHz at 1 T.</summary>
        public static double LarmorFrequency(double b0) => GammaBar * b0;

        /// <summary>Angular Larmor frequency omega_0 (rad/s) at field b0 (T).</summary>
        public static double LarmorAngularFrequency(double b0) => TwoPi * GammaBar * b0;
    }

    // -------------------------------------------------------------------------

    /// <summary>
    /// Mathematical utility functions used by the physics simulation core.
    /// All methods are pure (no side effects, no Unity dependencies).
    /// </summary>
    public static class MathUtils
    {
        /// <summary>
        /// Normalised cardinal sine: sinc(x) = sin(pi*x)/(pi*x), sinc(0) = 1.
        /// Used for net-magnetisation cell averaging in k-space.
        /// </summary>
        public static double Sinc(double x)
        {
            if (Math.Abs(x) < 1e-10) return 1.0;
            double px = Math.PI * x;
            return Math.Sin(px) / px;
        }

        /// <summary>
        /// Computes Gauss-Legendre quadrature nodes x and weights w on [-1, 1] for n points.
        /// Used for numerical integration of Bloch propagators over finite pulse shapes.
        /// </summary>
        public static void GaussLegendreQuadrature(int n, out double[] x, out double[] w)
        {
            x = new double[n];
            w = new double[n];
            for (int i = 0; i < n; i++)
            {
                double z = Math.Cos(Math.PI * (i + 0.75) / (n + 0.5)), pp = 0;
                for (int iter = 0; iter < 100; iter++)
                {
                    double p1 = 1.0, p2 = 0.0;
                    for (int j = 1; j <= n; j++)
                    {
                        double p3 = p2; p2 = p1;
                        p1 = ((2 * j - 1) * z * p2 - (j - 1) * p3) / j;
                    }
                    pp = n * (z * p1 - p2) / (z * z - 1.0);
                    double z1 = z;
                    z = z1 - p1 / pp;
                    if (Math.Abs(z - z1) < 1e-15) break;
                }
                x[i] = -z;
                w[i] = 2.0 / ((1.0 - z * z) * pp * pp);
            }
        }

        /// <summary>
        /// In-place radix-2 Cooley-Tukey FFT. Length must be a power of two.
        /// Forward transform uses e^{-2pi*i/N} convention; inverse divides by N.
        /// </summary>
        public static void Fft(double[] re, double[] im, bool inverse)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    (re[i], re[j]) = (re[j], re[i]);
                    (im[i], im[j]) = (im[j], im[i]);
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = (inverse ? 2.0 : -2.0) * Math.PI / len;
                double wr = Math.Cos(ang), wi = Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1.0, ci = 0.0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = a + len / 2;
                        double tr = re[b] * cr - im[b] * ci;
                        double ti = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - tr; im[b] = im[a] - ti;
                        re[a] += tr;        im[a] += ti;
                        double nr = cr * wr - ci * wi;
                        ci = cr * wi + ci * wr;
                        cr = nr;
                    }
                }
            }
            if (inverse)
                for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }

        /// <summary>
        /// 2-D FFT of an N x N row-major array (row = ky, column = kx).
        /// Applied as separable 1-D FFTs along each dimension.
        /// </summary>
        public static void Fft2D(double[] re, double[] im, int n, bool inverse)
        {
            var buf = new double[n]; var buf2 = new double[n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++) { buf[x] = re[y * n + x]; buf2[x] = im[y * n + x]; }
                Fft(buf, buf2, inverse);
                for (int x = 0; x < n; x++) { re[y * n + x] = buf[x]; im[y * n + x] = buf2[x]; }
            }
            for (int x = 0; x < n; x++)
            {
                for (int y = 0; y < n; y++) { buf[y] = re[y * n + x]; buf2[y] = im[y * n + x]; }
                Fft(buf, buf2, inverse);
                for (int y = 0; y < n; y++) { re[y * n + x] = buf[y]; im[y * n + x] = buf2[y]; }
            }
        }

        /// <summary>
        /// Applies a Hamming window in-place to a 1-D real array:
        /// w[i] = 0.54 - 0.46 * cos(2*pi*i/(N-1)).
        /// Used to reduce Gibbs ringing in MR image reconstruction.
        /// </summary>
        public static void ApplyHammingWindow(double[] data)
        {
            int n = data.Length;
            if (n <= 1) return;
            const double twoPi = 2.0 * Math.PI;
            for (int i = 0; i < n; i++)
                data[i] *= 0.54 - 0.46 * Math.Cos(twoPi * i / (n - 1));
        }

        /// <summary>Deterministic 64-bit hash of two unsigned integers for seeding noise generators.</summary>
        public static ulong HashTwo(ulong a, ulong b)
        {
            ulong h = 1469598103934665603UL ^ a;
            h *= 1099511628211UL; h ^= b; h *= 1099511628211UL;
            h ^= h >> 33; h *= 0xff51afd7ed558ccdUL; h ^= h >> 33;
            return h;
        }
    }

    // -------------------------------------------------------------------------

    /// <summary>
    /// Compact, deterministic Gaussian noise generator based on 64-bit xorshift PRNG
    /// and Box-Muller transform. Each instance is seeded independently so that
    /// thermal noise added to different isochromats or acquisition rows is uncorrelated.
    /// Not thread-safe: create one instance per thread.
    /// </summary>
    public sealed class NoiseGenerator
    {
        ulong state;
        bool hasCachedValue;
        double cachedValue;

        /// <summary>Initialises with seed. Zero is replaced with a non-degenerate constant.</summary>
        public NoiseGenerator(ulong seed)
        {
            state = seed == 0UL ? 0x9E3779B97F4A7C15UL : seed;
        }

        double NextUniform()
        {
            state ^= state << 13;
            state ^= state >> 7;
            state ^= state << 17;
            return ((state >> 11) + 0.5) / 9007199254740992.0;
        }

        /// <summary>Returns the next sample from a standard normal N(0,1) distribution.</summary>
        public double NextGaussian()
        {
            if (hasCachedValue) { hasCachedValue = false; return cachedValue; }
            double u = NextUniform(), v = NextUniform();
            double r = Math.Sqrt(-2.0 * Math.Log(u));
            cachedValue = r * Math.Sin(PhysicalConstants.TwoPi * v);
            hasCachedValue = true;
            return r * Math.Cos(PhysicalConstants.TwoPi * v);
        }
    }
}
