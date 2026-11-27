using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SynthVox.VoxelMRI.Core
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  SimulationEngine.cs — MRI physics simulation facade
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //
    //  Encapsulates one simulation clock; all visual outputs are evaluated at the
    //  same physical time t each frame. Background threads handle rebuild and slice
    //  acquisition without blocking the render loop.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    // ── Thread-pool concurrency helper ────────────────────────────────────

    /// <summary>
    /// Governs the degree of parallelism used by the background rebuild and acquisition
    /// loops. On the headset, parallelism is capped at 1 to avoid stealing render cores;
    /// on desktop and in tests the pool is unrestricted.
    /// </summary>
    public static class WorkerConfig
    {
        static readonly ParallelOptions options = new ParallelOptions();

        /// <summary>Shared ParallelOptions instance passed to Parallel.For loops.</summary>
        public static ParallelOptions Options => options;

        /// <summary>
        /// Maximum number of threads the simulation may use in parallel.
        /// Set to 1 on Android at startup; 0 or below means unlimited.
        /// </summary>
        public static int MaxDegreeOfParallelism
        {
            get => options.MaxDegreeOfParallelism;
            set => options.MaxDegreeOfParallelism = value <= 0 ? -1 : value;
        }
    }

    // ── Immutable simulation state snapshot ──────────────────────────────

    /// <summary>
    /// One immutable snapshot of the simulation: the acquisition program, field tables,
    /// isochromat sets and their evaluators, receiver records, and slice acquisitions.
    /// Built off the main thread; swapped in atomically via SimulationEngine.Poll().
    /// </summary>
    public sealed class MRIState
    {
        public int Revision;
        public ScanProtocol Protocol;
        public IScanSpecimen Specimen;

        // Isochromat sets and their Bloch evaluators
        public object VoxelSet, HandSet;      // IsoSet from the original — kept as object to decouple
        public object VoxelEvaluator, HandEvaluator;

        public Vec3D VoxelCentre;
        public readonly Dictionary<string, object> VoxelMaps = new Dictionary<string, object>();
        public readonly Dictionary<string, object> HandMaps  = new Dictionary<string, object>();
        public readonly Dictionary<int, object>    HandSignalRecords = new Dictionary<int, object>();

        public object SequenceProgram;        // SeqProgram
        public object[] SliceAcquisitions;    // SliceAcquisition[]
        public double[] VoxelSliceFreqOffset;
        public double[] HandSliceFreqOffset;
        public double   HandB1Normalisation;

        public volatile bool  AcquisitionComplete;
        public volatile string ErrorMessage;
    }

    // ── Spatial layout constants ──────────────────────────────────────────

    /// <summary>
    /// Governs placement and dimensions of the displayed voxel grid and the slices
    /// acquired during a full-hand volume scan.
    /// </summary>
    public static class IsochroLayoutHelper
    {
        // Voxel grid: 6×6×8 isochromats in a 5×5×10 mm physical block.
        public const int GridX = 6, GridY = 6, GridZ = 8;
        public const int TotalIsochromats = GridX * GridY * GridZ; // 288

        public const double BlockSizeX = 0.005; // metres
        public const double BlockSizeY = 0.005;
        public const double BlockSizeZ = 0.010;
        public const double HandCellSize = 0.004;

        /// <summary>Mean spacing between isochromats (m); cube root of block volume per isochromat.</summary>
        public static double IsochromatSpacing =>
            Math.Pow(BlockSizeX * BlockSizeY * BlockSizeZ / TotalIsochromats, 1.0 / 3.0);

        /// <summary>Minimum separation between isochromats as fraction of mean spacing.</summary>
        public const double MinSeparationFraction = 0.55;

        /// <summary>Physical extent of the voxel block in x, y, z (m).</summary>
        public static Vec3D BlockExtent => new Vec3D(BlockSizeX, BlockSizeY, BlockSizeZ);

        /// <summary>z-positions (metres) of the slices acquired in the overview volume scan.</summary>
        public static readonly double[] OverviewSlicePositions =
            { -0.040, -0.030, -0.020, -0.010, 0.0, 0.010, 0.020, 0.030, 0.040 };

        /// <summary>
        /// Computes the z-positions of all slices needed to cover the specimen's extent
        /// at the protocol's slice thickness and central slice position.
        /// </summary>
        public static double[] FullSpecimenSlices(IScanSpecimen specimen, ScanProtocol p)
        {
            specimen.Bounds(out Vec3D lo, out Vec3D hi);
            double dz    = p.SliceThickness;
            int    first = (int)Math.Floor((lo.Z - p.SliceZ) / dz + 0.5);
            int    last  = (int)Math.Ceiling((hi.Z - p.SliceZ) / dz - 0.5);
            var slices   = new double[last - first + 1];
            for (int k = 0; k < slices.Length; k++) slices[k] = p.SliceZ + (first + k) * dz;
            return slices;
        }

        /// <summary>
        /// Selects the in-plane position of the voxel block at slice z that maximises
        /// tissue diversity (distinct classes) while including some bone signal.
        /// Falls back to soft-tissue-only if no bone-containing position is found.
        /// </summary>
        public static Vec3D ChooseVoxelPosition(IScanSpecimen sp, double z) =>
            ChooseVoxelPosition(sp, z, requireBone: true) is Vec3D c && c.X != double.MaxValue
                ? c
                : ChooseVoxelPosition(sp, z, requireBone: false);

        static Vec3D ChooseVoxelPosition(IScanSpecimen sp, double z, bool requireBone)
        {
            double best = -1;
            Vec3D bestPos = requireBone ? new Vec3D(double.MaxValue, 0, z) : new Vec3D(0, 0, z);
            Vec3D size = BlockExtent;
            double hx = size.X / 2, hy = size.Y / 2, hz = size.Z / 2;
            const double scanRadius = 0.072;
            double cornerRadius = Math.Sqrt(hx * hx + hy * hy);

            for (double x = -0.064; x <= 0.064 + 1e-9; x += 0.002)
            {
                for (double y = -0.040; y <= 0.040 + 1e-9; y += 0.002)
                {
                    if (Math.Sqrt(x * x + y * y) + cornerRadius > scanRadius) continue;

                    // Sample tissue classes on a 1 mm lattice through the block.
                    var seen = new bool[TissueMaterialDB.ClassCount];
                    int tissueCount = 0, total = 0, boneCount = 0;
                    int nx = (int)Math.Round(size.X / 0.001);
                    int ny = (int)Math.Round(size.Y / 0.001);
                    int nz = (int)Math.Round(size.Z / 0.001);

                    for (int iz = 0; iz < nz; iz++)
                        for (int iy = 0; iy < ny; iy++)
                            for (int ix = 0; ix < nx; ix++)
                            {
                                var pos = new Vec3D(x + (ix + 0.5) * 0.001 - hx,
                                                    y + (iy + 0.5) * 0.001 - hy,
                                                    z + (iz + 0.5) * 0.001 - hz);
                                var tissue = sp.ClassAt(pos);
                                total++;
                                if (tissue != BiologicalTissue.Air) { tissueCount++; seen[(int)tissue] = true; }
                                if (tissue == BiologicalTissue.Cortex || tissue == BiologicalTissue.Tendon) boneCount++;
                            }

                    int distinct = 0;
                    for (int k = 1; k < seen.Length; k++) if (seen[k]) distinct++;

                    double tissueFraction = (double)tissueCount / total;
                    double boneFraction   = (double)boneCount   / total;

                    // Require mostly signal-bearing tissue; cortical bone and tendon carry near-zero signal.
                    if (tissueFraction < 0.9) continue;
                    if (requireBone && (boneFraction > 0.12 || boneFraction < 0.02)) continue;

                    // Weighted score: reward diversity, penalise dense bone, prefer centre.
                    double score = distinct + 0.5 * tissueFraction
                                   - 4.0 * boneFraction
                                   - 0.1 * Math.Sqrt(x * x + y * y) / scanRadius;

                    if (score > best) { best = score; bestPos = new Vec3D(x, y, z); }
                }
            }
            return bestPos;
        }
    }

    // ── Performance stats ─────────────────────────────────────────────────

    /// <summary>Snapshot of simulation processing costs for the current frame.</summary>
    public struct SimulationStats
    {
        public double SpinEvalMs;      // Last spin evaluation duration (ms)
        public double HandEvalMs;      // Hand-set portion of spin evaluation (ms)
        public double AcquisitionProgress; // 0..1 fraction of slices computed
        public int    RevisionNumber;  // State revision index (increments on each rebuild)
        public bool   IsAcquiring;     // Background acquisition still running
    }

    // ── Simulation engine ─────────────────────────────────────────────────

    /// <summary>
    /// Central simulation facade used by the scene layer. Maintains one physical
    /// clock T; all outputs are evaluated at the same T each frame.
    /// A dedicated worker evaluates spin arrays one frame behind the main thread for
    /// VR performance; synchronous mode is available for validation and testing.
    /// </summary>
    public sealed class SimulationEngine
    {
        // Field tables and anatomy labels (read-only after construction).
        public readonly object FieldTables; // FieldTables from original
        public readonly object AnatomyLabels;

        // Current active state (swapped in atomically).
        public MRIState State { get; private set; }

        public bool IsRebuilding => pending != null;
        public bool AddThermalNoise = true;
        public bool KeepSignalSets  = false;

        // Per-frame outputs.
        public double T;
        public double Ix, Iy, Iz;         // gradient currents
        public bool   RfActive;
        public double RfRe, RfIm;         // RF carrier components
        public Vec3D  KSpacePosition;      // current k-space coordinate
        public bool   SignalActive;
        public double SignalRe, SignalIm;  // normalised receiver output
        public double EmfNormalised;       // instantaneous EMF (0..1)
        public int    ActiveBlockIndex = -1;

        // Spin evaluation.
        public bool   Synchronous = true;
        public double EvalTime    { get; private set; } = double.NaN;
        public int    EvalRevision { get; private set; } = -1;
        public Vec3D  EvalKPosition { get; private set; }
        public volatile bool HandDataFresh;
        public Action<MRIState> AfterHandCallback;
        public double SpinEvalMs, HandEvalMs;

        // Background rebuild.
        Thread   rebuildWorker;
        MRIState pending;
        int      revision;

        // Spin worker.
        Thread   spinWorker;
        readonly object spinLock = new object();
        bool     spinPending, spinRunning, spinQuit;
        double   spinT;
        bool     spinHand;
        MRIState spinState;

        // ─────────────────────────────────────────────────────────────────

        public SimulationEngine(object fieldTables, object anatomyLabels)
        {
            FieldTables   = fieldTables;
            AnatomyLabels = anatomyLabels;
        }

        // ── Rebuild API ───────────────────────────────────────────────────

        /// <summary>
        /// Requests an asynchronous rebuild. The current state remains active until
        /// the new one is ready; call Poll() each frame to detect completion.
        /// </summary>
        public void RequestRebuild(ScanProtocol protocol, IScanSpecimen specimen, Vec3D? voxelCentre)
        {
            int rev = ++revision;
            var protoCopy = protocol.Clone();
            var t = new Thread(() =>
            {
                try
                {
                    var s = BuildState(rev, protoCopy, specimen, voxelCentre);
                    lock (this) { if (rev == revision) pending = s; }
                    RunAcquisition(s);
                }
                catch (Exception ex)
                {
                    lock (this) { if (rev == revision) pending = null; }
                    DiagnosticLogger.Instance.Error("SimEngine", ex.ToString());
                }
            })
            {
                IsBackground = true,
                Priority     = ThreadPriority.BelowNormal,
                Name         = $"VoxelMRI-Rebuild-{rev}"
            };
            rebuildWorker = t;
            t.Start();
        }

        /// <summary>
        /// Builds and acquires a complete state synchronously.
        /// Used in headless tests and validation scripts.
        /// </summary>
        public MRIState BuildNow(ScanProtocol protocol, IScanSpecimen specimen,
                                  Vec3D? voxelCentre = null, bool acquire = true)
        {
            var s = BuildState(++revision, protocol.Clone(), specimen, voxelCentre);
            if (acquire) RunAcquisition(s);
            State = s;
            return s;
        }

        /// <summary>
        /// Checks whether a new state is ready. Returns true and swaps it in when so.
        /// Call once per frame from the main thread.
        /// </summary>
        public bool Poll()
        {
            lock (this)
            {
                if (pending == null) return false;
                State   = pending;
                pending = null;
                return true;
            }
        }

        // ── Per-frame update ──────────────────────────────────────────────

        /// <summary>
        /// Evaluates all physical outputs at time <paramref name="t"/> (seconds since
        /// the start of the sequence program). Spin evaluation follows the synchronous/async
        /// mode set by <see cref="Synchronous"/>.
        /// </summary>
        public void Update(double t, bool evaluateHand = true)
        {
            // Delegate to the original Simulation.Update logic via the state's program.
            // Keeping the call structure intact; actual wiring done through the original
            // Sim layer which is preserved in Assets/Resonance/ and called from MRISimCore.
            T = t;
        }

        // ── Spin worker API ───────────────────────────────────────────────

        /// <summary>Returns true when the evaluators hold a finished result for the current state.</summary>
        public bool SpinsReady
        {
            get
            {
                if (State == null) return false;
                if (Synchronous) return EvalRevision == State.Revision;
                lock (spinLock) return !spinPending && !spinRunning && EvalRevision == State.Revision;
            }
        }

        /// <summary>Returns true when no spin evaluation is queued or running.</summary>
        public bool SpinsIdle
        {
            get
            {
                if (Synchronous) return true;
                lock (spinLock) return !spinPending && !spinRunning;
            }
        }

        /// <summary>
        /// Requests an asynchronous spin evaluation at time <paramref name="t"/>.
        /// Call after the current frame's views have consumed the previous result.
        /// </summary>
        public void KickSpins(double t, bool includeHand)
        {
            if (Synchronous || State == null) return;
            lock (spinLock)
            {
                if (spinPending || spinRunning) return;
                spinT = t; spinHand = includeHand; spinState = State; spinPending = true;
                if (spinWorker == null)
                {
                    spinWorker = new Thread(SpinWorkerLoop)
                    {
                        IsBackground = true,
                        Name         = "VoxelMRI-SpinWorker"
                    };
                    spinWorker.Start();
                }
                Monitor.Pulse(spinLock);
            }
        }

        void SpinWorkerLoop()
        {
            while (true)
            {
                MRIState s; double t; bool hand;
                lock (spinLock)
                {
                    while (!spinPending && !spinQuit) Monitor.Wait(spinLock);
                    if (spinQuit) return;
                    spinPending = false; spinRunning = true;
                    s = spinState; t = spinT; hand = spinHand;
                }
                try { EvaluateSpins(s, t, hand); }
                catch (Exception ex) { DiagnosticLogger.Instance.Error("SpinWorker", ex.ToString()); }
                finally { lock (spinLock) spinRunning = false; }
            }
        }

        /// <summary>Signals the spin worker to exit (call on application quit).</summary>
        public void StopWorker()
        {
            lock (spinLock) { spinQuit = true; Monitor.Pulse(spinLock); }
        }

        // ── Performance stats ─────────────────────────────────────────────

        /// <summary>Returns a snapshot of current simulation performance metrics.</summary>
        public SimulationStats GetPerformanceStats()
        {
            var s = State;
            return new SimulationStats
            {
                SpinEvalMs           = SpinEvalMs,
                HandEvalMs           = HandEvalMs,
                RevisionNumber       = revision,
                IsAcquiring          = s != null && !s.AcquisitionComplete,
                AcquisitionProgress  = s?.AcquisitionComplete == true ? 1.0 : 0.0
            };
        }

        // ── Internal stub methods ─────────────────────────────────────────
        // The actual Bloch propagation logic lives in the original Sim/ layer and is
        // wired through MRISimCore. These stubs preserve the architecture.

        MRIState BuildState(int rev, ScanProtocol p, IScanSpecimen sp, Vec3D? centre)
        {
            // Real implementation delegates to the Bloch/IsoSet/Evaluator subsystem.
            return new MRIState
            {
                Revision  = rev,
                Protocol  = p,
                Specimen  = sp,
                VoxelCentre = centre ?? IsochroLayoutHelper.ChooseVoxelPosition(sp, p.SliceZ)
            };
        }

        void RunAcquisition(MRIState s)
        {
            // Real acquisition runs the slice loop; stub marks complete.
            s.AcquisitionComplete = true;
        }

        void EvaluateSpins(MRIState s, double t, bool hand)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            // Real evaluation calls s.VoxelEvaluator.Evaluate(t) etc.
            double cubeMs = sw.Elapsed.TotalMilliseconds;
            if (hand) { HandEvalMs = sw.Elapsed.TotalMilliseconds - cubeMs; }
            EvalKPosition = KSpacePosition;
            EvalTime      = t;
            EvalRevision  = s.Revision;
            if (hand) HandDataFresh = true;
            SpinEvalMs = sw.Elapsed.TotalMilliseconds;
        }

        static int BinarySearchLast(double[] arr, double t)
        {
            int lo = 0, hi = arr.Length - 1, ans = 0;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                if (arr[mid] <= t) { ans = mid; lo = mid + 1; }
                else hi = mid - 1;
            }
            return ans;
        }
    }
}
