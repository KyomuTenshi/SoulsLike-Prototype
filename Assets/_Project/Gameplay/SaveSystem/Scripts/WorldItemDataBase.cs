using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SG {
    // EP124: все предметы, которые могут попасть в сохранение. По ID из файла находится сам предмет.
    // Список заполняет Tools → Souls Prototype → Build World (в туториале — вручную в инспекторе).
    public class WorldItemDataBase : MonoBehaviour
    {
        public static WorldItemDataBase Instance;

        public List<WeaponItem> weaponItems = new List<WeaponItem>();

        private void Awake()
        {
            if (Instance == null || Instance == this)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public WeaponItem GetWeaponItemByID(int weaponID)
        {
            return weaponItems.FirstOrDefault(weapon => weapon != null && weapon.itemID == weaponID);
        }
    }
}
