using HealingKnight.Gameplay.Player;
using HealingKnight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HealingKnight.Tests
{
    public class MobileControlsTests
    {
        private GameObject root;
        private MobilePad pad;
        private EventSystem events;
        [SetUp]
        public void SetUp()
        {
            MobileInput.Clear();
            root = new GameObject("Test",typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta=new Vector2(1920,1080);
            events=root.AddComponent<EventSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            MobileInput.Clear();
        }

        private MobilePadButton Control(TouchAction action)
        {
            if (pad == null) pad = MobilePad.Create(root.transform);
            return pad.transform.Find(action.ToString()).GetComponent<MobilePadButton>();
        }
        private PointerEventData Finger(int id) => new PointerEventData(events){pointerId=id};

        [Test]
        public void IndependentFingersAndQuickTap()
        {
            var fire=Control(TouchAction.Fire);
            var jump=Control(TouchAction.Jump);
            fire.OnPointerDown(Finger(1));
            jump.OnPointerDown(Finger(2));
            fire.OnPointerUp(Finger(2));
            Assert.IsTrue(MobileInput.Held(TouchAction.Fire));
            jump.OnPointerUp(Finger(2));
            Assert.IsTrue(MobileInput.Take(TouchAction.Jump));
            Assert.IsFalse(MobileInput.Take(TouchAction.Jump));
            Assert.IsFalse(MobileInput.Held(TouchAction.Jump));
            fire.OnPointerUp(Finger(1));
            Assert.IsFalse(MobileInput.Held(TouchAction.Fire));
        }
        [Test]
        public void CancelClearsAllFingersAndPendingSelections()
        {
            var fire=Control(TouchAction.Fire);
            fire.OnPointerDown(Finger(1));
            Control(TouchAction.Shield).OnPointerDown(Finger(2));
            MobileInput.Selected=3;
            fire.OnCancel(Finger(1));
            Assert.IsFalse(MobileInput.Held(TouchAction.Shield));
            Assert.IsFalse(MobileInput.Take(TouchAction.Fire));
            Assert.AreEqual(-1,MobileInput.Selected);
            fire.OnPointerDown(Finger(9));
            Assert.IsTrue(MobileInput.Held(TouchAction.Fire));
        }
        [Test]
        public void MedicineTapRequestsOneStep()
        {
            var med=Control(TouchAction.Medicine);
            med.OnPointerDown(Finger(3));
            med.OnPointerUp(Finger(3));
            Assert.AreEqual(1,MobileInput.Next);
            Assert.AreEqual(-1,MobileInput.Selected);
        }
        [TestCase(1920,1080)]
        [TestCase(2400,1080)]
        [TestCase(1920,1440)]
        public void ButtonsStayInsideLandscapeArea(int w,int h)
        {
            var area=(RectTransform)root.transform;
            area.sizeDelta=new Vector2(w,h);
            pad = MobilePad.Create(area);
            foreach (RectTransform button in pad.transform)
            {
                Vector2 center=Vector2.Scale(button.anchorMin,area.rect.size);
                Vector2 half=button.rect.size*.5f;
                Assert.GreaterOrEqual(center.x-half.x,-.01f,button.name);
                Assert.LessOrEqual(center.x+half.x,w+.01f,button.name);
                Assert.GreaterOrEqual(center.y-half.y,-.01f,button.name);
                Assert.LessOrEqual(center.y+half.y,h+.01f,button.name);
            }
        }
    }
}
