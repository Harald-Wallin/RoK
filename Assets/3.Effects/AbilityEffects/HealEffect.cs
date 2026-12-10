using UnityEngine;

[CreateAssetMenu(menuName = "RPG/Effects/Heal")]
public sealed class HealEffect : AbilityEffect
{
    [Header("Healing")]

    [SerializeField, Min(0)]
    private int flatHealing;

    [SerializeField]
    private HealScalingEntry[] scaling;

    [SerializeField, Range(0f, 1f)]
    [Tooltip(
        "Adds a percentage of the target's maximum health. " +
        "0.1 means 10%.")]
    private float targetMaximumHealthPercentage;

    [Header("Spell Scaling")]

    [SerializeField, Min(0f)]
    [Tooltip(
        "Adds (Spellpower + Healing Power) multiplied by this value. " +
        "1 means 100%. Leave at 0 to disable this contribution.")]
    private float healingPowerCoefficient;

    [Header("Charge")]

    [SerializeField]
    private bool scalesWithCharge;

    [SerializeField, Min(0f)]
    private float minimumChargeMultiplier = 0.25f;

    public int CalculateHealing(
        CharacterStats caster,
        CharacterStats target,
        float chargeProgress = 1f)
    {
        float healing = Mathf.Max(0, flatHealing);

        if (scaling != null)
        {
            foreach (HealScalingEntry entry in scaling)
            {
                if (entry != null)
                    healing += entry.Evaluate(caster);
            }
        }

        healing +=
            CombatResolver.GetHealingPower(caster) *
            Mathf.Max(0f, healingPowerCoefficient);

        if (target != null &&
            targetMaximumHealthPercentage > 0f)
        {
            healing +=
                target.GetMaxHP() *
                targetMaximumHealthPercentage;
        }

        if (scalesWithCharge)
        {
            float chargeMultiplier = Mathf.Lerp(
                Mathf.Max(0f, minimumChargeMultiplier),
                1f,
                Mathf.Clamp01(chargeProgress));

            healing *= chargeMultiplier;
        }

        return Mathf.Max(0, Mathf.RoundToInt(healing));
    }

    public override void Execute(
        AbilityEffectExecutionContext context)
    {
        if (context == null ||
            context.Caster == null ||
            context.Target == null ||
            !context.TargetWasSuccessful)
        {
            return;
        }

        int healing = CalculateHealing(
            context.Caster,
            context.Target,
            context.ChargeProgress);

        if (healing <= 0)
            return;

        bool canCrit =
            context.Ability.UsesSpellStats &&
            context.Ability.canCrit;

        context.Target.ApplyHealing(
            context.Caster,
            healing,
            canCrit,
            context.Caster.GetStat(StatType.HealingCritChance),
            context.Caster.GetStat(StatType.HealingCritMultiplier));
    }

    public override string GetTooltipText(
        CharacterStats caster)
    {
        // Exclude the target-dependent contribution here,
        // because it is described separately below.
        int healing = CalculateHealing(caster, null);

        if (targetMaximumHealthPercentage > 0f)
        {
            float percentage =
                targetMaximumHealthPercentage * 100f;

            return
                $"Heals for approximately {healing} plus " +
                $"{percentage:0.#}% of maximum health";
        }

        return $"Heals for approximately {healing}";
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();

        flatHealing = Mathf.Max(0, flatHealing);

        healingPowerCoefficient =
            Mathf.Max(0f, healingPowerCoefficient);

        targetMaximumHealthPercentage =
            Mathf.Clamp01(targetMaximumHealthPercentage);

        minimumChargeMultiplier =
            Mathf.Max(0f, minimumChargeMultiplier);
    }
#endif
}