using System.Collections.Generic;
using HealingKnight.Gameplay.Combat;
using HealingKnight.Gameplay.Dialogue;
using HealingKnight.Gameplay.Level;
using HealingKnight.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    public class MobilePad : MonoBehaviour
    {
        internal readonly List<MobilePadButton> buttons = new List<MobilePadButton>();
        internal bool editing;
        private RectTransform area, wheel;
        private CanvasGroup inputs;
        private readonly List<Image> slots = new List<Image>();
        private TextMeshProUGUI selection;
        private Image selectedIcon;
        private int hover = -1;
        private PlayerController player;
        private MobilePadButton medButton, bombButton;
        private HealingKnight.Core.Combat.MedicationData lastMed;
        private bool wasFlying;
        private bool interactive, hasTool;
        private Vector2[] originalOffsets;
        internal void ConfirmLayout() { originalOffsets = null; MobileSettings.Save(); }
        private float layoutSize;
        private bool layoutLeft, layoutShield;
        private Vector2 dimensions;
        public static MobilePad Create(Transform parent, bool preview = false)
        {
            var root = new GameObject("Mandos táctiles", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(parent, false);
            var pad = root.AddComponent<MobilePad>();
            pad.area = UIFactory.Stretch((RectTransform)root.transform);
            pad.inputs = root.GetComponent<CanvasGroup>();
            pad.editing = preview;
            if (preview)
                pad.originalOffsets = System.Array.ConvertAll((TouchAction[])System.Enum.GetValues(typeof(TouchAction)), MobileSettings.Offset);
            pad.hasTool = preview || Object.FindAnyObjectByType<FlossGrapple>() != null;
            pad.Add(TouchAction.Move, "", 232, CartoonUI.Mint);
            pad.Add(TouchAction.Shield, "Escudo", 112, new Color(.22f,.53f,.85f), HudArt.Shield);
            pad.Add(TouchAction.Jump, "Salto", 154, new Color(.57f,.47f,.83f));
            pad.Add(TouchAction.Fire, "Disparo", 156, new Color(.12f,.52f,.72f));
            pad.Add(TouchAction.Dash, "Dash", 116, CartoonUI.Yellow);
            pad.bombButton = pad.Add(TouchAction.Bomb, "EX", 116, new Color(.93f,.43f,.16f), WeaponArt.Bomb(null,out _));
            pad.medButton = pad.Add(TouchAction.Medicine, "Med.", 112, CartoonUI.Mint, WeaponArt.Icon(null,out _));
            pad.Add(TouchAction.Lock, "Fijar", 106, new Color(.48f,.38f,.63f));
            var tool = pad.Add(TouchAction.Tool, "Hilo", 108, new Color(.56f,.5f,.28f));
            tool.gameObject.SetActive(pad.hasTool);
            pad.Layout();
            return pad;
        }

        private MobilePadButton Add(TouchAction action, string label, float size, Color color, Sprite icon = null)
        {
            var rim = CartoonUI.Image(area, action.ToString(), CartoonUI.Circle, CartoonUI.Outline);
            rim.raycastTarget = true;
            var b = rim.gameObject.AddComponent<MobilePadButton>();
            b.Setup(this, action, size, color, label, icon);
            buttons.Add(b);
            return b;
        }

        private static Vector2 Anchor(TouchAction action)
        {
            switch (action)
            {
                case TouchAction.Move: return new Vector2(.115f,.16f);
                case TouchAction.Shield: return MobileSettings.RightShield ? new Vector2(.56f,.35f) : new Vector2(.11f,.40f);
                case TouchAction.Jump: return new Vector2(.91f,.10f);
                case TouchAction.Fire: return new Vector2(.935f,.30f);
                case TouchAction.Dash: return new Vector2(.785f,.16f);
                case TouchAction.Bomb: return new Vector2(.86f,.47f);
                case TouchAction.Medicine: return new Vector2(.71f,.38f);
                case TouchAction.Tool: return new Vector2(.25f,.32f);
                default: return new Vector2(.24f,.12f);
            }
        }

        internal void Layout()
        {
            dimensions = area.rect.size;
            layoutSize = MobileSettings.Size;
            layoutLeft = MobileSettings.Left;
            layoutShield = MobileSettings.RightShield;
            foreach (var b in buttons)
            {
                Vector2 a = Anchor(b.action) + MobileSettings.Offset(b.action);
                if (layoutLeft) a.x = 1f - a.x;
                float d = b.diameter * layoutSize;
                var margin = new Vector2(d / Mathf.Max(dimensions.x * 2, 1), d / Mathf.Max(dimensions.y * 2, 1));
                a.x = Mathf.Clamp(a.x, margin.x, 1f-margin.x);
                a.y = Mathf.Clamp(a.y, margin.y, 1f-margin.y);
                UIFactory.Place(b.Rect, a, Vector2.one * .5f, Vector2.zero, Vector2.one * d);
            }
        }

        internal void DragButton(MobilePadButton b, Vector2 local)
        {
            Vector2 uv = (local - area.rect.min) / area.rect.size;
            float size = b.Rect.rect.width;
            Vector2 edge = Vector2.one * (size * .5f) / area.rect.size;
            uv.x = Mathf.Clamp(uv.x, edge.x, 1f-edge.x);
            uv.y = Mathf.Clamp(uv.y, edge.y, .58f);
            // Reserva la franja central inferior para la barra de vida del jefe.
            if (uv.y-edge.y < .17f && uv.x+edge.x > .30f && uv.x-edge.x < .70f) return;
            foreach (var other in buttons)
                if (other != b && Vector2.Distance(Vector2.Scale(uv-other.Rect.anchorMin, dimensions), Vector2.zero)
                    < (size + other.Rect.rect.width) * .48f) return;
            if (MobileSettings.Left) uv.x = 1f-uv.x;
            MobileSettings.SetOffset(b.action, uv - Anchor(b.action));
            Layout();
        }

        private void Update()
        {
            if (layoutSize != MobileSettings.Size || dimensions != area.rect.size || layoutLeft != MobileSettings.Left || layoutShield != MobileSettings.RightShield) Layout();
            player = PlayerController.Current;
            bool allow = editing || (player != null && player.Health.IsAlive && !player.Input.Blocked &&
                !PauseMenu.IsPaused && !DialogueEvents.IsBlocking && Time.timeScale > 0f &&
                Time.frameCount > DialogueEvents.QuietInputUntilFrame && Application.isFocused);
            if (!allow && interactive) Clear();
            interactive = allow;
            inputs.blocksRaycasts = allow;
            inputs.alpha = allow ? MobileSettings.Opacity : 0f;
            if (!allow || editing) return;
            var current = player.Shooter.Current;
            if (current != lastMed || wasFlying != player.IsFlying)
            {
                medButton.Art(WeaponArt.Icon(current,out var tint), tint);
                var art = player.IsFlying ? WeaponArt.Missile(current,out tint) : WeaponArt.Bomb(current,out tint);
                bombButton.Art(art,tint);
                lastMed=current;
                wasFlying=player.IsFlying;
            }
            foreach (var b in buttons)
                b.Feedback(b.action == TouchAction.Dash ? player.DashReady : b.action != TouchAction.Bomb || player.Bombs.Ready);
            if (medButton.Owned && wheel == null && Time.unscaledTime - medButton.downTime >= .30f) OpenWheel();
        }

        internal void OpenWheel()
        {
            if (wheel != null || player == null || player.Shooter.Loadout.Count == 0) return;
            wheel = new GameObject("Selector de medicamento", typeof(RectTransform)).GetComponent<RectTransform>();
            wheel.SetParent(area,false);
            Vector2 center = medButton.Rect.anchorMin;
            var inset = Vector2.one * 180f / area.rect.size;
            center.x = Mathf.Clamp(center.x, inset.x, 1f - inset.x);
            center.y = Mathf.Clamp(center.y, inset.y, 1f - inset.y);
            UIFactory.Place(wheel,center,Vector2.one*.5f,Vector2.zero,Vector2.one*360f);
            var bg = CartoonUI.Image(wheel,"Rueda",CartoonUI.Circle,new Color(.09f,.05f,.15f,.95f));
            UIFactory.Stretch(bg.rectTransform);
            bg.raycastTarget = false;
            var meds = player.Shooter.Loadout;
            for(int i=0;i<meds.Count;i++)
            {
                var m=meds[i];
                float angle = Mathf.PI*.5f - i*2f*Mathf.PI/meds.Count;
                var slot = CartoonUI.Image(wheel,m.displayName,WeaponArt.Icon(m,out var tint),tint);
                slot.preserveAspect=true;
                UIFactory.Place(slot.rectTransform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*124f,Vector2.one*62f);
                slots.Add(slot);
            }
            selectedIcon=CartoonUI.Image(wheel,"Selección",null,Color.white);
            selectedIcon.preserveAspect=true;
            UIFactory.Place(selectedIcon.rectTransform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(0,20),Vector2.one*57f);
            selection=CartoonUI.Text(wheel,"",23,Color.white,true);
            UIFactory.Place(selection.rectTransform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(0,-31),new Vector2(190,54));
            Highlight(-1);
            DragWheel(medButton.lastScreen);
        }

        private void Highlight(int index)
        {
            hover=index;
            var m=index<0?player.Shooter.Current:player.Shooter.Loadout[index];
            selectedIcon.sprite=WeaponArt.Icon(m,out var tint);
            selectedIcon.color=tint;
            selection.text=index<0?"Cancelar":m.displayName;
            for(int i=0;i<slots.Count;i++) slots[i].transform.localScale=Vector3.one*(i==index?1.3f:1f);
        }

        internal void DragWheel(Vector2 screen)
        {
            if(wheel==null)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(wheel,screen,null,out var v);
            float a=Mathf.Repeat(Mathf.PI*.5f-Mathf.Atan2(v.y,v.x),2*Mathf.PI);
            int index=v.magnitude>=66f && v.magnitude<=184f ? Mathf.RoundToInt(a*slots.Count/(2*Mathf.PI))%slots.Count : -1;
            if(index!=hover) Highlight(index);
        }

        internal void EndMedicine(Vector2 screen)
        {
            if (wheel == null && Time.unscaledTime - medButton.downTime >= .30f) OpenWheel();
            if(wheel==null) { MobileInput.Next=1; return; }
            DragWheel(screen);
            MobileInput.Selected=hover;
            CloseWheel();
        }

        private void CloseWheel()
        {
            ScreenRegions.Clear(this);
            if(wheel!=null) Destroy(wheel.gameObject);
            wheel=null;
            slots.Clear();
            hover=-1;
        }
        internal void Clear()
        {
            if (!editing) MobileInput.Clear();
            foreach(var b in buttons) { b.Release(); ScreenRegions.Clear(b); }
            CloseWheel();
        }
        private void LateUpdate()
        {
            if (!interactive || editing) return;
            foreach (var b in buttons) ScreenRegions.SetScreen(b,b.Rect);
            if (wheel != null) ScreenRegions.SetScreen(this,wheel);
        }
        private void OnApplicationFocus(bool focus) { if(!focus) Clear(); }
        private void OnApplicationPause(bool pause) { if(pause) Clear(); }
        private void OnDisable()
        {
            Clear();
            if (editing && originalOffsets != null)
                for (int i = 0; i < originalOffsets.Length; i++) MobileSettings.SetOffset((TouchAction)i,originalOffsets[i]);
        }
    }
}
