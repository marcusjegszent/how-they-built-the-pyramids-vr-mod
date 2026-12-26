using System.Reflection;
using HarmonyLib;
using Pyramid.CameraRig;
using Pyramid.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace PyramidVR
{
    /// <summary>
    /// Eigene VR-Kamera. Die Spielkamera zeichnet nicht mehr, ihr Transform folgt aber dem Kopf,
    /// weil Zielen, Greifen, Laufrichtung und Namensschilder im Spiel davon abhaengen.
    /// </summary>
    [DefaultExecutionOrder(30000)]
    internal sealed class VRRig : MonoBehaviour
    {
        public static VRRig I { get; private set; }

        public Camera Cam { get; private set; }
        public GameCamera Game { get; private set; }
        public Transform Root { get; private set; }
        public bool Playing { get; private set; }
        public bool Scripted => _scripted;

        private static readonly AccessTools.FieldRef<GameCamera, Transform> TargetRef = AccessTools.FieldRefAccess<GameCamera, Transform>("_target");
        private static readonly AccessTools.FieldRef<GameCamera, float> EyeYRef = AccessTools.FieldRefAccess<GameCamera, float>("_eyeY");
        private static readonly AccessTools.FieldRef<GameCamera, float> YawRef = AccessTools.FieldRefAccess<GameCamera, float>("_yaw");
        private static readonly AccessTools.FieldRef<GameCamera, float> PitchRef = AccessTools.FieldRefAccess<GameCamera, float>("_pitch");
        private static readonly FieldInfo RendererIndex = typeof(UniversalAdditionalCameraData).GetField("m_RendererIndex", BindingFlags.Instance | BindingFlags.NonPublic);

        private float _turn;
        private Vector3 _origin;
        private bool _hasOrigin, _snapLatch, _menuPlaced, _scripted;
        private Vector3 _wrotePos;
        private Quaternion _wroteRot = Quaternion.identity;
        private float _nextFind;
        private bool _loggedHead;

        private void Awake()
        {
            I = this;
            Root = new GameObject("PyramidVR Rig").transform;
            Root.SetParent(transform, false);
            var go = new GameObject("PyramidVR Camera");
            go.transform.SetParent(Root, false);
            Cam = go.AddComponent<Camera>();
            Cam.enabled = false;
            XRDevice.DisableAutoXRCameraTracking(Cam, true);
            Application.onBeforeRender += BeforeRender;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            XRSettings.eyeTextureResolutionScale = Plugin.RenderScale.Value;
        }

        private void OnDestroy() => Application.onBeforeRender -= BeforeRender;

        private void Update()
        {
            XRInput.Poll();
            if (Game == null && Time.unscaledTime >= _nextFind)
            {
                _nextFind = Time.unscaledTime + 0.5f;
                Game = Object.FindFirstObjectByType<GameCamera>();
                if (Game != null) Adopt();
            }

            // Das Headset gibt den Takt vor.
            if (QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0;
            if (Application.targetFrameRate != -1) Application.targetFrameRate = -1;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f8Key.wasPressedThisFrame) Recenter();
                if (kb.f7Key.wasPressedThisFrame)
                {
                    Plugin.HandAim.Value = !Plugin.HandAim.Value;
                    Plugin.Log.LogInfo($"Zielen mit der Hand: {Plugin.HandAim.Value}");
                }
                if (kb.f9Key.wasPressedThisFrame)
                {
                    Plugin.PostProcessing.Value = !Plugin.PostProcessing.Value;
                    Cam.GetUniversalAdditionalCameraData().renderPostProcessing = Plugin.PostProcessing.Value;
                    Plugin.Log.LogInfo($"Nachbearbeitung: {Plugin.PostProcessing.Value}");
                }
            }
            NoLensMasks();
            Turn();
        }

        /// <summary>URP richtet XR normalerweise selbst ein. Fehlen dafuer die Ressourcen, holen wir es ohne Zusatz-Shader nach.</summary>
        private static void EnsureUrpXR()
        {
            var xs = typeof(UnityEngine.Experimental.Rendering.XRSystem);
            var alloc = xs.GetField("s_PassAllocator", BindingFlags.Static | BindingFlags.NonPublic);
            var ready = alloc != null && alloc.GetValue(null) != null;
            Plugin.Log.LogInfo($"URP-XR bereit: {ready}");
            if (ready) return;
            var create = typeof(UniversalRenderPipeline).Assembly.GetType("UnityEngine.Rendering.Universal.XRPassUniversal")
                ?.GetMethod("Create", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (create == null) { Plugin.Log.LogError("XRPassUniversal.Create fehlt"); return; }
            var init = xs.GetMethod("Initialize", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            init.Invoke(null, new object[] { System.Delegate.CreateDelegate(init.GetParameters()[0].ParameterType, create), null, null });
            Plugin.Log.LogWarning("URP-XR nachtraeglich eingerichtet (ohne Spiegelbild am Monitor)");
        }

        private static readonly FieldInfo OcclusionMat = typeof(UnityEngine.Experimental.Rendering.XRSystem).GetField("s_OcclusionMeshMaterial", BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>Linsenmasken aus: sparen nur etwas Leistung, koennen aber falsche Flaechen ins Bild zeichnen.</summary>
        private static void NoLensMasks()
        {
            if (OcclusionMat != null && OcclusionMat.GetValue(null) != null) OcclusionMat.SetValue(null, null);
        }

        private void Adopt()
        {
            EnsureUrpXR();
            Plugin.Log.LogInfo($"Sichtweite {Game.Camera.farClipPlane}, Himmel {Game.Camera.clearFlags}");
            var src = Game.Camera;
            Cam.CopyFrom(src);
            Cam.stereoTargetEye = StereoTargetEyeMask.Both;
            Cam.nearClipPlane = 0.05f;
            Cam.farClipPlane = src.farClipPlane * 1.6f; // die Dunstkuppel des Himmels darf nicht abgeschnitten werden
            Cam.targetTexture = null;
            Cam.tag = "MainCamera";
            var a = src.GetUniversalAdditionalCameraData();
            var b = Cam.GetUniversalAdditionalCameraData();
            b.renderType = CameraRenderType.Base;
            b.allowXRRendering = true;
            b.renderPostProcessing = Plugin.PostProcessing.Value;
            b.antialiasing = AntialiasingMode.None;
            b.renderShadows = a.renderShadows;
            b.requiresColorOption = a.requiresColorOption;
            b.requiresDepthOption = a.requiresDepthOption;
            b.volumeLayerMask = a.volumeLayerMask;
            b.volumeTrigger = Cam.transform;
            b.stopNaN = a.stopNaN;
            b.dithering = a.dithering;
            if (RendererIndex != null) RendererIndex.SetValue(b, RendererIndex.GetValue(a));
            Plugin.Log.LogInfo($"Spielkamera '{src.name}': FOV {src.fieldOfView}, Kameras im Stapel {a.cameraStack?.Count ?? 0}, AA {a.antialiasing}, Post {a.renderPostProcessing}");
            Plugin.Log.LogInfo($"URP: {(UniversalRenderPipeline.asset != null ? UniversalRenderPipeline.asset.name + " MSAA " + UniversalRenderPipeline.asset.msaaSampleCount + " Skalierung " + UniversalRenderPipeline.asset.renderScale : "?")}");
            typeof(UnityEngine.Experimental.Rendering.XRSystem).GetMethod("SetUseVisibilityMesh", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(null, new object[] { false });
            src.enabled = false;
            Cam.enabled = true;
            _menuPlaced = false;
        }

        public void Recenter()
        {
            if (!XRInput.TryHead(out var p, out var r)) return;
            var yaw = Playing || _menuPlaced ? _turn + _lastHeadYaw : _turn;
            _origin = p;
            _hasOrigin = true;
            _turn = yaw - Flat(r);
            if (!Playing) _menuPlaced = false;
        }

        private float _lastHeadYaw;

        /// <summary>Blickrichtung so drehen, dass der Kopf jetzt in diese Weltrichtung schaut.</summary>
        public void Face(float worldYaw)
        {
            if (!XRInput.TryHead(out var p, out var r)) { _turn = worldYaw; return; }
            _turn = worldYaw - Flat(r);
            _origin = p;
            _hasOrigin = true;
        }

        private static float Flat(Quaternion q)
        {
            var f = q * Vector3.forward;
            if (f.x * f.x + f.z * f.z < 0.01f) f = q * Vector3.up * -Mathf.Sign(f.y);
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        private void Turn()
        {
            if (!Playing || VRPad.MenuOpen || VRPad.Chord) return;
            var x = XRInput.Right.Stick.x;
            if (Mathf.Abs(XRInput.Right.Stick.y) > Mathf.Abs(x)) x = 0f;
            if (Plugin.SmoothTurn.Value)
            {
                if (Mathf.Abs(x) > 0.2f) _turn += x * Plugin.SmoothSpeed.Value * Time.unscaledDeltaTime;
                return;
            }
            if (!_snapLatch && Mathf.Abs(x) > 0.7f)
            {
                _snapLatch = true;
                _turn += Mathf.Sign(x) * Plugin.SnapAngle.Value;
            }
            else if (Mathf.Abs(x) < 0.35f) _snapLatch = false;
        }

        private void PlaceRig(Vector3 eye)
        {
            var rot = Quaternion.Euler(0f, _turn, 0f);
            Root.SetPositionAndRotation(eye - rot * _origin, rot);
        }

        private void PlaceHead()
        {
            if (!XRInput.TryHead(out var p, out var r)) return;
            _lastHeadYaw = Flat(r);
            Cam.transform.SetLocalPositionAndRotation(p, r);
            if (!_loggedHead)
            {
                _loggedHead = true;
                Plugin.Log.LogInfo($"Kopf wird verfolgt: {p}");
            }
        }

        /// <summary>Nach GameCamera.Update: Laufrichtung = Blickrichtung des Kopfes.</summary>
        internal void AfterGameUpdate(GameCamera g)
        {
            if (g != Game || TargetRef(g) == null || !XRInput.TryHead(out _, out var r)) return;
            if (g.Mode != ViewMode.FirstPerson) g.SetMode(ViewMode.FirstPerson);
            var f = Quaternion.Euler(0f, _turn, 0f) * r * Vector3.forward;
            YawRef(g) = Mathf.Repeat(_turn + Flat(r), 360f);
            PitchRef(g) = -Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        /// <summary>Nach GameCamera.LateUpdate, vor Haenden und Traglast: Spielkamera auf den Kopf setzen.</summary>
        internal void AfterGameLateUpdate(GameCamera g)
        {
            if (g != Game) return;
            var target = TargetRef(g);
            Playing = target != null;
            if (!_hasOrigin && XRInput.TryHead(out _, out _)) Face(g.transform.eulerAngles.y);

            if (Playing)
            {
                _menuPlaced = false;
                PlaceRig(new Vector3(target.position.x, EyeYRef(g), target.position.z));
                PlaceHead();
                g.transform.SetPositionAndRotation(Cam.transform.position, Cam.transform.rotation);
                PlaceCarryAnchor(g);
            }
            else if (!_menuPlaced)
            {
                // Hauptmenue: die kreisende Kamera wuerde in VR uebel machen, darum fester Standort.
                Face(g.transform.eulerAngles.y);
                PlaceRig(g.transform.position);
                _menuPlaced = _hasOrigin;
            }
            if (!Playing && _menuPlaced)
            {
                // Himmel und Dunst richten sich nach der Spielkamera, also muss sie auch im Menue bei uns bleiben.
                PlaceHead();
                g.transform.SetPositionAndRotation(Cam.transform.position, Cam.transform.rotation);
            }
            _wrotePos = g.transform.position;
            _wroteRot = g.transform.rotation;
        }

        /// <summary>Schale und Ziegel zeichnet das Spiel an einem Anker unter der Kamera. Den setzen wir an die rechte Hand, aufrecht.</summary>
        private void PlaceCarryAnchor(GameCamera g)
        {
            var anchor = g.ViewModelAnchor;
            if (anchor == null || anchor == g.transform) return;
            if (!_anchorKnown)
            {
                _anchorKnown = true;
                _anchorPos = anchor.localPosition;
                _anchorRot = anchor.localRotation;
            }
            var local = PlayerSetup.Local;
            var avatar = local != null ? local.Avatar : null;
            if (Plugin.CarryAtHand.Value && avatar != null && !avatar.IsMantling && avatar.HandPoser == null
                && HandPatch.Carry(avatar) > 0.01f && XRInput.TryHand(XRNode.RightHand, out var p, out var r))
            {
                var rot = Quaternion.Euler(0f, _turn + Flat(r), 0f);
                var grip = avatar.FirstPersonGripView + new Vector3(avatar.FirstPersonCarryWidth * 0.5f, 0f, 0f);
                anchor.SetPositionAndRotation(Root.TransformPoint(p) - rot * grip, rot);
            }
            else anchor.SetLocalPositionAndRotation(_anchorPos, _anchorRot);
        }

        private bool _anchorKnown;
        private Vector3 _anchorPos;
        private Quaternion _anchorRot;

        private void LateUpdate()
        {
            if (Game == null) { if (Cam.enabled) Cam.enabled = false; return; }
            if (Game.Camera.enabled) Game.Camera.enabled = false;
            if (!Cam.enabled) Cam.enabled = true;

            // Sonderszenen (Ohnmacht, Gravieren, Ende) setzen die Kamera nach uns selbst. Dann folgen wir ihrem Standort.
            var t = Game.transform;
            var moved = Playing && ((t.position - _wrotePos).sqrMagnitude > 1e-5f || Quaternion.Angle(t.rotation, _wroteRot) > 0.2f);
            if (moved != _scripted)
            {
                _scripted = moved;
                Plugin.Log.LogInfo(moved ? "Sonderkamera des Spiels aktiv" : "Sonderkamera beendet");
                if (moved) Face(t.eulerAngles.y);
            }
            if (_scripted) PlaceRig(t.position);
            PlaceHead();
        }

        [BeforeRenderOrder(100)]
        private void BeforeRender()
        {
            if (Game == null) return;
            PlaceHead();
            if (VRScreen.I != null) VRScreen.I.Place();
        }
    }
}
