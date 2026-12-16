using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Blocks.Gameplay.Shooter
{
    internal enum DamageNumberKind
    {
        Normal,
        Critical,
        Core,
        CoreCritical,
        Shield,
        Immune
    }

    [DefaultExecutionOrder(1000)]
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    internal sealed class DamageNumberOverlay : MonoBehaviour
    {
        private const float PopDuration = 10f / 60f;
        private const float FloatDuration = 20f / 60f;
        private const float ShrinkDuration = 10f / 60f;
        private const float ShrinkStart = PopDuration + FloatDuration;
        private const float Lifetime = ShrinkStart + ShrinkDuration;

        private sealed class Number
        {
            public Text label;
            public Transform anchor;
            public Vector3 localPoint;
            public Vector3 worldPoint;
            public Vector2 offset;
            public float startTime;
        }

        private static DamageNumberOverlay instance;
        private readonly List<Number> active = new();
        private readonly Stack<Number> pooled = new();
        private Canvas canvas;
        private int nextSlot;

        public static void Show(Font font, Transform anchor, Vector3 hitPoint, float damage, DamageNumberKind kind)
        {
            if (font == null)
            {
                return;
            }

            if (instance == null)
            {
                instance = new GameObject("Damage Number Overlay").AddComponent<DamageNumberOverlay>();
            }
            instance.AddNumber(font, anchor, hitPoint, damage, kind);
        }

        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
        }

        private void AddNumber(Font font, Transform anchor, Vector3 hitPoint, float damage, DamageNumberKind kind)
        {
            if (active.Count == 0)
            {
                nextSlot = 0;
            }

            Number number = pooled.Count > 0 ? pooled.Pop() : CreateNumber();
            number.label.rectTransform.SetAsLastSibling();
            number.label.font = font;
            number.label.text = kind == DamageNumberKind.Immune
                ? "IMMUNE"
                : damage.ToString("F0", CultureInfo.InvariantCulture);
            number.label.color = kind switch
            {
                DamageNumberKind.Critical => new Color32(0xF0, 0x9E, 0x16, 255),
                DamageNumberKind.Core => new Color32(0xF6, 0xAA, 0x7C, 255),
                DamageNumberKind.CoreCritical => new Color32(0xE5, 0x73, 0x83, 255),
                DamageNumberKind.Shield => new Color32(0x00, 0xEB, 0xED, 255),
                DamageNumberKind.Immune => new Color32(0x76, 0x76, 0x76, 255),
                _ => Color.white
            };
            number.anchor = anchor;
            number.localPoint = anchor.InverseTransformPoint(hitPoint);
            number.worldPoint = hitPoint;
            number.startTime = Time.time;

            // Fan consecutive hits out in three columns and four rows around the impact.
            int column = nextSlot % 3;
            int row = nextSlot / 3;
            float columnSpacing = Mathf.Max(42f, number.label.preferredWidth + 8f);
            float horizontal = column == 0 ? 0f : (column == 1 ? -columnSpacing : columnSpacing);
            number.offset = new Vector2(horizontal, 18f + row * 34f);
            nextSlot = (nextSlot + 1) % 12;
            active.Add(number);
        }

        private Number CreateNumber()
        {
            var labelObject = new GameObject("Damage Number", typeof(RectTransform));
            labelObject.SetActive(false);
            var label = labelObject.AddComponent<Text>();
            label.rectTransform.SetParent(transform, false);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.zero;
            label.rectTransform.sizeDelta = new Vector2(320f, 76f);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.fontSize = 42;
            label.raycastTarget = false;

            var outline = labelObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return new Number { label = label };
        }

        private void LateUpdate()
        {
            if (active.Count == 0)
            {
                return;
            }

            Camera camera = Camera.main;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Number number = active[i];
                float age = Time.time - number.startTime;
                if (age >= Lifetime)
                {
                    number.label.gameObject.SetActive(false);
                    number.anchor = null;
                    active.RemoveAt(i);
                    pooled.Push(number);
                    continue;
                }

                if (number.anchor != null)
                {
                    number.worldPoint = number.anchor.TransformPoint(number.localPoint);
                }

                Vector3 screenPoint = camera != null
                    ? camera.WorldToScreenPoint(number.worldPoint)
                    : Vector3.zero;
                bool visible = camera != null && screenPoint.z >= camera.nearClipPlane;
                number.label.gameObject.SetActive(visible);
                if (!visible)
                {
                    continue;
                }

                float pop = Mathf.Clamp01(age / PopDuration);
                float drift = Mathf.Clamp01((age - PopDuration) / FloatDuration);
                float shrink = Mathf.Clamp01((age - ShrinkStart) / ShrinkDuration);
                float scale = Mathf.Lerp(0.72f, 1f, Mathf.Sin(pop * Mathf.PI * 0.5f)) * (1f - shrink);
                float rise = 8f * pop + 22f * drift + 36f * shrink;
                RectTransform rect = number.label.rectTransform;
                rect.anchoredPosition = (Vector2)screenPoint / canvas.scaleFactor + number.offset + Vector2.up * rise;
                rect.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
