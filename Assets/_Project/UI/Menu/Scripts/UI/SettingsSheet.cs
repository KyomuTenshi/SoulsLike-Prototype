using UnityEngine;
using UnityEngine.UI;

namespace AshenMenu
{
    public enum SettingsCategory { Graphics, Sound, Gameplay }

    /// <summary>One page of the options book (Graphics / Sound / Gameplay).</summary>
    public class SettingsSheet : MonoBehaviour
    {
        public SettingsCategory category;
        public ScreenPanel panel;
        public MenuList list;
        public SavedStamp stamp;
        public Text header;
        public Text instruction;
    }
}
