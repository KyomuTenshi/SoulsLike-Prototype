using UnityEngine;

namespace SG {
    public class WeaponHolderSlot : MonoBehaviour
    {
        public Transform parentOverride;
        // Щит (WeaponType.Shield) крепится не в кулак, а на предплечье — точка задаётся этим полем
        public Transform shieldOverride;
        public WeaponItem currentWeapon;
        public bool isLeftHandSlot;
        public bool isRightHandSlot;
        public bool isBackSlot;

        public GameObject currentWeaponModel;

        public void UnloadWeapon()
        {
            if (currentWeaponModel != null)
            {
                currentWeaponModel.SetActive(false);
            }
        }

        public void UnloadWeaponAndDestroy()
        {
            if (currentWeaponModel != null)
            {
                Destroy(currentWeaponModel);
            }
        }

        public void LoadWeaponModel(WeaponItem weaponItem)
        {
            UnloadWeaponAndDestroy();

            if (weaponItem == null)
            {
                UnloadWeapon();
                return;
            }

            GameObject model = Instantiate(weaponItem.weaponPrefab) as GameObject;
            if (model != null)
            {
                if (shieldOverride != null && weaponItem.weaponType == WeaponType.Shield)
                {
                    model.transform.parent = shieldOverride;
                }
                else if (parentOverride != null)
                {
                    model.transform.parent = parentOverride;
                }
                else
                {
                    model.transform.parent = this.transform;
                }

                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;
            }

            currentWeaponModel = model;

            // Шлейф клинка в стиле NieR — только у оружия в правой руке игрока (у врагов в NieR шлейфа нет)
            if (model != null && isRightHandSlot && GetComponentInParent<PlayerManager>() != null && model.GetComponent<NieRWeaponTrail>() == null)
                model.AddComponent<NieRWeaponTrail>();

            // EP136: CharacterController персонажа не должен упираться в коллайдеры модели оружия в руке
            CharacterLocomotionManager locomotion = GetComponentInParent<CharacterLocomotionManager>();
            if (locomotion != null)
                locomotion.IgnoreCollisionsWith(model);
        }
    }
}
