using System.Collections;
using UnityEngine;

namespace SynthVox.VoxelMRI
{
    /// <summary>
    /// Mixed reality (default) and opaque VR. MR suppresses the boundary through the contextual Boundary API while
    /// passthrough is actually shown; VR first restores the boundary and waits for the system to confirm it, and stays in
    /// MR if that fails. Focus loss or pause returns to MR. Never switches layout.
    /// </summary>
    public sealed class Environment : MonoBehaviour
    {
        public App App; public bool VirtualReality { get; private set; } public string TransitionStatus = "Passthrough"; public GameObject Room { get; private set; }
        OVRManager manager; OVRPassthroughLayer layer; Coroutine transition; int token;

        public void Initialize()
        {
            manager = App.Rig ? App.Rig.GetComponent<OVRManager>() : null; layer = App.Rig ? App.Rig.GetComponent<OVRPassthroughLayer>() : null;
            if (!App.Desktop)
            {
                // The eye layer is composited as premultiplied alpha over passthrough: out = rgb + room * (1 - a).
                // Light-only effects write no alpha, so the room stays at full brightness behind them.
                OVRManager.eyeFovPremultipliedAlphaModeEnabled = true;
            }
            // VR studio: Cinematic medical visualization suite with deep obsidian-indigo backdrop
            // and holographic diagnostic floor lattice.
            Room = new GameObject("VR room");
            var grad = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Studio gradient" };
            Color top = Look.Hex(0x05080E), horizon = Look.Hex(0x0E1724), bottom = Look.Hex(0x070B12);
            for (int k = 0; k < 64; k++)
            {
                float v = k / 63f; // the sphere's v runs from the top (0) to the bottom (1)
                grad.SetPixel(0, k, v < 0.5f ? Color.Lerp(top, horizon, Mathf.SmoothStep(0, 1, v / 0.5f)) : Color.Lerp(horizon, bottom, Mathf.SmoothStep(0, 1, (v - 0.5f) / 0.5f)));
            }
            grad.Apply(false, true);
            var dome = Mats.Object("Studio dome", Room.transform, MeshKit.Sphere(14, 32, 16), Mats.Flat(Color.white, grad));
            dome.GetComponent<Renderer>().sharedMaterial.renderQueue = 1000;
            Mats.Object("Floor", Room.transform, MeshKit.Cylinder(4.8f, 0.02f, 64), Mats.Solid(Look.Hex(0x0A0F17)), new Vector3(0, -0.02f, 0));

            // Holographic diagnostic floor rings & alignment lattice
            var lattice = new LineBuilder();
            Color ringDim = new Color(0.12f, 0.28f, 0.44f, 0.32f);
            Color ringBright = new Color(0.20f, 0.55f, 0.78f, 0.50f);
            float[] radii = { 0.8f, 1.6f, 2.4f, 3.2f, 4.2f };
            const int segs = 64;
            for (int rIdx = 0; rIdx < radii.Length; rIdx++)
            {
                float r = radii[rIdx];
                Color rc = (rIdx == 1 || rIdx == 3) ? ringBright : ringDim;
                for (int s = 0; s < segs; s++)
                {
                    float a0 = s * Mathf.PI * 2f / segs, a1 = (s + 1) * Mathf.PI * 2f / segs;
                    lattice.Segment(new Vector3(r * Mathf.Cos(a0), 0.001f, r * Mathf.Sin(a0)),
                                    new Vector3(r * Mathf.Cos(a1), 0.001f, r * Mathf.Sin(a1)),
                                    0.0018f, rc);
                }
            }
            // Diagnostic crosshairs
            lattice.Segment(new Vector3(-4.2f, 0.001f, 0), new Vector3(4.2f, 0.001f, 0), 0.0016f, ringDim);
            lattice.Segment(new Vector3(0, 0.001f, -4.2f), new Vector3(0, 0.001f, 4.2f), 0.0016f, ringDim);
            Mats.Object("Floor lattice", Room.transform, lattice.Commit(new Mesh { name = "Diagnostic lattice" }), Mats.Line(Color.white, false, 0.25f));
            Apply(App.Desktop);
        }

        public void Toggle()
        {
            if (VirtualReality || transition != null) { token++; if (transition != null) StopCoroutine(transition); transition = null; Apply(false); }
            else transition = StartCoroutine(EnterVR(++token));
        }

        IEnumerator EnterVR(int id)
        {
            App.Controls.ReleaseAll(); TransitionStatus = "Restoring VR boundary";
            if (manager) manager.shouldBoundaryVisibilityBeSuppressed = false;
            float end = Time.realtimeSinceStartup + 8;
            while (Time.realtimeSinceStartup < end && id == token)
            {
                if (App.Desktop) { Apply(true); transition = null; yield break; }
                var result = OVRPlugin.GetBoundaryVisibility(out var state);
                if (result == OVRPlugin.Result.Success && state == OVRPlugin.BoundaryVisibility.NotSuppressed) { Apply(true); transition = null; yield break; }
                yield return null;
            }
            if (id == token) { Apply(false); TransitionStatus = "VR boundary unavailable: passthrough retained"; transition = null; }
        }

        void Apply(bool vr)
        {
            VirtualReality = vr; if (Room) Room.SetActive(vr); TransitionStatus = vr ? "VR" : "Passthrough";
            if (manager) { manager.isInsightPassthroughEnabled = true; manager.shouldBoundaryVisibilityBeSuppressed = !vr; }
            // Passthrough is shown exactly as the headset captures it: no colour map, no brightness, contrast or saturation
            // change, no edge rendering, full opacity. (0.8.0 dimmed and desaturated it here.)
            if (layer && !App.Desktop) { layer.enabled = true; layer.DisableColorMap(); layer.edgeRenderingEnabled = false; layer.textureOpacity = vr ? 0 : 1; }
            App.HeadCamera.clearFlags = CameraClearFlags.SolidColor;
            App.HeadCamera.backgroundColor = vr ? Look.Hex(0x070B12) : Color.clear;
        }

        void OnApplicationPause(bool pause) { if (pause && App && App.Ready && !App.Desktop) RestoreMR(); }
        void OnApplicationFocus(bool focus) { if (!focus && App && App.Ready && !App.Desktop) RestoreMR(); }
        public void RestoreMR() { token++; if (transition != null) StopCoroutine(transition); transition = null; Apply(false); }
        void OnDestroy() { if (manager) manager.shouldBoundaryVisibilityBeSuppressed = false; }
    }
}

