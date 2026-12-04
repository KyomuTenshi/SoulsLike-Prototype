using AshenMenu;
using UnityEngine;

namespace SG {
    // Шаги по пройденному пути: каждые stepLength метров по земле — случайный звук шага.
    // Работает для игрока и врагов, анимационные события не нужны.
    public class FootstepSounds : MonoBehaviour
    {
        public AudioClip[] footsteps;
        public float stepLength = 1.5f;
        [Range(0f, 1f)] public float volume = 0.35f;
        public float pitch = 1f;

        CharacterManager character;
        CharacterController controller;
        AudioSource source;
        Vector3 lastPosition;
        float distance;
        int lastIndex = -1;

        void Awake()
        {
            character = GetComponent<CharacterManager>();
            controller = GetComponent<CharacterController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.maxDistance = 25f;
            source.rolloffMode = AudioRolloffMode.Linear;
            lastPosition = transform.position;
            if (character == null)
                enabled = false;
        }

        void Update()
        {
            Vector3 position = transform.position;
            Vector3 delta = position - lastPosition;
            lastPosition = position;
            delta.y = 0f;

            bool grounded = controller != null ? controller.isGrounded || character.isGrounded : !character.isInAir;
            if (!grounded || character.characterStatsManager != null && character.characterStatsManager.isDead)
                return;

            // Телепорт (загрузка, лифт) — не шаги
            float step = delta.magnitude;
            if (step > 1f)
                return;

            distance += step;
            if (distance < stepLength)
                return;

            distance = 0f;
            PlayStep();
        }

        void PlayStep()
        {
            if (footsteps == null || footsteps.Length == 0)
                return;

            int index = Random.Range(0, footsteps.Length);
            if (footsteps.Length > 1 && index == lastIndex)
                index = (index + 1) % footsteps.Length;
            lastIndex = index;

            source.pitch = pitch * Random.Range(0.92f, 1.08f);
            source.PlayOneShot(footsteps[index], volume * GameSettings.Current.effectsVolume);
        }
    }
}
