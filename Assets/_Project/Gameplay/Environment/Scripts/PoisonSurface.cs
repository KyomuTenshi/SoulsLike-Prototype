using System.Collections.Generic;
using UnityEngine;

namespace SG {
    // Ядовитая лужа: пока персонаж стоит в триггере, у него растёт шкала отравления
    public class PoisonSurface : MonoBehaviour
    {
        public float poisonBuildUpAmount = 7;

        public List<CharacterEffectsManager> charactersInsidePoisonSurface = new List<CharacterEffectsManager>();

        private void OnTriggerEnter(Collider other)
        {
            CharacterEffectsManager character = other.GetComponent<CharacterEffectsManager>();

            // У персонажа несколько коллайдеров: без проверки он попал бы в список дважды
            if (character != null && !charactersInsidePoisonSurface.Contains(character))
            {
                charactersInsidePoisonSurface.Add(character);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            CharacterEffectsManager character = other.GetComponent<CharacterEffectsManager>();

            if (character != null)
            {
                charactersInsidePoisonSurface.Remove(character);
            }
        }

        // EP133: лужа не меняет шкалу сама, а добавляет персонажу эффект накопления яда (тик — раз в секунду).
        // В туториале — в OnTriggerStay, который Unity вызывает для КАЖДОГО коллайдера в триггере: эффекты
        // копились бы пачками. Здесь — не больше одного ожидающего эффекта на персонажа.
        private void FixedUpdate()
        {
            for (int i = charactersInsidePoisonSurface.Count - 1; i >= 0; i--)
            {
                CharacterEffectsManager character = charactersInsidePoisonSurface[i];

                // Персонаж удалён или выключен внутри лужи — OnTriggerExit для него не придёт
                if (character == null || !character.isActiveAndEnabled)
                {
                    charactersInsidePoisonSurface.RemoveAt(i);
                    continue;
                }

                if (character.isPoisoned || character.HasTimedEffect<PoisonBuildUpEffect>())
                    continue;

                PoisonBuildUpEffect poisonBuildUp = Instantiate(WorldCharacterEffectsManager.Instance.poisonBuildUpEffect);
                poisonBuildUp.basePoisonBuildUpAmount = poisonBuildUpAmount;
                character.timedEffects.Add(poisonBuildUp);
            }
        }
    }
}
