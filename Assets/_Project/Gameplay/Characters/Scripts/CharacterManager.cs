using UnityEngine;

namespace SG {
    public class CharacterManager : MonoBehaviour
    {
        public Transform lockOnTransform;

        // EP110–111: действия оружия выполняет и ИИ, поэтому они работают с любым персонажем через общие менеджеры.
        // В туториале ссылки ищутся в Awake; здесь — при первом обращении (у PlayerManager и EnemyManager свои Awake).
        CharacterAnimatorManager _characterAnimatorManager;
        CharacterStatsManager _characterStatsManager;
        CharacterCombatManager _characterCombatManager;
        CharacterInventoryManager _characterInventoryManager;
        CharacterWeaponSlotManager _characterWeaponSlotManager;
        CharacterEffectsManager _characterEffectsManager;

        public CharacterAnimatorManager characterAnimatorManager
        {
            get { if (_characterAnimatorManager == null) _characterAnimatorManager = GetComponentInChildren<CharacterAnimatorManager>(); return _characterAnimatorManager; }
        }

        public CharacterStatsManager characterStatsManager
        {
            get { if (_characterStatsManager == null) _characterStatsManager = GetComponent<CharacterStatsManager>(); return _characterStatsManager; }
        }

        public CharacterCombatManager characterCombatManager
        {
            get { if (_characterCombatManager == null) _characterCombatManager = GetComponent<CharacterCombatManager>(); return _characterCombatManager; }
        }

        public CharacterInventoryManager characterInventoryManager
        {
            get { if (_characterInventoryManager == null) _characterInventoryManager = GetComponent<CharacterInventoryManager>(); return _characterInventoryManager; }
        }

        public CharacterWeaponSlotManager characterWeaponSlotManager
        {
            get { if (_characterWeaponSlotManager == null) _characterWeaponSlotManager = GetComponentInChildren<CharacterWeaponSlotManager>(); return _characterWeaponSlotManager; }
        }

        public CharacterEffectsManager characterEffectsManager
        {
            get { if (_characterEffectsManager == null) _characterEffectsManager = GetComponent<CharacterEffectsManager>(); return _characterEffectsManager; }
        }

        // В туториале isInteracting объявлен в базовом классе
        [Header("Interaction")]
        public bool isInteracting;

        [Header("Combat Flags")]
        public bool canDoCombo;
        public bool isInvulnerable;
        public bool isUsingRightHand;
        public bool isUsingLeftHand;
        // EP115: персонаж замахивается (атака начата, удар ещё не нанесён)
        public bool isAttacking;
        public bool isPerformingFullyChargedAttack;
        public bool isBlocking;
        // EP139: атаку можно прервать кувырком (после того, как удар нанесён)
        public bool canRoll = true;

        [Header("Movement Flags")]
        public bool canRotate;
        public bool isSprinting;
        public bool isInAir;
        public bool isGrounded;
        public bool isRotatingWithRootMotion;

        // Какой рукой сейчас действует персонаж: от этого зависят коллайдер удара и звук взмаха
        public virtual void UpdateWhichHandCharacterIsUsing(bool usingRightHand)
        {
            if (usingRightHand)
            {
                isUsingLeftHand = false;
                isUsingRightHand = true;
            }
            else
            {
                isUsingLeftHand = true;
                isUsingRightHand = false;
            }
        }
    }
}
