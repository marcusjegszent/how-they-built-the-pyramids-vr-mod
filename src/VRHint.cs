using System;
using Pyramid.Localization;
using Pyramid.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;

namespace PyramidVR
{
    /// <summary>
    /// Zeigt an der rechten Hand, was B mit dem Hammer gerade bewirkt: abreissen, Bauplan weglegen oder warum es nicht geht.
    /// Der Hinweis des Spiels nennt dafuer eine Tastaturtaste oder ein kleines Symbol, das in VR leicht untergeht.
    /// Beim Halten vibriert der Controller.
    /// </summary>
    [DefaultExecutionOrder(30002)]
    internal sealed class VRHint : MonoBehaviour
    {
        private TextMeshPro _text;
        private bool _failed;
        private float _nextBuzz;

        private void LateUpdate()
        {
            if (_failed) return;
            try { Tick(); }
            catch (Exception e)
            {
                // Nur eine Hilfe: ohne Hinweis laeuft die Mod normal weiter.
                _failed = true;
                if (_text != null) _text.gameObject.SetActive(false);
                Plugin.Log.LogWarning($"Hinweis zum Abreissen abgeschaltet: {e}");
            }
        }

        private void Tick()
        {
            var tool = HammerTool.Local;
            var rig = VRRig.I;
            var on = tool != null && tool.Active && !tool.IsMoving && !VRPad.MenuOpen && rig != null && rig.Playing && !rig.Scripted;
            if (on && tool.DismantleProgress > 0f && Time.unscaledTime >= _nextBuzz)
            {
                _nextBuzz = Time.unscaledTime + 0.1f;
                InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0u, 0.25f + 0.5f * tool.DismantleProgress, 0.06f);
            }
            string label = null;
            var color = Go;
            if (on && Plugin.DemolishHint.Value && XRInput.TryHand(XRNode.RightHand, out _, out _)) label = Label(tool, out color);
            if (label == null)
            {
                if (_text != null && _text.gameObject.activeSelf) _text.gameObject.SetActive(false);
                return;
            }
            if (_text == null) Build();
            if (!_text.gameObject.activeSelf) _text.gameObject.SetActive(true);
            if (_text.text != label) _text.text = label;
            if (_text.color != color) _text.color = color;
            XRInput.TryHand(XRNode.RightHand, out var p, out _);
            var at = rig.Root.TransformPoint(p) + Vector3.up * 0.17f;
            var look = at - rig.Cam.transform.position;
            if (look.sqrMagnitude < 1e-4f) return;
            _text.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look));
        }

        private static readonly Color Go = new Color(1f, 0.85f, 0.35f), No = new Color(1f, 0.6f, 0.5f), Quiet = new Color(1f, 1f, 1f, 0.85f);

        /// <summary>Was bewirkt B gerade? Geht es nicht, steht der Grund dabei.</summary>
        private static string Label(HammerTool tool, out Color color)
        {
            var de = Loc.Code != null && Loc.Code.StartsWith("de", StringComparison.OrdinalIgnoreCase);
            var line = tool.DismantleLine;
            color = Go;
            if (tool.AimsAtGrid != DemolishOwner.None || line != null && line.Contains("Q]")) return de ? "B halten: abreißen" : "Hold B: demolish";
            color = No;
            if (!string.IsNullOrEmpty(line)) return de ? Loc.T(line) : line;
            if (VRAim.Aimed(out _, out var near) && !near) return de ? "Zum Abreißen näher herangehen" : "Move closer to demolish";
            color = Quiet;
            return tool.SelectedItem != null ? de ? "B: Bauplan weglegen" : "B: put blueprint away" : null;
        }

        private void Build()
        {
            var go = new GameObject("PyramidVR Hinweis");
            go.transform.SetParent(transform, false);
            _text = go.AddComponent<TextMeshPro>();
            _text.rectTransform.sizeDelta = new Vector2(0.42f, 0.2f);
            _text.alignment = TextAlignmentOptions.Bottom;
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.fontSize = 0.28f;
            _text.outlineWidth = 0.2f;
            _text.outlineColor = new Color32(30, 18, 8, 255);
            var mat = _text.fontMaterial;
            mat.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
            mat.renderQueue = 4602;
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Plugin.Log.LogInfo($"Hinweis zum Abreissen bereit (Schrift {(_text.font != null ? _text.font.name : "fehlt")}, Sprache {Loc.Code})");
        }
    }
}
