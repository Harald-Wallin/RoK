public enum StatType
{
    // ---------- PRIMARY ----------
    Strength = 0,
    Swiftness = 1,
    Armor = 2,
    Health = 3,

    // ---------- DERIVED ----------
    MaxHP = 4,

    BaseMeleeDamage = 5,
    BaseRangedDamage = 6,
    BaseMagicDamage = 7,

    WeaponDamage = 8,

    AttackPower = 9,
    RangedPower = 10,
    SpellPower = 11,

    DamageReduction = 12,

    AttackSpeed = 13,
    Haste = 14,
    MovementSpeed = 15,

    HitChance = 16,
    CritChance = 17,
    CritMultiplier = 18,

    Evasion = 19,

    BlockChance = 20,
    BlockValue = 21,

    // ---------- ADDITIONAL COMBAT ----------
    LifeSteal = 22,
    MeleeLifeSteal = 23,
    RangedLifeSteal = 24,
    MagicLifeSteal = 25,

    DamageReflection = 26,
    MeleeReflection = 27,
    RangedReflection = 28,
    MagicReflection = 29,

    // ---------- MAGIC ----------
    Spirit = 30,

    SpellDamage = 31,
    HealingPower = 32,

    SpellCritChance = 33,
    SpellCritMultiplier = 34,

    HealingCritChance = 35,
    HealingCritMultiplier = 36,

    SpellHitChance = 37,

    MaxSpellmarks = 38,
    SpellmarksRegeneration = 39,

    BaseSpellmarks = 40

    // Append new stats below. Keep existing numeric values.
}