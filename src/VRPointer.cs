using System.Collections.Generic;
using Pyramid.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR;

namespace PyramidVR
{
    /// <summary>Laser an der rechten Hand. In Menues ist er eine Maus: Trigger oder A klickt, der rechte Stick scrollt.</summary>
    [DefaultExecutionOrder(-29999)]
    internal sealed class VRPointer : MonoBehaviour
    {
        private Mouse _mouse;
        private LineRenderer _line;
        private Transform _dot;
        private Vector2 _last;
        private bool _down, _active;
        private int _logged;
        private readonly ClickSteady _steady = new ClickSteady();
        private float _drag;
        private readonly List<UnityEngine.InputSystem.InputDevice> _muted = new List<UnityEngine.InputSystem.InputDevice>();
        private Vector2 _pressAt;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();

        private void Start()
        {
            _line = new GameObject("PyramidVR Laser").AddComponent<LineRenderer>();
            _line.transform.SetParent(transform, false);
            _line.useWorldSpace = true;
            _line.positionCount = 2;
            _line.startWidth = 0.005f;
            _line.endWidth = 0.003f;
            _line.shadowCastingMode = ShadowCastingMode.Off;
            _line.sharedMaterial = VRScreen.I.Overlay(new Color(1f, 0.8f, 0.25f, 0.9f), 4600);
            _line.enabled = false;

            var d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            d.name = "PyramidVR Laserpunkt";
            Destroy(d.GetComponent<Collider>());
            _dot = d.transform;
            _dot.SetParent(transform, false);
            _dot.localScale = Vector3.one * 0.02f;
            var mr = d.GetComponent<MeshRenderer>();
            mr.sharedMaterial = VRScreen.I.Overlay(new Color(1f, 0.95f, 0.7f, 1f), 4601);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var mesh = d.GetComponent<MeshFilter>().mesh;
            var c = new Color[mesh.vertexCount];
            for (var i = 0; i < c.Length; i++) c[i] = Color.white;
            mesh.colors = c;
            d.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_mouse != null) InputSystem.RemoveDevice(_mouse);
        }

        private static bool Ray(out Ray ray)
        {
            ray = default;
            var rig = VRRig.I;
            if (rig == null || !XRInput.TryHand(XRNode.RightHand, out var p, out var r)) return false;
            ray = new Ray(rig.Root.TransformPoint(p), rig.Root.rotation * r * Vector3.forward);
            return true;
        }

        private void Update()
        {
            XRInput.Poll();
            var pixel = _last;
            _active = VRPad.MenuOpen && Ray(out var ray) && VRScreen.I.Hit(ray, out _, out pixel);
            var press = _active && (XRInput.Right.Trigger || XRInput.Right.A);
            Mute(_active || _down);
            if (!_active && !_down) { _steady.Reset(); return; }
            if (_active)
            {
                var degree = VRScreen.I.PixelsPerDegree;
                if (press && !_down) _drag = DragRoom(_last, degree);
                pixel = _steady.Step(pixel, XRInput.Right.Pull, press, 0.8f * degree, _drag, Time.unscaledDeltaTime);
            }
            else
            {
                pixel = _last; // Laser neben dem Menue: dort loslassen, wo er zuletzt war
                _steady.Reset();
            }

            if (_mouse == null)
            {
                _mouse = InputSystem.AddDevice<Mouse>("PyramidVR Laser");
                Plugin.Log.LogInfo($"Laser ist als Maus angemeldet, Wischschwelle {(EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 0)} Pixel, {VRScreen.I.PixelsPerDegree:0} Pixel pro Grad");
            }
            var scroll = _active && Mathf.Abs(XRInput.Right.Stick.y) > 0.25f ? XRInput.Right.Stick.y * 400f * Time.unscaledDeltaTime : 0f;
            var state = new MouseState { position = pixel, delta = pixel - _last, scroll = new Vector2(0f, scroll) }
                .WithButton(MouseButton.Left, press);
            InputSystem.QueueStateEvent(_mouse, state);
            if (press && !_down) { _pressAt = pixel; LogClick(pixel); }
            if (!press && _down && _logged <= 120 && (pixel - _pressAt).sqrMagnitude > 1f) Plugin.Log.LogInfo($"  losgelassen bei {pixel}, {(pixel - _pressAt).magnitude:0} Pixel daneben");
            if (_steady.Tap) ClickCard(pixel);
            _down = press;
            _last = pixel;
        }

        /// <summary>
        /// Solange der Laser auf das Menue zeigt, schweigt die echte Maus. Beim Oeffnen eines Menues setzt das Spiel ihren
        /// Zeiger um. Diese Bewegung kaeme sonst dem Laser in die Quere und verschluckt den ersten Klick.
        /// </summary>
        private void Mute(bool on)
        {
            if (on)
            {
                if (_muted.Count > 0) return;
                foreach (var d in InputSystem.devices)
                    if (d is Mouse && d != _mouse && d.enabled) _muted.Add(d);
                foreach (var d in _muted) InputSystem.DisableDevice(d);
                return;
            }
            foreach (var d in _muted) if (d.added) InputSystem.EnableDevice(d);
            _muted.Clear();
        }

        private void OnDisable() => Mute(false);

        private bool Raycast(Vector2 pixel)
        {
            _hits.Clear();
            var es = EventSystem.current;
            if (es == null) return false;
            es.RaycastAll(new PointerEventData(es) { position = pixel }, _hits);
            return _hits.Count > 0;
        }

        /// <summary>Wie weit darf die Hand beim Klicken wandern? Regler sollen sofort folgen, Knoepfe und Listen nicht.</summary>
        private float DragRoom(Vector2 pixel, float degree)
        {
            if (!Raycast(pixel)) return 2.5f * degree;
            var handler = ExecuteEvents.GetEventHandler<IDragHandler>(_hits[0].gameObject);
            return handler == null || handler.GetComponent<ScrollRect>() != null ? 2.5f * degree : 0f;
        }

        /// <summary>Bauplaene: Die ganze Karte ist anklickbar, nicht nur der schmale Knopf darunter.</summary>
        private void ClickCard(Vector2 pixel)
        {
            if (!Raycast(pixel)) return;
            var hit = _hits[0].gameObject;
            if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) != null) return;
            var card = hit.GetComponentInParent<BlueprintCard>();
            if (card == null || card.IsLocked || card.Button == null || !card.Button.IsActive() || !card.Button.IsInteractable()) return;
            Plugin.Log.LogInfo($"Bauplan ueber die Karte gewaehlt: {(card.Item != null ? card.Item.name : "?")}");
            card.Button.onClick.Invoke();
        }

        private void LogClick(Vector2 pixel)
        {
            if (_logged++ > 120) return;
            Raycast(pixel);
            Plugin.Log.LogInfo($"Klick {pixel}: {(_hits.Count > 0 ? _hits[0].gameObject.transform.root.name + "/" + _hits[0].gameObject.name : "nichts getroffen")}, Fokus {Application.isFocused}, Mauszeiger {Cursor.lockState}");
        }

        private void LateUpdate()
        {
            Ray ray;
            var menu = VRPad.MenuOpen && Ray(out ray);
            if (menu)
            {
                Ray(out ray);
                var hit = VRScreen.I.Hit(ray, out _, out _);
                Draw(ray.origin, hit ? VRScreen.I.World(_last) : ray.GetPoint(3f), hit, 0.9f, 0.02f);
                return;
            }
            if (VRAim.Active && VRAim.HandRay(out ray))
            {
                // Im Spiel: feiner Strahl und Punkt dort, wo das Spiel zielt.
                var hit = Physics.Raycast(ray, out var h, 12f, VRAim.Mask, QueryTriggerInteraction.Ignore);
                Draw(ray.origin, hit ? h.point : ray.GetPoint(3f), hit, 0.35f, hit ? 0.008f + 0.007f * h.distance : 0f);
                return;
            }
            _line.enabled = false;
            if (_dot.gameObject.activeSelf) _dot.gameObject.SetActive(false);
        }

        private void Draw(Vector3 from, Vector3 to, bool dot, float alpha, float size)
        {
            _line.enabled = true;
            _line.SetPosition(0, from);
            _line.SetPosition(1, to);
            _line.startColor = new Color(1f, 1f, 1f, alpha);
            _line.endColor = new Color(1f, 1f, 1f, alpha * 0.6f);
            if (_dot.gameObject.activeSelf != dot) _dot.gameObject.SetActive(dot);
            if (!dot) return;
            _dot.position = to;
            _dot.localScale = Vector3.one * size;
        }
    }
}
