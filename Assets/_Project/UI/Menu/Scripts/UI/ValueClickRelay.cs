using UnityEngine;
using UnityEngine.EventSystems;

namespace AshenMenu
{
    /// <summary>Forwards clicks on an arrow or gauge segment to its <see cref="SettingValueView"/>.</summary>
    public class ValueClickRelay : MonoBehaviour, IPointerClickHandler
    {
        public SettingValueView view;
        public int arrowDirection; // -1 / +1 for arrows, 0 for segments
        public int segmentIndex = -1;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (view == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (segmentIndex >= 0) view.SegmentClicked(segmentIndex);
            else if (arrowDirection != 0) view.ArrowClicked(arrowDirection);
        }
    }
}
