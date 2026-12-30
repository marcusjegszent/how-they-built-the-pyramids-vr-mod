using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PyramidVR
{
    [BepInPlugin(Guid, "How They Built the Pyramids VR Mod by VRgamingworld", Version)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "de.vrgamingworld.pyramidvr";
        public const string Version = "0.2.4";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> EnableVR, SmoothTurn, PostProcessing, HandsFollow, HandAim, CarryAtHand, Mascot, DemolishHint;
        internal static ConfigEntry<float> SnapAngle, SmoothSpeed, RenderScale, HudFov, HudDistance, HudScale;

        private void Awake()
        {
            Log = BepInEx.Logging.Logger.CreateLogSource("VRgamingworld");
            EnableVR = Config.Bind("VR", "EnableVR", true, "VR beim Start einschalten. false = Spiel startet normal am Monitor.");
            RenderScale = Config.Bind("VR", "RenderScale", 1.0f, new ConfigDescription("Aufloesung im Headset (1.0 = Vorgabe der Laufzeit).", new AcceptableValueRange<float>(0.5f, 2f)));
            PostProcessing = Config.Bind("VR", "PostProcessing", false, "Nachbearbeitung (Bloom, Farben). F9 schaltet im Spiel um.");
            SmoothTurn = Config.Bind("Steuerung", "SmoothTurn", false, "true = weiches Drehen, false = Drehen in Schritten.");
            SnapAngle = Config.Bind("Steuerung", "SnapAngle", 30f, "Grad pro Drehschritt.");
            SmoothSpeed = Config.Bind("Steuerung", "SmoothTurnSpeed", 120f, "Grad pro Sekunde beim weichen Drehen.");
            HandsFollow = Config.Bind("Steuerung", "HandsFollowControllers", true, "Leere Haende folgen den Controllern.");
            HandAim = Config.Bind("Steuerung", "AimWithHand", true, "Mit der rechten Hand zielen. false = mit dem Kopf. F7 schaltet im Spiel um.");
            CarryAtHand = Config.Bind("Steuerung", "CarryAtHand", true, "Schale und Ziegel haengen an der rechten Hand statt fest im Blick.");
            Mascot = Config.Bind("Anzeige", "Mascot", true, "T3nT4ra, das Maskottchen von VRgamingworld, im Hauptmenue zeigen.");
            DemolishHint = Config.Bind("Anzeige", "DemolishHint", true, "Mit dem Hammer an der Hand anzeigen, dass B halten ein Bauteil abreisst.");
            HudScale = Config.Bind("Anzeige", "HudScale", 1.1f, new ConfigDescription("Mindestgroesse von Schrift und Symbolen in VR.", new AcceptableValueRange<float>(0.5f, 2f)));
            HudFov = Config.Bind("Anzeige", "HudFov", 52f, new ConfigDescription("Groesse der Anzeige in Grad (senkrecht).", new AcceptableValueRange<float>(30f, 90f)));
            HudDistance = Config.Bind("Anzeige", "HudDistance", 2f, new ConfigDescription("Abstand der Anzeige in Metern.", new AcceptableValueRange<float>(0.7f, 6f)));

            if (!EnableVR.Value || Environment.GetCommandLineArgs().Contains("--no-vr", StringComparer.OrdinalIgnoreCase))
            {
                Log.LogInfo("VR ist ausgeschaltet, das Spiel laeuft normal.");
                return;
            }

            try
            {
                if (!OpenXRBootstrap.Start())
                {
                    Log.LogError("VR konnte nicht starten. Laeuft Virtual Desktop / SteamVR und ist das Headset verbunden? Das Spiel laeuft normal weiter.");
                    return;
                }

                new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
                var go = new GameObject("PyramidVR") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                go.AddComponent<VRRig>();
                go.AddComponent<VRPad>();
                go.AddComponent<VRAim>();
                go.AddComponent<VRScreen>();
                go.AddComponent<VRPointer>();
                go.AddComponent<VRMascot>();
                go.AddComponent<VRHint>();
                Log.LogInfo($"How They Built the Pyramids VR Mod {Version} by Marcus Jegszent, VRgamingworld (vrgamingworld.de) gestartet, Spielversion {Application.version}, Unity {Application.unityVersion}");
            }
            catch (Exception e)
            {
                Log.LogError($"VR-Start abgebrochen: {e}");
            }
        }
    }
}
