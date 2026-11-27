using System;
using System.Text;
using UnityEngine;

namespace SynthVox.VoxelMRI.Core
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  DiagnosticLogger.cs — Lightweight runtime event and error logger
    //  SynthVox VoxelMRI VR  |  v1.0.0
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// Lightweight diagnostic logger that accumulates runtime events, warnings, and
    /// errors in a circular buffer (capacity: 512 entries). Call <see cref="Flush"/>
    /// to write a summary to Unity's console. The singleton <see cref="Instance"/>
    /// is accessible from any thread; writes are lock-protected.
    /// </summary>
    public sealed class DiagnosticLogger
    {
        /// <summary>Shared application-wide logger instance.</summary>
        public static readonly DiagnosticLogger Instance = new DiagnosticLogger();

        const int Capacity = 512;
        readonly string[] buffer = new string[Capacity];
        readonly object   gate   = new object();
        int head, count;

        DiagnosticLogger() { }

        // ── Logging API ───────────────────────────────────────────────────

        /// <summary>Records an informational entry tagged with <paramref name="category"/>.</summary>
        public void Log(string category, string message) =>
            Append($"[{DateTime.UtcNow:HH:mm:ss.fff}][{category}] {message}");

        /// <summary>Records a warning entry and passes it to Unity's console.</summary>
        public void Warn(string category, string message)
        {
            Append($"[{DateTime.UtcNow:HH:mm:ss.fff}][{category}] WARN: {message}");
            Debug.LogWarning($"[VoxelMRI/{category}] {message}");
        }

        /// <summary>Records an error entry and passes it to Unity's console.</summary>
        public void Error(string category, string message)
        {
            Append($"[{DateTime.UtcNow:HH:mm:ss.fff}][{category}] ERROR: {message}");
            Debug.LogError($"[VoxelMRI/{category}] {message}");
        }

        // ── Output ────────────────────────────────────────────────────────

        /// <summary>
        /// Writes the last <paramref name="n"/> log entries to the Unity console
        /// as a single formatted block.
        /// </summary>
        public void Flush(int n = 30)
        {
            var sb = new StringBuilder();
            sb.AppendLine("━━━ VoxelMRI Diagnostic Log ━━━");
            lock (gate)
            {
                int show  = Math.Min(n, count);
                int start = count < Capacity ? 0 : head;
                for (int i = count - show; i < count; i++)
                    sb.AppendLine(buffer[(start + i) % Capacity]);
            }
            sb.Append("━━━ End ━━━");
            Debug.Log(sb.ToString());
        }

        // ── Internal ──────────────────────────────────────────────────────

        void Append(string entry)
        {
            lock (gate)
            {
                buffer[head] = entry;
                head = (head + 1) % Capacity;
                if (count < Capacity) count++;
            }
        }
    }
}
