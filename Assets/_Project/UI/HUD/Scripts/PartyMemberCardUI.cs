using UnityEngine;

namespace SG {
    // Карточка спутника над полоской здоровья Эйдена (портрет Серафимы).
    // Видна, только когда Серафима в отряде: она есть в сцене, следует за Эйденом (EnemyManager.companion)
    // и не улетела от обиды (SeraphimaBrain.IsAway). Появляется и гаснет плавно.
    [RequireComponent(typeof(CanvasGroup))]
    public class PartyMemberCardUI : MonoBehaviour
    {
        public float fadeSpeed = 4f;

        CanvasGroup group;
        SeraphimaBrain member;
        EnemyManager memberManager;
        float nextSearch;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        void Update()
        {
            // Серафима может появиться в сцене позже (сюжет), поэтому ищем её раз в секунду, пока не найдём
            if (member == null && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 1f;
                member = FindAnyObjectByType<SeraphimaBrain>();
                memberManager = member != null ? member.GetComponent<EnemyManager>() : null;
            }

            bool inParty = member != null && member.isActiveAndEnabled && !member.IsAway &&
                           memberManager != null && memberManager.companion != null;

            group.alpha = Mathf.MoveTowards(group.alpha, inParty ? 1f : 0f, Time.unscaledDeltaTime * fadeSpeed);
        }
    }
}
