using UnityEngine;

namespace SG {
    // EP132–135: шаблоны эффектов, общие для всех персонажей. Эффект копируется (Instantiate) перед применением.
    // В туториале объект с этим менеджером ставится на сцену вручную; здесь он создаётся сам, если его нет,
    // а пустые шаблоны заменяются эффектами со значениями по умолчанию.
    public class WorldCharacterEffectsManager : MonoBehaviour
    {
        static WorldCharacterEffectsManager instance;

        public static WorldCharacterEffectsManager Instance
        {
            get
            {
                if (instance == null)
                    instance = FindFirstObjectByType<WorldCharacterEffectsManager>();

                if (instance == null)
                    instance = new GameObject("World Character Effects Manager").AddComponent<WorldCharacterEffectsManager>();

                instance.EnsureTemplates();
                return instance;
            }
        }

        [Header("Damage")]
        public TakeDamageEffect takeDamageEffect;
        public TakeBlockedDamageEffect takeBlockedDamageEffect;

        [Header("Poison")]
        public PoisonBuildUpEffect poisonBuildUpEffect;
        public PoisonedEffect poisonedEffect;
        [Tooltip("Частицы отравления. Пусто — берутся у персонажа (Default Poison Particle FX)")]
        public GameObject poisonFX;
        public AudioClip poisonSFX;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureTemplates();
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        void EnsureTemplates()
        {
            if (takeDamageEffect == null)
                takeDamageEffect = ScriptableObject.CreateInstance<TakeDamageEffect>();

            if (takeBlockedDamageEffect == null)
                takeBlockedDamageEffect = ScriptableObject.CreateInstance<TakeBlockedDamageEffect>();

            if (poisonBuildUpEffect == null)
                poisonBuildUpEffect = ScriptableObject.CreateInstance<PoisonBuildUpEffect>();

            if (poisonedEffect == null)
                poisonedEffect = ScriptableObject.CreateInstance<PoisonedEffect>();
        }
    }
}
