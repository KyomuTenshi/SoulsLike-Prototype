using UnityEngine;

namespace SG {
    public class PlayerEffectsManager : CharacterEffectsManager
    {
        PlayerStatsManager playerStats;
        PlayerWeaponSlotManager weaponSlotManager;
        Animator animator;

        PoisonBuildUpBar poisonBuildUpBar;
        PoisonAmountBar poisonAmountBar;

        public GameObject currentParticleFX; // The particles that will play of the current effect that is effecting the player (drinking estus, poison ect)
        public GameObject instantiatedFXModel;
        public int amountToBeHealed;

        [Header("Recovery FX")]
        public float recoveryFXScale = 0.6f;
        public float recoveryFXLifetime = 1.5f;

        bool isDrinking;
        bool curePoisonOnConsume; // Предмет снимает отравление в момент, когда его съели (событие клипа Drink)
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
            poisonBuildUpBar = FindFirstObjectByType<PoisonBuildUpBar>(FindObjectsInactive.Include);
            poisonAmountBar = FindFirstObjectByType<PoisonAmountBar>(FindObjectsInactive.Include);
        }

        // EP132: шкалы на экране обновляются после тика эффектов
        protected override void UpdateEffectUI()
        {
            if (poisonBuildUpBar != null)
            {
                bool showBuildUp = poisonBuildup > 0 && !isPoisoned;

                if (poisonBuildUpBar.gameObject.activeSelf != showBuildUp)
                    poisonBuildUpBar.gameObject.SetActive(showBuildUp);

                if (showBuildUp)
                    poisonBuildUpBar.SetPoisonBuildUpAmount(Mathf.RoundToInt(poisonBuildup));
            }

            if (poisonAmountBar != null)
            {
                if (poisonAmountBar.gameObject.activeSelf != isPoisoned)
                    poisonAmountBar.gameObject.SetActive(isPoisoned);

                if (isPoisoned)
                    poisonAmountBar.SetPoisonAmount(Mathf.RoundToInt(poisonAmount));
            }
        }

        // Шкалы обновляются в FixedUpdate, а лекарство снимает яд в событии клипа — прячем их сразу
        public override void CurePoison()
        {
            base.CurePoison();

            if (poisonBuildUpBar != null)
                poisonBuildUpBar.gameObject.SetActive(false);

            if (poisonAmountBar != null)
                poisonAmountBar.gameObject.SetActive(false);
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
            StartConsuming(flask.itemModel, flask.recoveryFX, flask.healthRecoverAmount, false, armed);
        }

        // Комок мха съедается тем же движением, что и глоток из фляги: модель в руке, эффект и лечение —
        // в событии клипа Drink (HealPlayerFromEffect)
        public void StartEatingClump(ClumpConsumableItem clump, bool armed)
        {
            StartConsuming(clump.itemModel, clump.clumpConsumeFX, 0, clump.curePoison, armed);
        }

        private void StartConsuming(GameObject model, GameObject particleFX, int heal, bool curePoison, bool armed)
        {
            isDrinking = true;
            currentParticleFX = particleFX;
            amountToBeHealed = heal;
            curePoisonOnConsume = curePoison;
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

            if (curePoisonOnConsume)
                CurePoison();

            amountToBeHealed = 0;
            curePoisonOnConsume = false;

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
            curePoisonOnConsume = false;
            isDrinking = false;
        }

        private void Update()
        {
            // Страховка: цепочка анимаций закончилась (isInteracting сброшен в Empty), а событие не сработало.
            if (isDrinking && animator != null && animator.GetBool("isInteracting") == false)
                CancelDrinking();

            // Бросок прервали (удар, ролл): бомба исчезает, меч снова в руке
            if (isHoldingBomb && animator != null && animator.GetBool("isInteracting") == false)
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
