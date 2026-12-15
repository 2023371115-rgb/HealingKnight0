using HealingKnight.Gameplay.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HealingKnight.UI
{
    public class MobilePadButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler, ICancelHandler
    {
        internal TouchAction action;
        internal float diameter, downTime;
        internal Vector2 lastScreen;
        internal RectTransform Rect => (RectTransform)transform;
        internal bool Owned => owner.HasValue;
        private int? owner;
        private MobilePad pad;
        private Image face, knob, symbol;
        internal void Art(Sprite sprite, Color tint) { if(symbol!=null){symbol.sprite=sprite; symbol.color=tint;} }
        private Color color;

        internal void Setup(MobilePad pad, TouchAction action, float size, Color color, string label, Sprite icon)
        {
            this.pad=pad; this.action=action; diameter=size; this.color=color;
            face=CartoonUI.Image(transform,"Botón",CartoonUI.Circle,color);
            UIFactory.Stretch(face.rectTransform,5);
            if(action==TouchAction.Move)
            {
                knob=CartoonUI.Image(transform,"Palanca",CartoonUI.Circle,Color.white);
                UIFactory.Place(knob.rectTransform,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,Vector2.one*66);
            }
            else
            {
                if(icon!=null || action==TouchAction.Bomb || action==TouchAction.Medicine) symbol=HudArt.Icon(transform,label,icon,color,Vector2.one*.5f,new Vector2(0,15),41);
                var text=CartoonUI.Text(transform,label,action==TouchAction.Fire?33:27,Color.white,true);
                UIFactory.Stretch(text.rectTransform,4);
                if(symbol!=null)text.rectTransform.anchoredPosition=Vector2.down*19;
            }
        }
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold=false;
        public void OnPointerDown(PointerEventData e)
        {
            if(owner.HasValue)return;
            owner=e.pointerId; downTime=Time.unscaledTime; lastScreen=e.position;
            if(pad.editing)return;
            // FIJAR se prende y se apaga con un toque: está junto a la palanca y con el mismo pulgar no se puede
            // mantener presionado y apuntar a la vez.
            if(((action==TouchAction.Shield && MobileSettings.ToggleShield) || action==TouchAction.Lock) && MobileInput.Held(action)) MobileInput.Up(action);
            else MobileInput.Down(action);
            if(action==TouchAction.Move) Stick(e.position);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (action == TouchAction.Medicine && MobileSettings.Vibrate) Handheld.Vibrate();
#endif
        }
        public void OnDrag(PointerEventData e)
        {
            if(owner!=e.pointerId)return;
            lastScreen=e.position;
            if(pad.editing)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)pad.transform,e.position,null,out var p);
                pad.DragButton(this,p);
            }
            else if(action==TouchAction.Move) Stick(e.position);
            else if(action==TouchAction.Medicine) pad.DragWheel(e.position);
        }
        private void Stick(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect,screen,null,out var p);
            float radius=Rect.rect.width*.38f;
            Vector2 v=Vector2.ClampMagnitude(p/Mathf.Max(1,radius),1);
            knob.rectTransform.anchoredPosition=v*radius;
            MobileInput.Move=v.magnitude<=MobileSettings.DeadZone?Vector2.zero:v.normalized*Mathf.InverseLerp(MobileSettings.DeadZone,1,v.magnitude);
        }
        public void OnPointerUp(PointerEventData e)
        {
            if(owner!=e.pointerId)return;
            if (e is UnityEngine.InputSystem.UI.ExtendedPointerEventData touch && touch.device is UnityEngine.InputSystem.Touchscreen screen)
            {
                foreach (var contact in screen.touches)
                    if (contact.touchId.ReadValue() == touch.touchId &&
                        contact.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                    { pad.Clear(); return; }
            }
            if(!pad.editing)
            {
                if(action==TouchAction.Medicine)pad.EndMedicine(e.position);
                if(action!=TouchAction.Lock && (action!=TouchAction.Shield || !MobileSettings.ToggleShield))MobileInput.Up(action);
                if(action==TouchAction.Move)MobileInput.Move=Vector2.zero;
            }
            Release();
        }
        internal void Release() { owner=null; if(knob!=null)knob.rectTransform.anchoredPosition=Vector2.zero; }
        public void OnCancel(BaseEventData e) { pad.Clear(); }
        internal void Feedback(bool available) => face.color=!available ? Color.gray : Owned || MobileInput.Held(action) ? Color.Lerp(color,Color.white,.55f) : color;
    }
}
