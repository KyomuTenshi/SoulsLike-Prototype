using UnityEngine;

namespace SG {
    // Триггер встречи: игрок вошёл — начинается диалог (если startDelay < 0)
    public class SeraphimaMeetingTrigger : MonoBehaviour
    {
        [SerializeField] SeraphimaStory story;

        void OnTriggerEnter(Collider other)
        {
            if (story != null && other.GetComponentInParent<PlayerManager>() != null)
                story.StartMeeting();
        }
    }
}
