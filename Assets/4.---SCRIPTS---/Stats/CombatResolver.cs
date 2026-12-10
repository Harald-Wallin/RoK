using UnityEngine;

public static class CombatResolver
{
    // =====================================================
    // POWER
    // =====================================================

    public static float GetSpellDamagePower(
        CharacterStats caster)
    {
        if (caster == null)
            return 0f;

        return Mathf.Max(
            0f,
            caster.GetStat(StatType.SpellPower) +
            caster.GetStat(StatType.SpellDamage));
    }

    public static float GetHealingPower(
        CharacterStats caster)
    {
        if (caster == null)
            return 0f;

        return Mathf.Max(
            0f,
            caster.GetStat(StatType.SpellPower) +
            caster.GetStat(StatType.HealingPower));
    }

    // =====================================================
    // FULL DAMAGE RESOLUTION
    // =====================================================

    public static int DealDamage(
        CharacterStats attacker,
        CharacterStats target,
        int baseDamage,
        DamageType damageType = DamageType.Physical)
    {
        return DealDamage(
            DamageSourceContext.FromDirectSource(attacker),
            target,
            baseDamage,
            damageType);
    }

    public static int DealDamage(
        DamageSourceContext source,
        CharacterStats target,
        int baseDamage,
        DamageType damageType = DamageType.Physical)
    {
        CharacterStats attacker = source.DirectSource;

        if (attacker == null || target == null)
            return 0;

        DamageResult result;

        if (source.Ability != null &&
            source.Ability.UsesSpellStats)
        {
            result = ResolveEffectDamage(
                attacker,
                target,
                baseDamage,
                source.Ability,
                damageType,
                source);
        }
        else
        {
            result = DamageCalculator.CalculateDamage(
                baseDamage,
                attacker.GetStat(StatType.CritChance),
                attacker.GetStat(StatType.CritMultiplier),
                attacker,
                target,
                damageType,
                source);
        }

        return target.TakeDamage(result, source);
    }

    // =====================================================
    // RAW DAMAGE
    // =====================================================

    public static int DealRawDamage(
        CharacterStats attacker,
        CharacterStats target,
        int damage)
    {
        return DealRawDamage(
            DamageSourceContext.FromDirectSource(attacker),
            target,
            damage);
    }

    public static int DealRawDamage(
        DamageSourceContext source,
        CharacterStats target,
        int damage)
    {
        if (target == null)
            return 0;

        return target.TakeRawDamage(damage, source);
    }

    // =====================================================
    // HIT CHANCE
    // =====================================================

    public static bool RollHit(
        CharacterStats attacker,
        CharacterStats target)
    {
        return RollHit(attacker, target, false);
    }

    public static bool RollHit(
        CharacterStats attacker,
        CharacterStats target,
        bool useSpellStats)
    {
        if (attacker == null || target == null)
            return false;

        StatType hitStat = useSpellStats
            ? StatType.SpellHitChance
            : StatType.HitChance;

        float hitChance = attacker.GetStat(hitStat);

        int levelDifference =
            GetLevel(target) - GetLevel(attacker);

        hitChance -= levelDifference * 0.07f;
        hitChance = Mathf.Clamp01(hitChance);

        if (hitChance <= 0f)
            return false;

        if (hitChance >= 1f)
            return true;

        return Random.value < hitChance;
    }

    // =====================================================
    // DODGE
    // =====================================================

    public static bool RollDodge(
        CharacterStats attacker,
        CharacterStats target)
    {
        if (attacker == null || target == null)
            return false;

        float evasion = target.GetStat(StatType.Evasion);

        int levelDifference =
            GetLevel(target) - GetLevel(attacker);

        evasion += levelDifference * 0.02f;
        evasion = Mathf.Clamp01(evasion);

        return Random.value <= evasion;
    }

    // =====================================================
    // DAMAGE AFTER SUCCESSFUL HIT
    // =====================================================

    public static DamageResult ResolveDamageAfterSuccessfulHit(
        CharacterStats attacker,
        CharacterStats target,
        int baseDamage,
        AbilityData ability,
        DamageType damageType = DamageType.Physical,
        DamageSourceContext? sourceContext = null,
        bool applyDefaultDamageVariance = true)
    {
        if (attacker == null || target == null)
            return default;

        bool useSpellStats =
            ability != null && ability.UsesSpellStats;

        StatType criticalChanceStat = useSpellStats
            ? StatType.SpellCritChance
            : StatType.CritChance;

        StatType criticalMultiplierStat = useSpellStats
            ? StatType.SpellCritMultiplier
            : StatType.CritMultiplier;

        bool canCrit = ability == null || ability.canCrit;

        return DamageCalculator.CalculateDamageAfterSuccessfulHit(
            baseDamage,
            attacker.GetStat(criticalChanceStat),
            attacker.GetStat(criticalMultiplierStat),
            attacker,
            target,
            canCrit,
            damageType,
            sourceContext,
            applyDefaultDamageVariance);
    }

    // =====================================================
    // STANDALONE EFFECT DAMAGE
    // =====================================================

    public static DamageResult ResolveEffectDamage(
        CharacterStats attacker,
        CharacterStats target,
        int baseDamage,
        AbilityData ability,
        DamageType damageType = DamageType.Physical,
        DamageSourceContext? sourceContext = null)
    {
        if (attacker == null || target == null)
            return default;

        bool useSpellStats =
            ability != null && ability.UsesSpellStats;

        bool shouldRollHit =
            ability != null &&
            ability.canMiss &&
            !ability.alwaysHits;

        if (shouldRollHit)
        {
            if (!RollHit(attacker, target, useSpellStats))
            {
                return new DamageResult
                {
                    damageType = damageType,
                    isMiss = true
                };
            }

            if (!useSpellStats && RollDodge(attacker, target))
            {
                return new DamageResult
                {
                    damageType = damageType,
                    isEvaded = true
                };
            }
        }

        return ResolveDamageAfterSuccessfulHit(
            attacker,
            target,
            baseDamage,
            ability,
            damageType,
            sourceContext);
    }

    // =====================================================
    // LEGACY ABILITY HIT
    // =====================================================

    public static DamageResult ResolveAbilityHit(
        CharacterStats attacker,
        CharacterStats target,
        int baseDamage,
        DamageType damageType = DamageType.Physical)
    {
        if (attacker == null || target == null)
            return default;

        return DamageCalculator.CalculateDamage(
            baseDamage,
            attacker.GetStat(StatType.CritChance),
            attacker.GetStat(StatType.CritMultiplier),
            attacker,
            target,
            damageType);
    }

    private static int GetLevel(CharacterStats stats)
    {
        return stats != null ? stats.level : 1;
    }
}