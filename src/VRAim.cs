using HarmonyLib;
using Pyramid.Player;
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

        public static bool HandRay(out Ray ray)
        {
            ray = default;
            var rig = VRRig.I;
            if (rig == null || !XRInput.TryHand(XRNode.RightHand, out var p, out _)) return false;
            ray = new Ray(rig.Root.TransformPoint(p), rig.Root.rotation * _smooth * Vector3.forward);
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
            _smooth = Quaternion.Slerp(_smooth, r, 1f - Mathf.Exp(-30f * Time.unscaledDeltaTime));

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
