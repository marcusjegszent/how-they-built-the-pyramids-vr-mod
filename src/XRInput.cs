using UnityEngine;
using UnityEngine.XR;

namespace PyramidVR
{
    internal struct Hand
    {
        public bool Tracked, StickClick, A, B, Grip, Trigger, Menu;
        public Vector2 Stick;
        /// <summary>Wie weit der Trigger gezogen ist, 0 bis 1.</summary>
        public float Pull;
    }

    /// <summary>Kopf und Controller direkt aus Unitys XR-Schnittstelle, 1-mal pro Frame.</summary>
    internal static class XRInput
    {
        public static Hand Left, Right;
        private static int _frame = -1;
        private static readonly InputFeatureUsage<Vector3> PointerPos = new InputFeatureUsage<Vector3>("PointerPosition");
        private static readonly InputFeatureUsage<Quaternion> PointerRot = new InputFeatureUsage<Quaternion>("PointerRotation");

        public static void Poll()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            Left = Read(XRNode.LeftHand, Left.Trigger);
            Right = Read(XRNode.RightHand, Right.Trigger);
        }

        private static Hand Read(XRNode node, bool was)
        {
            var d = InputDevices.GetDeviceAtXRNode(node);
            var h = new Hand { Tracked = d.isValid };
            if (!d.isValid) return h;
            d.TryGetFeatureValue(CommonUsages.primary2DAxis, out h.Stick);
            d.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out h.StickClick);
            d.TryGetFeatureValue(CommonUsages.primaryButton, out h.A);
            d.TryGetFeatureValue(CommonUsages.secondaryButton, out h.B);
            d.TryGetFeatureValue(CommonUsages.gripButton, out h.Grip);
            d.TryGetFeatureValue(CommonUsages.triggerButton, out h.Trigger);
            d.TryGetFeatureValue(CommonUsages.menuButton, out h.Menu);
            // Zusaetzlich der Analogwert, falls die Laufzeit den Knopfzustand nicht meldet.
            // Losgelassen gilt er erst unter 0.3, damit ein halb gezogener Trigger nicht flackert.
            if (d.TryGetFeatureValue(CommonUsages.trigger, out var t) && t > (was ? 0.3f : 0.45f)) h.Trigger = true;
            h.Pull = h.Trigger ? 1f : t;
            if (d.TryGetFeatureValue(CommonUsages.grip, out var g) && g > 0.6f) h.Grip = true;
            return h;
        }

        public static bool TryHead(out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;
            var d = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (!d.isValid) d = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return d.isValid
                && d.TryGetFeatureValue(CommonUsages.centerEyePosition, out pos)
                && d.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rot)
                && pos != Vector3.zero // vor dem Aufsetzen meldet die Laufzeit nur Nullen
                && rot.x * rot.x + rot.y * rot.y + rot.z * rot.z + rot.w * rot.w > 0.5f;
        }

        public static bool TryHand(XRNode node, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;
            var d = InputDevices.GetDeviceAtXRNode(node);
            if (!d.isValid || !d.TryGetFeatureValue(CommonUsages.devicePosition, out pos)) return false;
            if (d.TryGetFeatureValue(PointerRot, out rot)) return true;
            if (!d.TryGetFeatureValue(CommonUsages.deviceRotation, out rot)) return false;
            rot *= Quaternion.Euler(35f, 0f, 0f);
            return true;
        }
    }
}
