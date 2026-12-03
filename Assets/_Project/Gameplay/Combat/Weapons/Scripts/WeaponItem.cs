using UnityEngine;
using UnityEngine.Serialization;

namespace SG {
    [CreateAssetMenu(fileName = "New Weapon", menuName = "Items/Weapon")]
    public class WeaponItem : Item
    {
        public GameObject weaponPrefab;
        public bool isUnarmed;

        // Контроллер-заменитель: подменяет клипы базового Animator Controller анимациями этого оружия
        // (бег с мечом, свои удары и т.д.). Пусто — остаётся текущий контроллер.
        [Header("Animator Replacer")]
        public AnimatorOverrideController weaponController;
        [FormerlySerializedAs("left_hand_idle")]
        public string offHandIdleAnimation = "Left_Arm_Idle_01";

        // Нет в туториале: у автора поза руки с оружием приходит из клипов бега контроллера-заменителя.
        // В наших паках нет бега с мечом / двуручного бега, поэтому поза остаётся наложением на слое руки.
        [FormerlySerializedAs("right_hand_idle")]
        [FormerlySerializedAs("rigth_hand_idle")]
        public string mainHandIdleAnimation = "Right_Arm_Idle_01";
        [FormerlySerializedAs("th_idle")]
        public string twoHandIdleAnimation = "TH_Idle";

        [Header("Weapon Type")]
        public WeaponType weaponType;

        // EP131: можно ли наложить на оружие баф (смолу). В туториале — поле нового класса MeleeWeaponItem
        [Header("Buff")]
        public bool canBeBuffed;

        [Header("Damage")]
        [FormerlySerializedAs("baseDamage")]
        public int physicalDamage = 25;
        public int fireDamage;
        public int criticalDamageMultiplier = 4;

        // EP105: множители урона по типу атаки (лёгкая / тяжёлая, в том числе заряженная и в прыжке)
        [Header("Damage Modifiers")]
        public float lightAttackDamageModifier = 1;
        public float heavyAttackDamageModifier = 1.5f;
        // EP107: насколько удар этим оружием пробивает блок (множитель урона по стамине блокирующего)
        public float guardBreakModifier = 1;

        [Header("Poise")]
        // Сколько стойкости снимает удар этим оружием
        public float poiseBreak;
        // Сколько стойкости даёт атака этим оружием (будет использоваться позже)
        public float offensivePoiseBonus;

        [Header("Absorption")]
        [Tooltip("Сколько процентов физического урона поглощает блок этим оружием")]
        [FormerlySerializedAs("physicalDamageAbsorption")]
        public float physicalBlockingDamageAbsorption;
        [FormerlySerializedAs("fireDamageAbsorption")]
        public float fireBlockingDamageAbsorption;

        // EP107: устойчивость блока — сколько процентов удара по стамине гасит это оружие
        [Header("Stability")]
        public int stability = 67;

        [Header("Stamina Costs")]
        [FormerlySerializedAs("baseStamina")]
        public int baseStaminaCost;
        [FormerlySerializedAs("lightAttackMultiplier")]
        public float lightAttackStaminaMultiplier;
        [FormerlySerializedAs("heavyAttackMultiplier")]
        public float heavyAttackStaminaMultiplier;

        // Что оружие делает по каждой кнопке (tap — нажатие, hold — удержание). Пусто — кнопка ничего не делает.
        // RB — ЛКМ, RT — ПКМ, LB — левый Ctrl, LT — R.
        // EP102: отдельные наборы для одной руки (oh_) и для двуручного хвата (th_)
        [Header("One Handed Item Actions")]
        [FormerlySerializedAs("hold_RB_Action")] public ItemAction oh_hold_RB_Action;
        [FormerlySerializedAs("tap_RB_Action")] public ItemAction oh_tap_RB_Action;
        [FormerlySerializedAs("tap_LB_Action")] public ItemAction oh_tap_LB_Action;
        [FormerlySerializedAs("hold_LB_Action")] public ItemAction oh_hold_LB_Action;
        [FormerlySerializedAs("tap_RT_Action")] public ItemAction oh_tap_RT_Action;
        [FormerlySerializedAs("hold_RT_Action")] public ItemAction oh_hold_RT_Action;
        [FormerlySerializedAs("tap_LT_Action")] public ItemAction oh_tap_LT_Action;
        [FormerlySerializedAs("hold_LT_Action")] public ItemAction oh_hold_LT_Action;

        [Header("Two Handed Item Actions")]
        public ItemAction th_hold_RB_Action;
        public ItemAction th_tap_RB_Action;
        public ItemAction th_tap_LB_Action;
        public ItemAction th_hold_LB_Action;
        public ItemAction th_tap_RT_Action;
        public ItemAction th_hold_RT_Action;
        public ItemAction th_tap_LT_Action;
        public ItemAction th_hold_LT_Action;

        // EP103: звук взмаха (случайный, без повтора подряд)
        [Header("Sound FX")]
        public AudioClip[] weaponWhooshes;
    }
}
