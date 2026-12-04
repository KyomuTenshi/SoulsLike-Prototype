using UnityEngine;

namespace SG {
    public class PlayerEffectsManager : CharacterEffectsManager
    {
        PlayerStatsManager playerStats;
        PlayerWeaponSlotManager weaponSlotManager;
        Animator animator;


        public GameObject currentParticleFX; // Частицы текущего эффекта (глоток из фляги)
        public GameObject instantiatedFXModel;
        public int amountToBeHealed;

        [Header("Recovery FX")]
        public float recoveryFXScale = 0.6f;
        public float recoveryFXLifetime = 1.5f;

        bool isDrinking;
        GameObject flaskModelToSpawn;
        GameObject weaponOnBack; // Меч правой руки, спрятанный на время глотка.

        // Бомба в руке перед броском (в туториале — instantiatedFXModel)
        GameObject heldBombModel;
        GameObject hiddenRightWeapon;
        bool isHoldingBomb;

        protected override void Awake()
        {
            base.Awake();
            playerStats = GetComponent<PlayerStatsManager>();
            weaponSlotManager = GetComponentInChildren<PlayerWeaponSlotManager>();
            animator = GetComponentInChildren<Animator>();

            // Шкалы ищутся и выключенными: они прячут себя в Start
        }

        // Есть ли в правой руке видимое оружие (у кулаков и пиромантического огня модель пустая).
        public bool HasWeaponInRightHand()
        {
            GameObject model = weaponSlotManager.rightHandSlot.currentWeaponModel;
            return model != null && model.activeSelf && model.GetComponentInChildren<Renderer>() != null;
        }

        // armed = true: сначала играет Sheathe Weapon, фляга появится, когда меч окажется за спиной
        // (событие MoveWeaponToBack). Без оружия фляга сразу в руке.
        public void StartDrinking(FlaskItem flask, bool armed)
        {
            StartConsuming(flask.itemModel, flask.recoveryFX, flask.healthRecoverAmount, armed);
        }

        private void StartConsuming(GameObject model, GameObject particleFX, int heal, bool armed)
        {
            isDrinking = true;
            currentParticleFX = particleFX;
            amountToBeHealed = heal;
            flaskModelToSpawn = model;

            if (!armed)
                SpawnFlaskInHand();
        }

        private void SpawnFlaskInHand()
        {
            if (flaskModelToSpawn == null || instantiatedFXModel != null)
                return;

            instantiatedFXModel = Instantiate(flaskModelToSpawn, RightHandParent());
            instantiatedFXModel.transform.localPosition = Vector3.zero;
            instantiatedFXModel.transform.localRotation = Quaternion.identity;
        }

        // Событие клипа Sword_Exit (Sheathe Weapon): рука у спины — меч уходит за спину, в руке появляется фляга.
        public void MoveWeaponToBack()
        {
            if (!isDrinking)
                return;

            // Слота на спине в этом проекте нет: меч на время глотка прячется
            GameObject model = weaponSlotManager.rightHandSlot.currentWeaponModel;

            if (model != null && weaponOnBack == null)
            {
                model.SetActive(false);
                weaponOnBack = model;
            }

            SpawnFlaskInHand();
        }

        // Событие клипа Drink: глоток сделан. Фляга исчезает, меч пока остаётся за спиной.
        public void HealPlayerFromEffect()
        {
            if (!isDrinking)
                return;

            if (amountToBeHealed > 0)
                playerStats.HealPlayer(amountToBeHealed);

            amountToBeHealed = 0;

            if (currentParticleFX != null)
            {
                GameObject healParticles = SpellFX.Spawn(currentParticleFX, playerStats.transform.position,
                    playerStats.transform.rotation, playerStats.transform, recoveryFXScale);
                Destroy(healParticles, recoveryFXLifetime);
            }

            DestroyFlask();

            // Без оружия глоток на этом закончен. С оружием — ждём Draw Weapon.
            if (weaponOnBack == null)
                isDrinking = false;
        }

        // Событие клипа Sword_Enter (Draw Weapon): рука у спины — меч возвращается в руку.
        public void MoveWeaponToHand()
        {
            ReturnWeaponToHand();
            isDrinking = false;
        }

        // Глоток прервали (урон, ролл): фляга убирается, меч сразу в руке, лечения нет.
        // В туториале фляга оставалась в руке, а меч — спрятанным.
        public void CancelDrinking()
        {
            if (!isDrinking)
                return;

            DestroyFlask();
            ReturnWeaponToHand();
            amountToBeHealed = 0;
            isDrinking = false;
        }

        private void Update()
        {
            // Страховка: цепочка анимаций закончилась (isInteracting сброшен в Empty), а событие не сработало.
            if (isDrinking && animator != null && animator.GetBool(AnimatorParams.IsInteracting) == false)
                CancelDrinking();

            // Бросок прервали (удар, ролл): бомба исчезает, меч снова в руке
            if (isHoldingBomb && animator != null && animator.GetBool(AnimatorParams.IsInteracting) == false)
                ReleaseHeldBomb();
        }

        // Бомба в правой руке на время замаха. Меч на это время прячется.
        public void StartHoldingBomb(GameObject bombModel)
        {
            ReleaseHeldBomb();

            GameObject weapon = weaponSlotManager.rightHandSlot.currentWeaponModel;

            if (weapon != null && weapon.activeSelf)
            {
                weapon.SetActive(false);
                hiddenRightWeapon = weapon;
            }

            if (bombModel != null)
            {
                heldBombModel = Instantiate(bombModel, RightHandParent());
                heldBombModel.transform.localPosition = Vector3.zero;
                heldBombModel.transform.localRotation = Quaternion.identity;
            }

            isHoldingBomb = true;
        }

        // Бомба покидает руку (брошена или бросок прерван). false — бомбы в руке не было.
        public bool ReleaseHeldBomb()
        {
            if (!isHoldingBomb)
                return false;

            if (heldBombModel != null)
                Destroy(heldBombModel);

            heldBombModel = null;

            // Если за это время оружие сменилось, старая модель уже удалена
            if (hiddenRightWeapon != null && hiddenRightWeapon == weaponSlotManager.rightHandSlot.currentWeaponModel)
                hiddenRightWeapon.SetActive(true);

            hiddenRightWeapon = null;
            isHoldingBomb = false;
            return true;
        }

        private void DestroyFlask()
        {
            if (instantiatedFXModel != null)
                Destroy(instantiatedFXModel);

            instantiatedFXModel = null;
        }

        private void ReturnWeaponToHand()
        {
            if (weaponOnBack == null)
                return;

            // Если пока меч был за спиной, оружие сменилось, старая модель уже удалена.
            if (weaponOnBack == weaponSlotManager.rightHandSlot.currentWeaponModel)
                weaponOnBack.SetActive(true);

            weaponOnBack = null;
        }

        private Transform RightHandParent()
        {
            WeaponHolderSlot rightHandSlot = weaponSlotManager.rightHandSlot;
            return rightHandSlot.parentOverride != null ? rightHandSlot.parentOverride : rightHandSlot.transform;
        }
    }
}
