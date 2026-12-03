using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// One selectable line of a menu: a label, a dry-brush highlight that sweeps in when selected
    /// (NieR Replicant style) and optional diamond markers (Drakengard 3 style).
    /// Behaviour is injected by <see cref="MenuController"/> through the callbacks.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MenuItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public string id;
        [TextArea] public string description;
        public Text label;
        public Image brush;
        public Graphic[] markers;
        public SettingValueView valueView;
        public Color normalColor = new Color(0.9f, 0.88f, 0.83f);
        public Color selectedColor = new Color(0.1f, 0.09f, 0.09f);
        public Color disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        public float brushSweepTime = 0.24f;
        [Range(0f, 1f)] public float brushMaxAlpha = 1f;
        [Tooltip("Keep the two markers just outside the label text (centred labels, Drakengard 3 style).")]
        public bool hugMarkers;
        public float markerGap = 16f;
        public float selectedNudge = 6f;

        [NonSerialized] public MenuList owner;
        public Action onSubmit;
        public Action<int> onAdjust;

        bool selected;
        bool interactable = true;
        float sweep;       // 0..1 brush fill
        float brushAlpha;  // 0..1
        float labelBaseX;
        bool baseCaptured;

        public bool Selected => selected;
        public bool Interactable
        {
            get => interactable;
            set { interactable = value; Refresh(true); }
        }

        void Awake()
        {
            CaptureBase();
            Refresh(true);
        }

        void CaptureBase()
        {
            if (baseCaptured || label == null) return;
            labelBaseX = label.rectTransform.anchoredPosition.x;
            baseCaptured = true;
        }

        public void SetSelected(bool value, bool instant = false)
        {
            if (selected == value && !instant) return;
            selected = value;
            if (selected) sweep = instant ? 1f : 0f;
            if (valueView != null) valueView.SetSelected(selected);
            Refresh(instant);
        }

        void Refresh(bool instant)
        {
            if (instant)
            {
                sweep = selected ? 1f : 0f;
                brushAlpha = selected ? 1f : 0f;
                ApplyVisuals(1f);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (selected)
            {
                sweep = Mathf.MoveTowards(sweep, 1f, dt / Mathf.Max(0.01f, brushSweepTime));
                brushAlpha = Mathf.MoveTowards(brushAlpha, 1f, dt * 8f);
            }
            else
            {
                brushAlpha = Mathf.MoveTowards(brushAlpha, 0f, dt * 6f);
                if (brushAlpha <= 0f) sweep = 0f;
            }
            ApplyVisuals(dt * 12f);
        }

        void ApplyVisuals(float lerp)
        {
            float eased = Tween.EaseOutCubic(sweep);
            if (brush != null)
            {
                brush.fillAmount = selected ? eased : 1f;
                var c = brush.color; c.a = brushAlpha * brushMaxAlpha; brush.color = c;
            }
            if (label != null)
            {
                Color target = !interactable ? disabledColor : (selected ? selectedColor : normalColor);
                label.color = Color.Lerp(label.color, target, Mathf.Clamp01(lerp));
                CaptureBase();
                var p = label.rectTransform.anchoredPosition;
                float tx = labelBaseX + (selected ? selectedNudge * eased : 0f);
                p.x = Mathf.Lerp(p.x, tx, Mathf.Clamp01(lerp));
                label.rectTransform.anchoredPosition = p;
            }
            if (hugMarkers && label != null && markers != null && markers.Length >= 2)
            {
                float half = label.preferredWidth * 0.5f + markerGap;
                float cx = label.rectTransform.anchoredPosition.x;
                for (int i = 0; i < 2; i++)
                {
                    if (markers[i] == null) continue;
                    var mp = markers[i].rectTransform.anchoredPosition;
                    mp.x = cx + (i == 0 ? -half : half);
                    markers[i].rectTransform.anchoredPosition = mp;
                }
            }
            if (markers != null)
            {
                foreach (var m in markers)
                {
                    if (m == null) continue;
                    var c = m.color; c.a = Mathf.Lerp(c.a, selected ? 1f : 0f, Mathf.Clamp01(lerp)); m.color = c;
                }
            }
        }

        public void SetLabel(string text)
        {
            if (label != null) label.text = text;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (owner != null && owner.IsActive && interactable) owner.SelectItem(this, true);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (owner == null || !owner.IsActive || !interactable) return;
            if (eventData.button != PointerEventData.InputButton.Left) return;
            owner.SelectItem(this, false);
            if (onSubmit != null) owner.SubmitCurrent();
            else if (onAdjust != null) { onAdjust(1); MenuAudio.Play(Sfx.Tick); }
        }
    }
}
