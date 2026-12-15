using UnityEngine;

namespace HealingKnight.Gameplay.Player
{
    public enum TouchAction { Move, Fire, Jump, Dash, Shield, Bomb, Lock, Medicine, Tool }

    // Las pulsaciones se consumen en PlayerInputReader aunque el EventSystem se actualice después.
    public static class MobileInput
    {
        public static bool Enabled => Application.platform == RuntimePlatform.Android ||
            (Application.isEditor && PlayerPrefs.GetInt("hk.mobile.preview") == 1);
        public static Vector2 Move;
        public static bool Driving;
        public static int Next, Selected = -1;
        private static int held, pressed;
        public static void Down(TouchAction action)
        {
            Driving = true;
            int bit = 1 << (int)action;
            if ((held & bit) == 0) pressed |= bit;
            held |= bit;
        }
        public static void Up(TouchAction action) => held &= ~(1 << (int)action);
        public static bool Held(TouchAction action) => (held & (1 << (int)action)) != 0;
        public static bool Take(TouchAction action)
        {
            int bit = 1 << (int)action;
            bool result = (pressed & bit) != 0;
            pressed &= ~bit;
            return result;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            held = pressed = Next = 0;
            Selected = -1;
            Move = Vector2.zero;
            Driving = false;
        }

        public static string Label(string token)
        {
            switch (token)
            {
                case "mover": case "apuntar": return "la palanca";
                case "arriba": return "palanca arriba";
                case "abajo": return "palanca abajo";
                case "izquierda": return "palanca izquierda";
                case "derecha": return "palanca derecha";
                case "disparar": return "Disparo";
                case "saltar": return "Salto";
                case "escudo": return "Escudo";
                case "dash": return "Dash";
                case "fijar": return "Fijar";
                case "bomba": return "EX";
                case "medicamento": case "medicamento_anterior": return "Med.";
                case "herramienta": return "Hilo";
                case "pausa": return "Pausa";
                default: return token;
            }
        }
    }
}
