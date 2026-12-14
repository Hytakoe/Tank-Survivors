using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using TankGame.Core;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace TankGame.UI
{
    /// <summary>
    /// Плавающий виртуальный джойстик для мобильных устройств (требование Яндекс Игр).
    /// Первый палец в любом месте экрана создаёт джойстик, движение задаёт направление танка.
    /// </summary>
    public static class VirtualJoystick
    {
        public static bool Enabled { get; private set; }
        public static bool IsActive => Enabled && currentTouchId != -1;
        public static Vector2 Vector { get; private set; }

        const float MaxRadius = 90f;

        static int currentTouchId = -1;
        static Vector2 basePos;
        static GameObject baseGo;
        static RectTransform knobRect;

        public static void Setup(Canvas canvas)
        {
            Enabled = Application.isMobilePlatform || Touchscreen.current != null;
            if (!Enabled) return;

            baseGo = new GameObject("JoystickBase", typeof(RectTransform), typeof(Image));
            baseGo.transform.SetParent(canvas.transform, false);
            var baseRect = baseGo.GetComponent<RectTransform>();
            baseRect.sizeDelta = new Vector2(260f, 260f);
            baseRect.anchorMin = baseRect.anchorMax = baseRect.pivot = new Vector2(0.5f, 0.5f);
            var img = baseGo.GetComponent<Image>();
            img.sprite = SpriteAtlas.White;
            img.color = new Color(1f, 1f, 1f, 0.12f);
            img.raycastTarget = false;

            var knobGo = new GameObject("JoystickKnob", typeof(RectTransform), typeof(Image));
            knobGo.transform.SetParent(baseGo.transform, false);
            knobRect = knobGo.GetComponent<RectTransform>();
            knobRect.sizeDelta = new Vector2(110f, 110f);
            var kimg = knobGo.GetComponent<Image>();
            kimg.sprite = SpriteAtlas.White;
            kimg.color = new Color(1f, 1f, 1f, 0.28f);
            kimg.raycastTarget = false;

            baseGo.SetActive(false);
        }

        public static void Tick()
        {
            if (!Enabled) return;

            foreach (var touch in Touch.activeTouches)
            {
                if (touch.phase == TouchPhase.Began && currentTouchId == -1)
                {
                    currentTouchId = touch.touchId;
                    basePos = touch.screenPosition;
                    baseGo.transform.position = basePos;
                    knobRect.localPosition = Vector2.zero;
                    baseGo.SetActive(true);
                }
                else if (touch.touchId == currentTouchId)
                {
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        currentTouchId = -1;
                        Vector = Vector2.zero;
                        baseGo.SetActive(false);
                    }
                    else
                    {
                        Vector2 d = (Vector2)touch.screenPosition - basePos;
                        Vector = Vector2.ClampMagnitude(d / MaxRadius, 1f);
                        knobRect.localPosition = Vector2.ClampMagnitude(d, MaxRadius);
                    }
                }
            }
        }
    }
}
