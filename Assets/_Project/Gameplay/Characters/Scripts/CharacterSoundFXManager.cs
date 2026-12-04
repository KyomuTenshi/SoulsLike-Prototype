using System.Collections.Generic;
using AshenMenu;
using UnityEngine;

namespace SG {
    // EP103: звуки персонажа. Каждый раз выбирается случайный звук, но не тот, что прозвучал в прошлый раз.
    public class CharacterSoundFXManager : MonoBehaviour
    {
        AudioSource audioSource;
        CharacterManager character;
        CharacterInventoryManager characterInventory;

        //ATTACKING GRUNTS

        //TAKING DAMAGE GRUNTS
        // В туториале — стоны персонажа. В наших паках голосов нет, поэтому звучит удар клинка по телу
        [Header("Taking Damage Sounds")]
        public AudioClip[] takingDamageSounds;

        // EP107: удар о поднятый щит
        public AudioClip[] blockingSounds;
        private AudioClip lastBlockSoundPlayed;
        private AudioClip lastDamageSoundPlayed;

        private AudioClip lastWeaponWhoosh;

        [Range(0, 1)] public float volume = 0.4f;

        //FOOT STEP SOUNDS

        protected virtual void Awake()
        {
            // В туториале AudioSource добавляется в инспекторе. Если его нет — создаём объёмный звук сами
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1;
                audioSource.minDistance = 2;
                audioSource.maxDistance = 30;
            }

            character = GetComponent<CharacterManager>();
            characterInventory = GetComponent<CharacterInventoryManager>();
        }

        // Проиграть любой звук
        public virtual void PlaySoundFX(AudioClip soundFX)
        {
            if (soundFX == null || audioSource == null)
                return;

            audioSource.PlayOneShot(soundFX, GameSettings.Current.effectsVolume);
        }

        public virtual void PlayRandomDamageSoundFX()
        {
            lastDamageSoundPlayed = PlayRandomClip(takingDamageSounds, lastDamageSoundPlayed);
        }

        public virtual void PlayRandomBlockSoundFX()
        {
            lastBlockSoundPlayed = PlayRandomClip(blockingSounds, lastBlockSoundPlayed);
        }

        public virtual void PlayRandomWeaponWhoosh()
        {
            if (characterInventory == null)
                return;

            WeaponItem weapon = character != null && character.isUsingLeftHand ? characterInventory.leftWeapon : characterInventory.rightWeapon;

            if (weapon == null)
                return;

            lastWeaponWhoosh = PlayRandomClip(weapon.weaponWhooshes, lastWeaponWhoosh);
        }

        // В туториале этот цикл повторяется для каждого вида звуков
        AudioClip PlayRandomClip(AudioClip[] clips, AudioClip lastPlayed)
        {
            if (clips == null || clips.Length == 0)
                return lastPlayed;

            List<AudioClip> potentialClips = new List<AudioClip>();

            //If the potential sound has not been played before, we add it as a potential (Stops repeated sounds)
            foreach (AudioClip clip in clips)
            {
                if (clip != null && (clip != lastPlayed || clips.Length == 1))
                    potentialClips.Add(clip);
            }

            if (potentialClips.Count == 0)
                return lastPlayed;

            AudioClip chosen = potentialClips[Random.Range(0, potentialClips.Count)];
            audioSource.PlayOneShot(chosen, volume * GameSettings.Current.effectsVolume);
            return chosen;
        }
    }
}
