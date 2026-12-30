using HarmonyLib;
using Pyramid.Player;
using Pyramid.World;
using UnityEngine;
using UnityEngine.XR;

namespace PyramidVR
{
    /// <summary>
    /// Zielen mit der rechten Hand. Das Spiel liest beim Zielen ueberall das Transform seiner Kamera, und zwar in Update.
    /// Darum liegt die Spielkamera waehrend Update auf der Hand. In LateUpdate setzt VRRig sie wieder auf den Kopf,
    /// bevor Haende, Anzeige und Bild entstehen. Gepustet wird weiter mit dem Kopf.
    /// </summary>
    [DefaultExecutionOrder(-29990)]
    internal sealed class VRAim : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static LayerMask Mask { get; private set; } = Physics.DefaultRaycastLayers;

        private static readonly AccessTools.FieldRef<PlayerActions, bool> HasSecondary = AccessTools.FieldRefAccess<PlayerActions, bool>("_hasSecondary");
        private static readonly AccessTools.FieldRef<PlayerActions, bool> BeltPut = AccessTools.FieldRefAccess<PlayerActions, bool>("_beltPut");
        private static Quaternion _smooth = Quaternion.identity;
        private PlayerActions _actions;
        private bool _ltWas, _blow;
        private float _pullSince = -1f;

        public static bool HandRay(out Ray ray)
        {
            ray = default;
            var rig = VRRig.I;
            if (rig == null || !XRInput.TryHand(XRNode.RightHand, out var p, out _)) return false;
            ray = new Ray(rig.Root.TransformPoint(p), rig.Root.rotation * _smooth * Vector3.forward);
            return true;
        }

        /// <summary>Zeigt die Hand auf ein aufgestelltes Bauteil? near = nah genug zum Abreissen (Regel des Spiels: Greifweite).</summary>
        public static bool Aimed(out Placeable part, out bool near)
        {
            part = null;
            near = false;
            var local = PlayerSetup.Local;
            if (local == null || !HandRay(out var ray) || !Physics.Raycast(ray, out var hit, 12f, -5 & ~(1 << local.gameObject.layer), QueryTriggerInteraction.Ignore)) return false;
            part = hit.collider.GetComponentInParent<Placeable>();
            if (part == null || !part.IsSpawned || part.IsHeld || part.State.Valid == 0) { part = null; return false; }
            var actions = local.GetComponent<PlayerActions>();
            near = actions != null && actions.Tuning != null && part.InReachOf(local.transform.position, actions.Tuning.interactRadius, 0.25f);
            return true;
        }

        private void Update()
        {
            Active = false;
            XRInput.Poll();
            var rig = VRRig.I;
            var local = PlayerSetup.Local;
            if (rig == null || rig.Game == null || local == null) return;
            if (_actions == null)
            {
                _actions = local.GetComponent<PlayerActions>();
                Mask = local.Motor.GroundMask & ~(1 << local.gameObject.layer);
                Plugin.Log.LogInfo($"Zielebenen {(int)Mask}");
            }
            if (!XRInput.TryHand(XRNode.RightHand, out var p, out var r)) return;
            // Kurz nach dem Anziehen des Triggers und beim Abreissen (B halten) ruhiger zielen, damit das Ziel nicht wegrutscht.
            if (XRInput.Right.Pull < 0.1f) _pullSince = -1f;
            else if (_pullSince < 0f) _pullSince = Time.unscaledTime;
            var hammer = HammerTool.Local;
            var calm = _pullSince >= 0f && Time.unscaledTime - _pullSince < 0.2f || XRInput.Right.B && hammer != null && hammer.Active;
            _smooth = Quaternion.Slerp(_smooth, r, 1f - Mathf.Exp((calm ? -6f : -30f) * Time.unscaledDeltaTime));

            var lt = XRInput.Left.Trigger;
            if (lt && !_ltWas) _blow = _actions != null && !HasSecondary(_actions) && !BeltPut(_actions);
            if (!lt) _blow = false;
            _ltWas = lt;

            if (!Plugin.HandAim.Value || _blow || !rig.Playing || rig.Scripted || VRPad.MenuOpen || !rig.Game.isActiveAndEnabled) return;
            if (_actions == null || _actions.Mode != null) return;
            Active = true;
            rig.Game.transform.SetPositionAndRotation(rig.Root.TransformPoint(p), rig.Root.rotation * _smooth);
        }
    }
}
