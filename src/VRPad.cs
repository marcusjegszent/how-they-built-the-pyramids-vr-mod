using Pyramid.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PyramidVR
{
    /// <summary>
    /// Meldet die Quest-Controller als Gamepad an. Das Spiel kann alles per Gamepad, auch die Menues.
    /// Rechter Trigger = Hauptaktion, linker Trigger = Trocknen, A = Springen, B = Ablegen/Zurueck,
    /// X = Benutzen, Y = Hammer, rechter Griff = Greifen, mit Hammer oder Bauteil Drehen, linker Griff = Werfen,
    /// rechter Stick hoch = Upgrade, runter = Reichweiten, Klick = naechstes Werkzeug,
    /// linker Griff + rechter Stick hoch/runter = Mausrad.
    /// </summary>
    [DefaultExecutionOrder(-30000)]
    internal sealed class VRPad : MonoBehaviour
    {
        public static bool MenuOpen { get; private set; }
        public static bool Chord { get; private set; }
        private Gamepad _pad;
        private bool _swallow, _rt, _lt, _rg, _grabWas;
        private static readonly HarmonyLib.AccessTools.FieldRef<PlayerActions, bool> NeedsPot = HarmonyLib.AccessTools.FieldRefAccess<PlayerActions, bool>("_pitNeedsPot");
        private int _logged;
        private static readonly HarmonyLib.AccessTools.FieldRef<PlayerActions, ActionKind> Kind = HarmonyLib.AccessTools.FieldRefAccess<PlayerActions, ActionKind>("_kind");
        private static readonly HarmonyLib.AccessTools.FieldRef<PlayerActions, string> Prompt = HarmonyLib.AccessTools.FieldRefAccess<PlayerActions, string>("_prompt");
        private PlayerActions _actions;

        /// <summary>Protokoll fuer die Fehlersuche: Was war gewaehlt und anvisiert, als eine Taste kam?</summary>
        private void LogPresses(ToolBelt belt, bool rt, bool lt, bool rg)
        {
            var what = rt && !_rt ? "Trigger rechts" : lt && !_lt ? "Trigger links" : rg && !_rg ? "Griff rechts" : null;
            _rt = rt; _lt = lt; _rg = rg;
            if (what == null || _logged++ > 300) return;
            if (_actions == null && PlayerSetup.Local != null) _actions = PlayerSetup.Local.GetComponent<PlayerActions>();
            if (_actions == null) return;
            Plugin.Log.LogInfo($"{what}: Werkzeug {(belt != null ? belt.Selected.ToString() : "?")}, Haende {(belt != null && belt.Carry != null ? belt.Carry.Hands.ToString() : "?")}, Ziel {Kind(_actions)}, Hinweis '{Prompt(_actions)?.Replace('\n', ' ')}'");
        }

        private void OnDestroy()
        {
            if (_pad != null) InputSystem.RemoveDevice(_pad);
        }

        private void Update()
        {
            XRInput.Poll();
            var l = XRInput.Left;
            var r = XRInput.Right;
            var local = PlayerSetup.Local;
            var ctx = local != null ? local.Context : null;
            MenuOpen = ctx == null || ctx.Cursor == null || !ctx.Cursor.GameplayInputEnabled;
            Chord = l.Grip && !MenuOpen;
            if (!l.Tracked && !r.Tracked) return;
            if (_pad == null)
            {
                _pad = InputSystem.AddDevice<Gamepad>("PyramidVR Controller");
                Plugin.Log.LogInfo("Controller sind als Gamepad angemeldet");
            }

            // Der Klick, der ein Menue schliesst, soll im Spiel nicht gleich die Hauptaktion oder einen Sprung ausloesen.
            if (MenuOpen) _swallow = true;
            else if (!r.Trigger && !r.A && !r.Grip) _swallow = false;

            if (MenuOpen)
            {
                // Im Menue zeigt und klickt der Laser (VRPointer). Das Gamepad liefert nur Zurueck und Pause.
                InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.East, r.B).WithButton(GamepadButton.Start, l.Menu));
                return;
            }

            // Rechter Griff: greifen wie mit dem Trigger. Mit Hammer oder einem Bauteil in der Hand dreht er stattdessen.
            var belt = ToolBelt.Local;
            var rotates = belt != null && (belt.Selected == ToolSlot.Hammer || belt.Carry != null && belt.Carry.Hands == HandsKind.Object);
            var grab = r.Trigger || r.Grip && !rotates;
            LogPresses(belt, r.Trigger, l.Trigger, r.Grip);

            // An der Tongrube ohne Schale: Greifen holt die Schale automatisch heraus, gehalten schoepft es gleich weiter.
            if (_actions == null && local != null) _actions = local.GetComponent<PlayerActions>();
            if (grab && !_grabWas && !_swallow && belt != null && belt.Selected == ToolSlot.Hands && _actions != null && NeedsPot(_actions))
                Plugin.Log.LogInfo($"Tonschale automatisch genommen: {belt.Select(ToolSlot.Pot)}");
            _grabWas = grab;

            var s = new GamepadState
            {
                leftStick = l.Stick,
                rightStick = Vector2.zero,
                leftTrigger = l.Trigger ? 1f : 0f,
                rightTrigger = grab && !_swallow ? 1f : 0f,
            };
            var up = r.Stick.y > 0.7f && r.Stick.y > Mathf.Abs(r.Stick.x);
            var down = r.Stick.y < -0.7f && -r.Stick.y > Mathf.Abs(r.Stick.x);
            s = s.WithButton(GamepadButton.South, r.A && !_swallow)
                .WithButton(GamepadButton.East, r.B)
                .WithButton(GamepadButton.West, l.A)
                .WithButton(GamepadButton.North, l.B)
                .WithButton(GamepadButton.LeftShoulder, l.Grip)
                .WithButton(GamepadButton.RightShoulder, r.Grip && rotates)
                .WithButton(GamepadButton.Start, l.Menu)
                .WithButton(GamepadButton.LeftStick, l.StickClick)
                .WithButton(GamepadButton.DpadUp, up)
                .WithButton(GamepadButton.DpadDown, down)
                .WithButton(GamepadButton.DpadRight, r.StickClick);
            InputSystem.QueueStateEvent(_pad, s);
        }
    }
}
