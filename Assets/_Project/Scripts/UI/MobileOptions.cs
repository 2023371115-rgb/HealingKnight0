using System;
using HealingKnight.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    public static class MobileOptions
    {
        private static Button Button(Transform parent, string label, Action click, float x, float y)
        {
            var size = new Vector2(485, 85);
            var button = CartoonUI.Button(parent, label, click, size, new Color(.27f,.31f,.48f), 32f);
            UIFactory.Place((RectTransform)button.transform, new Vector2(x,y), Vector2.one*.5f, Vector2.zero,size);
            return button;
        }
        public static void Build(Transform parent, Action close)
        {
            var canvas = UIFactory.CreateCanvas("Opciones táctiles", 250, parent);
            var root = MobileSafeArea.Content(canvas);
            var panel = UIFactory.Panel(root,"Mandos",new Color(.13f,.07f,.17f,.98f));
            UIFactory.Stretch(panel.rectTransform);
            Transform body = panel.transform;
            int count = 0;
            void Choice(Func<string> label, Action change)
            {
                int i = count++;
                Button button = null;
                button = Button(body,label(),() => {
                    change();
                    MobileSettings.Save();
                    UIFactory.SetButtonLabel(button,label());
                }, i%2==0 ? .32f : .68f, .85f - .115f*(i/2));
            }
            string State(bool on) => on ? "Sí" : "No";
            Choice(() => $"Tamaño {MobileSettings.Size:P0}", () => MobileSettings.Size = MobileSettings.Size >= 1.34f ? .75f : MobileSettings.Size+.1f);
            Choice(() => $"Opacidad {MobileSettings.Opacity:P0}", () => MobileSettings.Opacity = MobileSettings.Opacity >= .99f ? .3f : MobileSettings.Opacity+.1f);
            Choice(() => "Zurdo · "+State(MobileSettings.Left), () => MobileSettings.Left=!MobileSettings.Left);
            Choice(() => "Escudo alternado · "+State(MobileSettings.ToggleShield), () => MobileSettings.ToggleShield=!MobileSettings.ToggleShield);
            Choice(() => "Cambiar lado del escudo · "+State(MobileSettings.RightShield), () => MobileSettings.RightShield=!MobileSettings.RightShield);
            Choice(() => $"Zona muerta {MobileSettings.DeadZone:P0}", () => MobileSettings.DeadZone=MobileSettings.DeadZone>=.39f?.05f:MobileSettings.DeadZone+.05f);
            Choice(() => "Asistencia · "+new[]{"Apagada","Parcial","Alta"}[MobileSettings.Assist], () => MobileSettings.Assist=(MobileSettings.Assist+1)%3);
            Choice(() => "Autodisparo · "+State(MobileSettings.AutoFire), () => MobileSettings.AutoFire=!MobileSettings.AutoFire);
            Choice(() => "Vibración · "+State(MobileSettings.Vibrate), () => MobileSettings.Vibrate=!MobileSettings.Vibrate);
            Choice(() => MobileSettings.LimitFps?"30 FPS":"60 FPS", () => {MobileSettings.LimitFps=!MobileSettings.LimitFps; MobileSettings.ApplyFrameRate();});
            Button(body,"Mover botones",() => EditLayout(root),.32f,.23f);
            Button(body,"Volver",close,.68f,.23f);
            Button(body,"Restablecer controles",() => {
                MobileSettings.Reset();
                MobileSettings.ApplyFrameRate();
                UnityEngine.Object.Destroy(canvas.gameObject);
                Build(parent,close);
            },.5f,.11f);
        }
        private static void EditLayout(Transform parent)
        {
            var panel = UIFactory.Panel(parent,"Arrastra cada botón",new Color(.10f,.08f,.14f,1));
            UIFactory.Stretch(panel.rectTransform);
            var actions = (TouchAction[])Enum.GetValues(typeof(TouchAction));

            var pad = MobilePad.Create(panel.transform,true);
            Button(panel.transform,"Confirmar",() => {pad.ConfirmLayout(); UnityEngine.Object.Destroy(panel.gameObject);},.18f,.85f);
            Button(panel.transform,"Cancelar",() => {
                UnityEngine.Object.Destroy(panel.gameObject);
            },.5f,.85f);
            Button(panel.transform,"Restablecer posición",() => {
                foreach(var a in actions) MobileSettings.SetOffset(a,Vector2.zero);
                pad.Layout();
            },.82f,.85f);
        }
    }
}
