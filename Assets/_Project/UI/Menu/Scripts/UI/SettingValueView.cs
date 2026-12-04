using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AshenMenu
{
    /// <summary>
    /// Right-hand side of a settings row. Either a text value framed by ◀ ▶ arrows (shown only while the
    /// row is selected) or a segmented ink gauge between a small and a large ink blot, as in NieR Replicant.
    /// </summary>
    public class SettingValueView : MonoBehaviour
    {
        public enum Mode { Choice, Gauge, None }

        public Mode mode = Mode.Choice;
        public Text valueText;
        public Graphic leftArrow;
        public Graphic rightArrow;
        public Image[] segments;
        public Sprite segmentOn;
        public Sprite segmentOff;
        public Color inkColor = new Color(0.13f, 0.14f, 0.2f);
        public Text numberText;

        [NonSerialized] public MenuItem item;
        public Action<int> onSegmentClicked;
        /// <summary>Used when the view is not part of a menu row (e.g. the calibration screen).</summary>
        public Action<int> onArrowClicked;

        bool selected;
        float arrowAlpha;

        public void SetSelected(bool value) => selected = value;

        void Update()
        {
            arrowAlpha = Mathf.MoveTowards(arrowAlpha, selected ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            SetAlpha(leftArrow, arrowAlpha);
            SetAlpha(rightArrow, arrowAlpha);
        }

        static void SetAlpha(Graphic g, float a)
        {
            if (g == null) return;
            var c = g.color; c.a = a; g.color = c;
        }

        public void SetText(string text)
        {
            if (valueText != null) valueText.text = Loc.T(text);
        }

        /// <summary>Fills <paramref name="filled"/> of the gauge's segments.</summary>
        public void SetGauge(int filled, string number = null)
        {
            if (segments == null) return;
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i] == null) continue;
                segments[i].sprite = i < filled ? segmentOn : segmentOff;
            }
            if (numberText != null) numberText.text = number ?? string.Empty;
        }

        // Called by arrow / segment click relays.
        public void ArrowClicked(int dir)
        {
            if (item == null && onArrowClicked != null) { onArrowClicked(dir); MenuAudio.Play(Sfx.Tick); return; }
            if (item != null && item.owner != null && item.owner.IsActive && item.onAdjust != null)
            {
                item.owner.SelectItem(item, false);
                item.onAdjust(dir);
                MenuAudio.Play(Sfx.Tick);
            }
        }

        public void SegmentClicked(int index)
        {
            if (item == null && onSegmentClicked != null) { onSegmentClicked(index); MenuAudio.Play(Sfx.Tick); return; }
            if (item != null && item.owner != null && item.owner.IsActive)
            {
                item.owner.SelectItem(item, false);
                onSegmentClicked?.Invoke(index);
                MenuAudio.Play(Sfx.Tick);
            }
        }
    }
}
