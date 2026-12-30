using UnityEngine;

namespace PyramidVR
{
    /// <summary>
    /// Ruhiger Klick: Beim Ziehen am Trigger wackelt die Hand. Das Spiel wertet schon rund 0,4 Grad als Wischen und verwirft
    /// den Klick. Darum bleibt der Zeiger stehen, solange der Trigger gezogen wird. Erst eine deutliche Bewegung gibt ihn wieder frei.
    /// </summary>
    internal sealed class ClickSteady
    {
        private const float PullStart = 0.1f;
        private Vector2 _smooth, _anchor;
        private bool _has, _pulling, _held, _free;

        /// <summary>true, wenn der letzte Klick kurz war und nicht zum Ziehen wurde.</summary>
        public bool Tap { get; private set; }

        public void Reset() => _has = _pulling = _held = _free = Tap = false;

        /// <param name="raw">Wo der Strahl gerade hinzeigt, in Pixeln.</param>
        /// <param name="pull">Trigger, 0 bis 1.</param>
        /// <param name="hover">Spielraum beim Anziehen, in Pixeln.</param>
        /// <param name="drag">Ab dieser Bewegung wird aus dem Klick ein Ziehen, in Pixeln.</param>
        public Vector2 Step(Vector2 raw, float pull, bool press, float hover, float drag, float dt)
        {
            Tap = false;
            if (!_has) { _has = true; _smooth = raw; }
            _smooth = Vector2.Lerp(_smooth, raw, 1f - Mathf.Exp(-30f * dt));

            if (press)
            {
                if (!_held)
                {
                    _held = true;
                    _free = false;
                    if (!_pulling) _anchor = _smooth;
                    _pulling = true;
                }
                if (!_free && (_smooth - _anchor).sqrMagnitude > drag * drag) _free = true;
                if (_free) _anchor = _smooth;
                return _anchor;
            }
            if (_held)
            {
                // Losgelassen wird genau dort, wo gedrueckt wurde.
                _held = false;
                Tap = !_free;
                return _anchor;
            }
            if (pull < PullStart) { _pulling = false; return _smooth; }
            if (!_pulling) { _pulling = true; _anchor = _smooth; }
            var off = _smooth - _anchor;
            if (off.sqrMagnitude > hover * hover) _anchor = _smooth - off.normalized * hover;
            return _anchor;
        }
    }
}
