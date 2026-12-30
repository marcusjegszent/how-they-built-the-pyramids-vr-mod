using System.Text.RegularExpressions;
using HarmonyLib;
using Pyramid.CameraRig;
using Pyramid.Player;
using Pyramid.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

namespace PyramidVR
{
    [HarmonyPatch(typeof(GameCamera))]
    internal static class GameCameraPatches
    {
        [HarmonyPostfix, HarmonyPatch("Update")]
        private static void Update(GameCamera __instance) { if (VRRig.I != null) VRRig.I.AfterGameUpdate(__instance); }

        [HarmonyPostfix, HarmonyPatch("LateUpdate")]
        private static void LateUpdate(GameCamera __instance) { if (VRRig.I != null) VRRig.I.AfterGameLateUpdate(__instance); }

        [HarmonyPostfix, HarmonyPatch(nameof(GameCamera.SetTarget))]
        private static void SetTarget(GameCamera __instance, Transform target, float yaw)
        {
            if (VRRig.I != null && target != null && __instance == VRRig.I.Game) VRRig.I.Face(yaw);
        }

        [HarmonyPostfix, HarmonyPatch(nameof(GameCamera.LookAt))]
        private static void LookAt(GameCamera __instance)
        {
            if (VRRig.I != null && __instance == VRRig.I.Game) VRRig.I.Face(__instance.Yaw);
        }
    }

    /// <summary>Leere Haende folgen den Controllern. Traegt man etwas oder spielt das Spiel eine Handbewegung ab, bleibt dessen Pose.</summary>
    [HarmonyPatch(typeof(PlayerAvatar), "LateUpdate")]
    internal static class HandPatch
    {
        internal static readonly AccessTools.FieldRef<PlayerAvatar, float> Carry = AccessTools.FieldRefAccess<PlayerAvatar, float>("_carryBlend");
        private static readonly AccessTools.FieldRef<PlayerAvatar, float> Targets = AccessTools.FieldRefAccess<PlayerAvatar, float>("_handTargetBlend");
        private static readonly AccessTools.FieldRef<PlayerAvatar, float> Mantle = AccessTools.FieldRefAccess<PlayerAvatar, float>("_mantleHands");
        private static readonly AccessTools.FieldRef<PlayerAvatar, float> Raise = AccessTools.FieldRefAccess<PlayerAvatar, float>("_rightBlend");

        private static void Postfix(PlayerAvatar __instance)
        {
            var rig = VRRig.I;
            if (rig == null || !Plugin.HandsFollow.Value || !__instance.IsFirstPerson) return;
            if (PlayerSetup.Local == null || PlayerSetup.Local.Avatar != __instance) return;
            if (__instance.HandPoser != null || Carry(__instance) > 0f || Targets(__instance) > 0f || Mantle(__instance) > 0f) return;
            Put(rig.Root, __instance.HandLeft, XRNode.LeftHand);
            if (Raise(__instance) <= 0f) Put(rig.Root, __instance.HandRight, XRNode.RightHand);
        }

        private static void Put(Transform root, Transform hand, XRNode node)
        {
            if (hand != null && XRInput.TryHand(node, out var p, out var r))
                hand.SetPositionAndRotation(root.TransformPoint(p), root.rotation * r);
        }
    }

    /// <summary>Beim Zielen mit der Hand gibt es Laser und Punkt, das Fadenkreuz in der Blickmitte wuerde nur verwirren.</summary>
    [HarmonyPatch(typeof(Crosshair), "Update")]
    internal static class CrosshairPatch
    {
        private static bool Prefix(CanvasGroup ___group)
        {
            if (!VRAim.Active || ___group == null) return true;
            ___group.alpha = 0f;
            return false;
        }
    }

    /// <summary>Schrift und Symbole in VR groesser, ohne die gespeicherte Einstellung des Spiels anzufassen.</summary>
    [HarmonyPatch(typeof(UiScale), "Apply")]
    internal static class UiScalePatch
    {
        private static void Postfix(CanvasScaler[] ___scalers, Vector2 ___referenceResolution, float ____applied)
        {
            var scale = Mathf.Max(____applied, Plugin.HudScale.Value);
            foreach (var c in ___scalers) if (c != null) c.referenceResolution = ___referenceResolution / scale;
        }
    }

    /// <summary>Im Spiel gelten nur die Controller. Sonst schaltet eine wackelnde Maus am PC die Hinweise auf Tastaturtasten um.</summary>
    [HarmonyPatch(typeof(InputDeviceWatch), "KeyboardMouseUsed")]
    internal static class DeviceWatchPatch
    {
        private static bool Prefix(ref bool __result)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (!VRPad.InGame || kb != null && kb.anyKey.wasPressedThisFrame) return true;
            __result = false;
            return false;
        }
    }

    /// <summary>
    /// Im Menue ist der Laser die Maus. Nur B und die Menuetaste gelten dort als Controller,
    /// sonst wechselt das Spiel mitten im Klick zwischen Maus und Gamepad.
    /// </summary>
    [HarmonyPatch(typeof(InputDeviceWatch), "PadUsed")]
    internal static class PadUsedPatch
    {
        private static bool Prefix(UnityEngine.InputSystem.Gamepad g, ref bool __result)
        {
            if (!VRPad.LaserMenu) return true;
            __result = g.buttonEast.wasPressedThisFrame || g.startButton.wasPressedThisFrame;
            return false;
        }
    }

    /// <summary>
    /// Die Hammerleiste nennt manche Tasten nur fett ("Q halten zum Abreissen"). Die erkennt das Spiel nicht als Taste
    /// und zeigt sie auch mit Controller als Tastaturbuchstaben. Hier werden daraus Controller-Symbole.
    /// </summary>
    [HarmonyPatch(typeof(KeyGlyphs), nameof(KeyGlyphs.Translate))]
    internal static class BoldKeyPatch
    {
        private static readonly Regex BoldKey = new Regex("<b>([A-Z]|MMB)</b>", RegexOptions.Compiled);

        private static void Postfix(ref string __result, InputFamily family)
        {
            if (family == InputFamily.KeyboardMouse || string.IsNullOrEmpty(__result) || __result.IndexOf("<b>", System.StringComparison.Ordinal) < 0) return;
            __result = BoldKey.Replace(__result, m =>
            {
                var name = KeyGlyphs.SpriteName(family, KeyGlyphs.PadIdOfKey(m.Groups[1].Value));
                return name == null ? m.Value : KeyGlyphs.SpriteTag(name);
            });
        }
    }
}
