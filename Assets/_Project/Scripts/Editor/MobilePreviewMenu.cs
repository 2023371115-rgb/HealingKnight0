using UnityEditor;
using UnityEngine;
namespace HealingKnight.EditorTools
{
    internal static class MobilePreviewMenu
    {
        private const string Menu = "Healing Knight/Móvil/Simular controles táctiles";
        [MenuItem(Menu)]
        private static void Toggle()
        {
            PlayerPrefs.SetInt("hk.mobile.preview", 1 - PlayerPrefs.GetInt("hk.mobile.preview"));
            PlayerPrefs.Save();
        }
        [MenuItem(Menu, true)]
        private static bool Validate()
        {
            UnityEditor.Menu.SetChecked(Menu, PlayerPrefs.GetInt("hk.mobile.preview") == 1);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
