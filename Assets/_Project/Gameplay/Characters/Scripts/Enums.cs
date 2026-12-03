namespace SG {
    // В туториале рядом лежит пустой класс Enums : MonoBehaviour — он не нужен, файл хранит только перечисления
    public enum WeaponType
    {
        PyromancyCaster,
        FaithCaster,
        SpellCaster,
        StraightSword,
        Shield,
        // Нет в туториале: кулаки. Без него Unarmed пришлось бы считать мечом, и пустая рука била бы мечом.
        Unarmed,
        // В туториале Bow стоит после Shield. Здесь он в конце: Unity хранит тип оружия числом,
        // и вставка в середину сдвинула бы типы у уже настроенного оружия.
        Bow,
        // В туториале SmallShield стоит перед Shield — по той же причине он в конце
        SmallShield
    }

    // EP105: тип текущей атаки — от него зависит множитель урона
    public enum AttackType
    {
        light,
        heavy
    }

    // EP110: чем атакует действие ИИ
    public enum AIAttackActionType
    {
        meleeAttackAction,
        magicAttackAction,
        rangedAttackAction
    }

    // EP127: тип урона, который меняет эффект (кольцо, баф)
    public enum DamageType
    {
        Physical,
        Fire
    }

    // EP133: тип частиц эффекта — по нему частицы снимаются, когда эффект закончился
    public enum EffectParticleType
    {
        Poison
    }
}
