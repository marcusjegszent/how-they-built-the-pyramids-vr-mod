using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PyramidVR
{
    /// <summary>
    /// Alle flachen Anzeigen und Menues landen auf 1 schwebenden Bildschirm. Die UI-Kamera ist so
    /// aufgestellt, dass Weltkoordinaten der Canvas = Bildschirmpixel sind. Dadurch stimmen die
    /// Umrechnungen des Spiels (Hinweise ueber Gegenstaenden) ohne weitere Eingriffe.
    /// </summary>
    [DefaultExecutionOrder(30001)]
    internal sealed class VRScreen : MonoBehaviour
    {
        public static VRScreen I { get; private set; }
        private const float PlaneZ = 5000f;
        private Camera _ui;
        private RenderTexture _rt;
        private Transform _quad;
        private Material _mat;
        private float _nextScan, _menuYaw;
        private bool _menuWas;
        private Vector3 _menuPos;
        private readonly HashSet<Canvas> _logged = new HashSet<Canvas>();

        private void Awake()
        {
            I = this;
            var go = new GameObject("PyramidVR UI Camera");
            go.transform.SetParent(transform, false);
            _ui = go.AddComponent<Camera>();
            _ui.orthographic = true;
            _ui.nearClipPlane = 1f;
            _ui.farClipPlane = 200f;
            _ui.clearFlags = CameraClearFlags.SolidColor;
            _ui.backgroundColor = Color.clear;
            _ui.depth = -50f;
            _ui.allowHDR = false;
            _ui.allowMSAA = false;
            _ui.stereoTargetEye = StereoTargetEyeMask.None;
            var d = _ui.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = false;
            d.renderShadows = false;
            d.allowXRRendering = false;
            d.requiresColorOption = CameraOverrideOption.Off;
            d.requiresDepthOption = CameraOverrideOption.Off;

            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "PyramidVR Screen";
            Destroy(q.GetComponent<Collider>());
            _quad = q.transform;
            _quad.SetParent(transform, false);
            var shader = Shader.Find("UI/Default");
            if (shader == null) shader = Canvas.GetDefaultCanvasMaterial().shader;
            _mat = new Material(shader) { renderQueue = 4500 };
            _mat.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            q.layer = 0;
            var mesh = q.GetComponent<MeshFilter>().mesh;
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        }

        public Material Overlay(Color color, int queue)
        {
            var m = new Material(_mat) { renderQueue = queue, color = color, mainTexture = Texture2D.whiteTexture };
            return m;
        }

        /// <summary>Wo trifft der Strahl den VR-Bildschirm? Liefert Bildschirmpixel.</summary>
        public bool Hit(Ray ray, out Vector3 world, out Vector2 pixel)
        {
            world = default;
            pixel = default;
            if (_rt == null) return false;
            var plane = new Plane(_quad.forward, _quad.position);
            if (!plane.Raycast(ray, out var d)) return false;
            world = ray.GetPoint(d);
            var l = _quad.InverseTransformPoint(world);
            if (Mathf.Abs(l.x) > 0.5f || Mathf.Abs(l.y) > 0.5f) return false;
            pixel = new Vector2((l.x + 0.5f) * _rt.width, (l.y + 0.5f) * _rt.height);
            return true;
        }

        /// <summary>Wo im Raum liegt dieser Bildschirmpixel?</summary>
        public Vector3 World(Vector2 pixel) => _quad.TransformPoint(new Vector3(pixel.x / _rt.width - 0.5f, pixel.y / _rt.height - 0.5f, 0f));

        public float PixelsPerDegree => _rt != null ? _rt.height / Plugin.HudFov.Value : 20f;

        private void Resize()
        {
            int w = Mathf.Max(320, Screen.width), h = Mathf.Max(200, Screen.height);
            if (_rt != null && _rt.width == w && _rt.height == h) return;
            if (_rt != null) { _ui.targetTexture = null; _rt.Release(); Destroy(_rt); }
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "PyramidVR UI", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            _rt.Create();
            _ui.targetTexture = _rt;
            _ui.orthographicSize = h * 0.5f;
            _ui.transform.SetPositionAndRotation(new Vector3(w * 0.5f, h * 0.5f, PlaneZ - 100f), Quaternion.identity);
            _mat.mainTexture = _rt;
            Plugin.Log.LogInfo($"Anzeige {w}x{h}");
        }

        private void Update()
        {
            Resize();
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + 0.3f;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode == RenderMode.WorldSpace || c.worldCamera == _ui && c.renderMode == RenderMode.ScreenSpaceCamera) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = _ui;
                c.planeDistance = 100f;
                if (_logged.Add(c)) Plugin.Log.LogInfo($"Canvas '{c.name}' auf den VR-Bildschirm gelegt (Ebene {c.gameObject.layer}, Reihenfolge {c.sortingOrder})");
            }
        }

        private void LateUpdate()
        {
            // Gleicher Bildwinkel wie der VR-Bildschirm, damit Hinweise ueber dem richtigen Gegenstand stehen.
            var g = VRRig.I != null ? VRRig.I.Game : null;
            if (g != null) g.Camera.fieldOfView = Plugin.HudFov.Value;
            Place();
        }

        public void Place()
        {
            PlaceScreen();
            if (_mascot == null) _mascot = GetComponent<VRMascot>();
            if (_mascot != null) _mascot.Place(_quad);
        }

        private VRMascot _mascot;

        private void PlaceScreen()
        {
            var rig = VRRig.I;
            if (rig == null || rig.Game == null || _rt == null) return;
            var head = rig.Cam.transform;
            var dist = Plugin.HudDistance.Value;
            var h = 2f * dist * Mathf.Tan(Plugin.HudFov.Value * 0.5f * Mathf.Deg2Rad);
            _quad.localScale = new Vector3(h * _rt.width / _rt.height, h, 1f);

            if (!VRPad.MenuOpen)
            {
                _menuWas = false;
                _quad.SetPositionAndRotation(head.position + head.forward * dist, head.rotation);
                return;
            }
            // Offene Menues bleiben im Raum stehen und kommen erst nach, wenn man sich wegdreht.
            var yaw = head.eulerAngles.y;
            if (!_menuWas || Mathf.Abs(Mathf.DeltaAngle(yaw, _menuYaw)) > 80f || (head.position - _menuPos).sqrMagnitude > 1f)
            {
                _menuWas = true;
                _menuYaw = yaw;
                _menuPos = head.position;
            }
            var rot = Quaternion.Euler(0f, _menuYaw, 0f);
            _quad.SetPositionAndRotation(_menuPos + rot * Vector3.forward * dist, rot);
        }
    }
}
