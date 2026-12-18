using UnityEngine;
using UnityEngine.InputSystem;

namespace RPG.Gameplay
{
    /// Wspólna obsługa klawisza Esc: okno, które go zużyło, oznacza to w tej klatce,
    /// a menu pauzy (wykonywane na końcu) otwiera się tylko, gdy nikt inny go nie użył.
    public static class UiInput
    {
        private static int _escapeFrame = -1;

        public static bool EscapePressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        public static bool EscapeConsumed => _escapeFrame == Time.frameCount;

        public static void ConsumeEscape()
        {
            _escapeFrame = Time.frameCount;
        }

        /// Esc wciśnięty i jeszcze nie zużyty: zużywa go i zwraca true.
        public static bool TakeEscape()
        {
            if (!EscapePressed || EscapeConsumed) return false;
            ConsumeEscape();
            return true;
        }
    }
}
