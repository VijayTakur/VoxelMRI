using System.Collections.Generic;
using SynthVox.VoxelMRI.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SynthVox.VoxelMRI
{
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    //  SceneController.cs — VR and desktop input handler for VoxelMRI VR
    //  SynthVox VoxelMRI VR  |  v1.0.0
    //
    //  Handles all user input: Meta Quest Touch Plus controllers, hand tracking,
    //  and Windows desktop (mouse + keyboard). Input is accepted only after a
    //  neutral-release cycle to avoid button repetition on scene load.
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    // ── Input gate ────────────────────────────────────────────────────────

    /// <summary>
    /// Accepts input only after the user has fully released all controls at least once.
    /// Any loss of controller availability disarms the gate so phantom button events
    /// on reconnect are silently discarded.
    /// </summary>
    public sealed class InputGate
    {
        public bool Armed { get; private set; }
        public void Reset() => Armed = false;

        /// <summary>
        /// Returns true when the gate is armed and <paramref name="available"/> is true.
        /// Arms automatically on the first frame that is both available and neutral.
        /// </summary>
        public bool Sample(bool available, bool neutral)
        {
            if (!available) { Armed = false; return false; }
            if (!Armed) { if (neutral) Armed = true; return false; }
            return true;
        }
    }

    // ── Haptic patterns ───────────────────────────────────────────────────

    /// <summary>Pre-defined haptic feedback intensities for common interaction events.</summary>
    public enum HapticPattern
    {
        Light,   // Button confirmation (25% / 18 ms)
        Medium,  // Grab start (50% / 30 ms)
        Strong,  // Error or boundary hit (80% / 50 ms)
        Double   // Two-pulse attention cue
    }

    // ── Controller side state ─────────────────────────────────────────────

    sealed class ControllerSide
    {
        public readonly InputGate Gate = new InputGate();
        public Transform Anchor, Model; public OVRHand Hand; public Animator Animator;
        public bool Trigger, Grip, One, Two, StickClick, Flick, HandMode, Scrubbing;
        public Transform Held; public string HeldKind;
        public Vector3 HeldOffset; public Quaternion HeldRotation, GrabAim, GrabShared;
        public float HeldYaw, KnobRepeatTimer;
        public readonly List<TextMeshPro> HelpLabels = new List<TextMeshPro>();
        public readonly List<Transform>   BoneTargets = new List<Transform>();
        public Transform SelectionRay; public Renderer[] HandRenderers;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    public sealed class SceneController : MonoBehaviour
    {
        // ── Inspector wiring ──────────────────────────────────────────────
        public MRISimCore App;
        public Transform  LeftControllerModel, RightControllerModel;
        public OVRHand    LeftHand, RightHand;

        // ── Public state ──────────────────────────────────────────────────
        public bool HelpVisible      { get; private set; }
        public bool IsLeftHandMode   => sides[0].HandMode;

        // ── Internal ─────────────────────────────────────────────────────
        readonly ControllerSide[] sides = { new ControllerSide(), new ControllerSide() };
        bool initialized, hadFocus, desktopScrubbing;
        Transform  desktopHeld; string desktopHeldKind;
        Vector3    desktopHeldOffset; float desktopHeldDistance;
        Transform  desktopTurning; string desktopTurnKind;
        Vector2    lastMousePosition;
        readonly RaycastHit[] hitBuffer = new RaycastHit[32];

        // Controller bone key names for help label anchors.
        static readonly string[][] BoneNames =
        {
            new[] { "left_b_trigger_front", "left_b_trigger_grip", "left_b_thumbstick", "b_button_x", "b_button_y" },
            new[] { "right_b_trigger_front","right_b_trigger_grip","right_b_thumbstick","b_button_a", "b_button_b" }
        };

        // ── Initialisation ────────────────────────────────────────────────

        void Init()
        {
            var font = Resources.Load<TMP_FontAsset>("AtlasSansSDF")
                ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF")
                ?? TMP_Settings.defaultFontAsset;
            for (int i = 0; i < 2; i++)
            {
                var s = sides[i];
                s.Model  = i == 0 ? LeftControllerModel  : RightControllerModel;
                s.Hand   = i == 0 ? LeftHand  : RightHand;
                s.Anchor = i == 0 ? App.VRCameraRig.leftControllerAnchor : App.VRCameraRig.rightControllerAnchor;
                s.Animator      = s.Model?.GetComponentInChildren<Animator>(true);
                s.HandRenderers = s.Hand  ? s.Hand.GetComponentsInChildren<Renderer>(true) : new Renderer[0];

                // Selection ray (thin cylinder pointing from aim).
                var rayGO = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rayGO.name = $"SelectionRay_{(i == 0 ? "L" : "R")}";
                rayGO.transform.SetParent(transform, false);
                rayGO.SetActive(false);
                s.SelectionRay = rayGO.transform;

                // Help labels (one per control).
                for (int k = 0; k < 5; k++)
                {
                    // Find bone transform.
                    Transform bone = null;
                    if (s.Model != null)
                        foreach (var t in s.Model.GetComponentsInChildren<Transform>(true))
                            if (t.name == BoneNames[i][k]) { bone = t; break; }
                    s.BoneTargets.Add(bone);

                    // Label.
                    var go = new GameObject($"HelpLabel_{k}");
                    go.transform.SetParent(transform, false);
                    var tmp = go.AddComponent<TextMeshPro>();
                    tmp.font = font; tmp.fontSize = 0.085f;
                    tmp.color = Color.white; tmp.alignment = TextAlignmentOptions.Center;
                    tmp.rectTransform.sizeDelta = new Vector2(0.12f, 0.02f);
                    go.SetActive(false);
                    s.HelpLabels.Add(tmp);
                }
            }
            OVRManager.InputFocusLost += OnFocusLost;
            initialized = true;
        }

        // ── Unity lifecycle ───────────────────────────────────────────────

        void Update()
        {
            if (!App || !App.Ready) return;
            if (!initialized) Init();

            bool hasFocus = Application.isFocused && (App.IsDesktop || OVRManager.hasInputFocus);
            if (!hasFocus) { if (hadFocus) OnFocusLost(); foreach (var s in sides) HideController(s); hadFocus = false; return; }
            hadFocus = true;

            if (App.IsDesktop) { foreach (var s in sides) HideController(s); UpdateDesktop(); return; }
            for (int i = 0; i < 2; i++) UpdateController(i);
        }

        // ── Focus ─────────────────────────────────────────────────────────

        void OnFocusLost()
        {
            ReleaseAll();
            foreach (var s in sides) HideController(s);
            if (App?.Ready == true) { App.Pause(); if (!App.IsDesktop) App.Environment?.RestoreMR(); }
        }

        public void ReleaseAll()
        {
            desktopHeld = null; desktopTurning = null; desktopScrubbing = false;
            App?.EndScrub(false);
            foreach (var s in sides)
            {
                if (s.HeldKind == "region" && s.Held) App?.CommitRegion();
                s.Held = null; s.HeldKind = null; s.Scrubbing = false;
                s.Gate.Reset(); s.Trigger = s.Grip = s.One = s.Two = s.StickClick = s.Flick = false;
                s.SelectionRay?.gameObject.SetActive(false);
            }
        }

        void HideController(ControllerSide s)
        {
            if (s.Model) s.Model.gameObject.SetActive(false);
            if (s.HandRenderers != null) foreach (var r in s.HandRenderers) if (r) r.forceRenderingOff = true;
            foreach (var l in s.HelpLabels) l.gameObject.SetActive(false);
            s.SelectionRay?.gameObject.SetActive(false);
        }

        // ── VR controller update ──────────────────────────────────────────

        void UpdateController(int i)
        {
            var s = sides[i];
            var c = i == 0 ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
            bool controller = OVRInput.IsControllerConnected(c) &&
                              OVRInput.GetControllerPositionTracked(c) &&
                              OVRInput.GetControllerOrientationTracked(c);
            bool hand = !controller && s.Hand != null && s.Hand.IsTracked && s.Hand.IsDataHighConfidence;

            if (hand != s.HandMode) { ReleaseSide(s); s.HandMode = hand; }
            if (!controller && !hand) { ReleaseSide(s); HideController(s); return; }

            if (s.Model) s.Model.gameObject.SetActive(controller);
            if (s.HandRenderers != null) foreach (var r in s.HandRenderers) if (r) r.forceRenderingOff = !hand;

            // Read inputs.
            bool pinch   = hand && s.Hand.GetFingerIsPinching(OVRHand.HandFinger.Index);
            float trigger = controller ? OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, c) : pinch ? 1f : 0f;
            float grip    = controller ? OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger,  c) : pinch ? 1f : 0f;
            bool  one     = controller && OVRInput.Get(OVRInput.Button.One,              c);
            bool  two     = controller && OVRInput.Get(OVRInput.Button.Two,              c);
            var   stick   = controller ? OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, c) : Vector2.zero;
            bool  stickClick = controller && OVRInput.Get(OVRInput.Button.PrimaryThumbstick, c);
            AnimateController(s.Animator, c);

            Transform aim = hand ? s.Hand.PointerPose : s.Anchor;
            if (!aim) { ReleaseSide(s); HideController(s); return; }

            bool neutral = trigger < 0.15f && grip < 0.15f && !one && !two && !stickClick && stick.sqrMagnitude < 0.01f;
            bool ready   = s.Gate.Sample(true, neutral);
            var ray      = new Ray(aim.position, aim.forward);
            var target   = PickTarget(ray, out Vector3 hitPoint);
            bool t  = trigger > 0.65f, g = grip > 0.65f;

            if (ready)
            {
                // Trigger: strip icon or proton select.
                if (t && !s.Trigger && target)
                {
                    var btn = target.GetComponent<StripButton>();
                    if (btn) { if (btn.Action == "seek") s.Scrubbing = App.BeginScrub(ray); else if (!App.Scrubbing) App.DispatchAction(btn.Action); PlayHaptic(c, HapticPattern.Light); }
                    else if (App.SelectProton(ray)) PlayHaptic(c, HapticPattern.Light);
                }
                if (s.Scrubbing) { if (t) App.DragScrub(ray); else { App.EndScrub(); s.Scrubbing = false; } }

                // Grip: grab an item.
                if (g && !s.Grip && target && !App.Scrubbing && !target.GetComponent<StripButton>())
                {
                    var grab = target.GetComponentInParent<Grabbable>();
                    if (grab && grab.transform != sides[1 - i].Held)
                    {
                        s.Held = grab.transform; s.HeldKind = grab.Kind; s.HeldYaw = App.SharedYaw;
                        s.HeldOffset   = Quaternion.Inverse(aim.rotation) * (grab.transform.position - aim.position);
                        s.HeldRotation = Quaternion.Inverse(aim.rotation) * grab.transform.rotation;
                        s.GrabAim = aim.rotation; s.GrabShared = App.SharedRotation;
                        PlayHaptic(c, HapticPattern.Medium);
                    }
                }
                if (!g && s.Held) { if (s.HeldKind == "region") App.CommitRegion(); s.Held = null; s.HeldKind = null; }

                if (s.Held)
                {
                    Vector3 newPos = aim.position + aim.rotation * s.HeldOffset;
                    if (s.HeldKind == "region") App.DragRegion(newPos);
                    else
                    {
                        s.Held.position = newPos;
                        if (IsLinked(s.HeldKind))
                        {
                            if (Mathf.Abs(stick.x) > 0.15f)
                                s.GrabShared = Quaternion.AngleAxis(stick.x * 60 * Time.deltaTime, Vector3.up) * s.GrabShared;
                            App.SetShared(aim.rotation * Quaternion.Inverse(s.GrabAim) * s.GrabShared);
                        }
                        else if (s.HeldKind != "strip") s.Held.rotation = aim.rotation * s.HeldRotation;
                        if (Mathf.Abs(stick.y) > 0.15f) App.ScaleItem(s.Held, Mathf.Exp(stick.y * Time.deltaTime * 0.6f));
                    }
                }

                // Buttons.
                if (one && !s.One && !App.Scrubbing) { if (i == 1) App.Next(); else App.TogglePlay(); PlayHaptic(c, HapticPattern.Light); }
                if (two && !s.Two && !App.Scrubbing) { if (i == 1) App.Previous(); else ToggleHelp(); PlayHaptic(c, HapticPattern.Light); }
                if (stickClick && !s.StickClick && !s.Held && i == 0 && stick.sqrMagnitude < 0.09f) App.Recenter();
                if (!s.Held && !App.Scrubbing)
                {
                    bool flickH = Mathf.Abs(stick.x) > 0.7f && Mathf.Abs(stick.x) > Mathf.Abs(stick.y) * 1.5f;
                    if (flickH && !s.Flick) { s.Flick = true; if (stick.x > 0) App.Next(); else App.Previous(); PlayHaptic(c, HapticPattern.Light); }
                    else if (Mathf.Abs(stick.x) < 0.3f) s.Flick = false;
                }
            }
            s.Trigger = t; s.Grip = g; s.One = one; s.Two = two; s.StickClick = stickClick;

            // Show selection ray when pointing at something interactive.
            bool showRay = target != null && !s.Held && ready;
            s.SelectionRay.gameObject.SetActive(showRay);
            if (showRay)
            {
                float len = Vector3.Distance(aim.position, hitPoint);
                s.SelectionRay.position = aim.position;
                s.SelectionRay.rotation = Quaternion.FromToRotation(Vector3.up, aim.forward);
                s.SelectionRay.localScale = new Vector3(1, len, 1);
            }
            UpdateHelpLabels(s, i, controller && ready);
        }

        // ── Desktop update ────────────────────────────────────────────────

        void UpdateDesktop()
        {
            var mouse = Mouse.current; var key = Keyboard.current;
            if (mouse == null || key == null) return;

            var  mousePos = mouse.position.ReadValue();
            var  ray      = App.HeadCamera.ScreenPointToRay(mousePos);
            var  target   = PickTarget(ray, out var hitPoint);

            if (mouse.leftButton.wasPressedThisFrame && target)
            {
                var btn = target.GetComponent<StripButton>();
                if (btn) { if (btn.Action == "seek") desktopScrubbing = App.BeginScrub(ray); else App.DispatchAction(btn.Action); }
                else if (App.SelectProton(ray)) { }
                else
                {
                    var grab = target.GetComponentInParent<Grabbable>();
                    if (grab) { desktopHeld = grab.transform; desktopHeldKind = grab.Kind; desktopHeldDistance = Vector3.Distance(ray.origin, hitPoint); desktopHeldOffset = desktopHeld.position - hitPoint; }
                }
            }
            if (desktopScrubbing) { if (mouse.leftButton.isPressed) App.DragScrub(ray); else { App.EndScrub(); desktopScrubbing = false; } }
            if (!mouse.leftButton.isPressed && desktopHeld) { if (desktopHeldKind == "region") App.CommitRegion(); desktopHeld = null; }
            if (desktopHeld)
            {
                var p = ray.GetPoint(desktopHeldDistance) + desktopHeldOffset;
                if (desktopHeldKind == "region") App.DragRegion(p); else desktopHeld.position = p;
            }

            // Scroll zoom.
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                var cam = App.HeadCamera.transform;
                cam.position += cam.forward * Mathf.Clamp(scroll * 0.0008f, -0.2f, 0.2f);
            }

            // Right-drag: rotate item or orbit view.
            if (mouse.rightButton.wasPressedThisFrame)
            {
                var grab = target?.GetComponentInParent<Grabbable>();
                desktopTurning = grab != null && grab.Kind != "region" && grab.Kind != "strip" ? grab.transform : null;
                desktopTurnKind = grab?.Kind;
            }
            if (!mouse.rightButton.isPressed) desktopTurning = null;
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mousePos - lastMousePosition;
                var cam = App.HeadCamera.transform;
                if (desktopTurning) RotateTarget(desktopTurning, desktopTurnKind,
                    Quaternion.AngleAxis(-delta.x * 0.35f, cam.up) * Quaternion.AngleAxis(delta.y * 0.35f, cam.right));
                else
                {
                    var pivot = App.DashboardCentre;
                    cam.RotateAround(pivot, Vector3.up, delta.x * 0.15f);
                    cam.RotateAround(pivot, cam.right, -delta.y * 0.12f);
                    cam.LookAt(pivot);
                }
            }

            // Q/E roll.
            var rollTarget = desktopHeld ? desktopHeld : desktopTurning ? desktopTurning
                : target?.GetComponentInParent<Grabbable>()?.transform;
            string rollKind = rollTarget?.GetComponent<Grabbable>()?.Kind;
            if (rollTarget && rollKind != "region" && rollKind != "strip")
            {
                float roll = (key.qKey.isPressed ? 1 : 0) - (key.eKey.isPressed ? 1 : 0);
                if (roll != 0) RotateTarget(rollTarget, rollKind,
                    Quaternion.AngleAxis(roll * 60 * Time.deltaTime, App.HeadCamera.transform.forward));
            }
            lastMousePosition = mousePos;

            // Keyboard shortcuts.
            if (key.spaceKey.wasPressedThisFrame || key.xKey.wasPressedThisFrame) App.TogglePlay();
            if (key.rightArrowKey.wasPressedThisFrame || key.pageDownKey.wasPressedThisFrame || key.aKey.wasPressedThisFrame) App.Next();
            if (key.leftArrowKey.wasPressedThisFrame  || key.pageUpKey.wasPressedThisFrame   || key.bKey.wasPressedThisFrame) App.Previous();
            if (key.commaKey.wasPressedThisFrame)  App.MoveSection(-1);
            if (key.periodKey.wasPressedThisFrame) App.MoveSection(1);
            if (key.sKey.wasPressedThisFrame) App.DispatchAction("speed");
            if (key.rKey.wasPressedThisFrame) App.Recenter();
            if (key.vKey.wasPressedThisFrame) App.DispatchAction("mode");
            if (key.mKey.wasPressedThisFrame) App.DispatchAction("voice");
            if (key.hKey.wasPressedThisFrame) ToggleHelp();
            if (key.fKey.wasPressedThisFrame) App.DispatchAction("perf");
            if (key.cKey.wasPressedThisFrame) App.DispatchAction("subtitles");
            if (key.lKey.wasPressedThisFrame) App.DispatchAction("lang");
            if (key.tabKey.wasPressedThisFrame) App.DispatchAction("chapter_menu");
        }

        // ── Utilities ─────────────────────────────────────────────────────

        bool IsLinked(string kind) => kind == "scanner" || (kind == "cube" && App.SyncTissueBlock);

        void RotateTarget(Transform t, string kind, Quaternion delta)
        {
            if (IsLinked(kind)) App.RotateShared(delta);
            else t.rotation = delta * t.rotation;
        }

        public Collider PickTarget(Ray ray, out Vector3 hitPoint)
        {
            int count = Physics.RaycastNonAlloc(ray, hitBuffer, 5f, ~0, QueryTriggerInteraction.Collide);
            Collider best = null; float bestRank = float.MaxValue; hitPoint = ray.GetPoint(2);
            for (int i = 0; i < count; i++)
            {
                var h = hitBuffer[i]; var col = h.collider;
                bool isIcon = col.GetComponent<StripButton>() != null;
                var  grab   = col.GetComponent<Grabbable>();
                if (!isIcon && grab == null) continue;
                float rank = h.distance + (isIcon ? -0.3f : grab.Kind == "region" ? -0.2f : 0f);
                if (rank < bestRank) { bestRank = rank; best = col; hitPoint = h.point; }
            }
            return best;
        }

        public void ToggleHelp() { HelpVisible = !HelpVisible; }

        void UpdateHelpLabels(ControllerSide s, int i, bool usable)
        {
            string[] labels  = { "Select", s.Held ? "Release" : "Move", i == 0 ? "Click: recenter" : "◂ ▸ step", i == 0 ? (App.Playing ? "Pause" : "Play") : "Next", i == 0 ? "Help" : "Prev" };
            Vector3[] offsets = {
                new Vector3(0, 0.008f, 0.034f),
                new Vector3(i == 0 ? -0.042f : 0.042f, -0.018f, 0),
                new Vector3(i == 0 ?  0.036f :-0.036f,  0.022f, 0.014f),
                new Vector3(i == 0 ? -0.043f : 0.043f,  0.004f,-0.018f),
                new Vector3(i == 0 ? -0.043f : 0.043f,  0.018f, 0.012f)
            };
            for (int k = 0; k < 5; k++)
            {
                var lbl = s.HelpLabels[k];
                bool show = HelpVisible && usable && s.BoneTargets[k] != null;
                lbl.gameObject.SetActive(show);
                if (!show) continue;
                lbl.text = labels[k];
                lbl.transform.position = s.BoneTargets[k].position + s.Anchor.TransformVector(offsets[k]);
                lbl.transform.rotation = Quaternion.LookRotation(lbl.transform.position - App.HeadCamera.transform.position, App.HeadCamera.transform.up);
            }
        }

        // ── Haptics ───────────────────────────────────────────────────────

        /// <summary>Plays haptic feedback on controller <paramref name="c"/> with the specified pattern.</summary>
        public void PlayHaptic(OVRInput.Controller c, HapticPattern pattern)
        {
            switch (pattern)
            {
                case HapticPattern.Light:  OVRInput.SetControllerVibration(0.25f, 0.18f, c); StartCoroutine(StopHapticAfter(c, 0.035f)); break;
                case HapticPattern.Medium: OVRInput.SetControllerVibration(0.50f, 0.30f, c); StartCoroutine(StopHapticAfter(c, 0.050f)); break;
                case HapticPattern.Strong: OVRInput.SetControllerVibration(0.80f, 0.50f, c); StartCoroutine(StopHapticAfter(c, 0.080f)); break;
                case HapticPattern.Double:
                    OVRInput.SetControllerVibration(0.50f, 0.30f, c);
                    StartCoroutine(DoubleHaptic(c));
                    break;
            }
        }

        System.Collections.IEnumerator StopHapticAfter(OVRInput.Controller c, float delay)
        { yield return new WaitForSeconds(delay); OVRInput.SetControllerVibration(0, 0, c); }

        System.Collections.IEnumerator DoubleHaptic(OVRInput.Controller c)
        {
            yield return new WaitForSeconds(0.04f); OVRInput.SetControllerVibration(0, 0, c);
            yield return new WaitForSeconds(0.05f); OVRInput.SetControllerVibration(0.50f, 0.30f, c);
            yield return new WaitForSeconds(0.04f); OVRInput.SetControllerVibration(0, 0, c);
        }

        static void AnimateController(Animator anim, OVRInput.Controller c)
        {
            if (!anim) return;
            anim.SetFloat("Button 1",  OVRInput.Get(OVRInput.Button.One,   c) ? 1 : 0);
            anim.SetFloat("Button 2",  OVRInput.Get(OVRInput.Button.Two,   c) ? 1 : 0);
            anim.SetFloat("Button 3",  OVRInput.Get(OVRInput.Button.Start, c) ? 1 : 0);
            anim.SetFloat("Trigger",   OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, c));
            anim.SetFloat("Grip",      OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger,  c));
            var stick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, c);
            anim.SetFloat("Joy X", stick.x); anim.SetFloat("Joy Y", stick.y);
        }

        void ReleaseSide(ControllerSide s)
        {
            if (s.Scrubbing) App?.EndScrub(false);
            if (s.HeldKind == "region" && s.Held) App?.CommitRegion();
            s.Held = null; s.HeldKind = null; s.Scrubbing = false; s.Gate.Reset();
            s.Trigger = s.Grip = s.One = s.Two = false;
        }

        void OnApplicationFocus(bool focus) { if (!focus && initialized) OnFocusLost(); }
        void OnDisable()  => ReleaseAll();
        void OnDestroy()  { if (initialized) OVRManager.InputFocusLost -= OnFocusLost; }
    }
}
