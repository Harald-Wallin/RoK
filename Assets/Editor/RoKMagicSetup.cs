#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class RoKMagicSetup
{
    private const string MenuPath =
        "Tools/RoK/Setup Magic Foundation";

    private const string DefinitionFolder =
        "Assets/Resources/Stats/Magic";

    [MenuItem(MenuPath)]
    private static void Install()
    {
        StatDatabase database = StatDatabase.Instance;

        StatScalingProfile profile =
            Resources.Load<StatScalingProfile>(
                "Stats/StatScalingProfile");

        if (profile == null)
        {
            profile = Resources.Load<StatScalingProfile>(
                "StatScalingProfile");
        }

        if (database == null || profile == null)
        {
            Debug.LogError(
                "Magic setup requires the existing StatDatabase " +
                "and StatScalingProfile in Resources.");
            return;
        }

        EnsureFolder(DefinitionFolder);

        EnsureStat(
            database,
            StatType.Spirit,
            "Spirit",
            StatKind.Primary,
            5f,
            StatDisplayFormat.Number,
            "Increases Spellpower, maximum Spellmarks " +
            "and Spellmarks regeneration.",
            StatCategory.Primary);

        EnsureStat(
            database,
            StatType.SpellPower,
            "Spellpower",
            StatKind.Derived,
            0f,
            StatDisplayFormat.Decimal,
            "Shared power used by spell damage and healing.",
            StatCategory.Offensive,
            StatCategory.Utility);

        EnsureStat(
            database,
            StatType.SpellDamage,
            "Spell Damage",
            StatKind.Primary,
            0f,
            StatDisplayFormat.Decimal,
            "Additional power used by damaging spells.",
            StatCategory.Offensive,
            StatCategory.Secondary);

        EnsureStat(
            database,
            StatType.HealingPower,
            "Healing Power",
            StatKind.Primary,
            0f,
            StatDisplayFormat.Decimal,
            "Additional power used by healing abilities.",
            StatCategory.Utility,
            StatCategory.Secondary);

        EnsureStat(
            database,
            StatType.SpellCritChance,
            "Spell Critical Chance",
            StatKind.Primary,
            0f,
            StatDisplayFormat.Percentage,
            "Chance for eligible spell damage to critically strike.",
            StatCategory.Offensive,
            StatCategory.Secondary);

        EnsureStat(
            database,
            StatType.SpellCritMultiplier,
            "Spell Critical Damage",
            StatKind.Primary,
            1.5f,
            StatDisplayFormat.Percentage,
            "Damage multiplier for critical spells. " +
            "150% means 1.5 times normal damage.",
            StatCategory.Offensive,
            StatCategory.Secondary);

        EnsureStat(
            database,
            StatType.HealingCritChance,
            "Healing Critical Chance",
            StatKind.Primary,
            0f,
            StatDisplayFormat.Percentage,
            "Chance for eligible healing to critically succeed.",
            StatCategory.Utility,
            StatCategory.Secondary);

        EnsureStat(
            database,
            StatType.HealingCritMultiplier,
            "Critical Healing",
            StatKind.Primary,
            1.5f,
            StatDisplayFormat.Percentage,
            "Healing multiplier for critical heals. " +
            "150% means 1.5 times normal healing.",
            StatCategory.Utility,
            StatCategory.Secondary);

        EnsureStat(
            database,
            StatType.SpellHitChance,
            "Spell Hit Chance",
            StatKind.Primary,
            1f,
            StatDisplayFormat.Percentage,
            "Base chance for offensive spells to hit, " +
            "before target-dependent adjustments.",
            StatCategory.Offensive,
            StatCategory.Secondary);

        EnsureStat(
            database,
            StatType.MaxSpellmarks,
            "Maximum Spellmarks",
            StatKind.Derived,
            30f,
            StatDisplayFormat.Number,
            "Maximum amount of Spellmarks.",
            StatCategory.Utility,
            StatCategory.Secondary);

        EnsureStat(
            database,
            StatType.SpellmarksRegeneration,
            "Spellmarks Regeneration",
            StatKind.Derived,
            0f,
            StatDisplayFormat.Decimal,
            "Spellmarks restored per second while alive.",
            StatCategory.Utility,
            StatCategory.Secondary);

        EnsureSpiritScaling(profile);

        AssetDatabase.SaveAssets();

        Selection.activeObject = database;
        EditorGUIUtility.PingObject(database);

        Debug.Log(
            "Magic foundation installed. " +
            "Spirit grants 0.68 Spellpower, " +
            "9 maximum Spellmarks and " +
            "0.1 Spellmarks regeneration per point.",
            database);
    }

    [MenuItem(MenuPath, true)]
    private static bool CanInstall()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    private static void EnsureStat(
        StatDatabase database,
        StatType type,
        string displayName,
        StatKind kind,
        float defaultValue,
        StatDisplayFormat format,
        string description,
        params StatCategory[] categories)
    {
        StatDefinition definition =
            database.GetDefinition(type);

        if (definition != null)
        {
            ValidateKind(definition, kind);
            return;
        }

        string[] guids =
            AssetDatabase.FindAssets("t:StatDefinition");

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            StatDefinition candidate =
                AssetDatabase.LoadAssetAtPath<StatDefinition>(
                    path);

            if (candidate == null || candidate.stat != type)
                continue;

            ValidateKind(candidate, kind);
            definition = candidate;
            break;
        }

        if (definition == null)
        {
            definition =
                ScriptableObject.CreateInstance<StatDefinition>();

            definition.stat = type;
            definition.displayName = displayName;
            definition.kind = kind;
            definition.defaultValue = defaultValue;
            definition.displayFormat = format;
            definition.editable = kind == StatKind.Primary;
            definition.visible = true;

            using (SerializedObject serialized = new(definition))
            {
                serialized.FindProperty("description")
                    .stringValue = description;

                serialized.FindProperty("displayOrder")
                    .intValue = (int)type;

                SerializedProperty categoryList =
                    serialized.FindProperty("categories");

                categoryList.arraySize = categories.Length;

                for (int i = 0; i < categories.Length; i++)
                {
                    categoryList.GetArrayElementAtIndex(i)
                        .intValue = (int)categories[i];
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{DefinitionFolder}/{type}Definition.asset");

            AssetDatabase.CreateAsset(definition, path);
        }

        Undo.RecordObject(database, "Register Magic Stat");

        using (SerializedObject serialized = new(database))
        {
            SerializedProperty list =
                serialized.FindProperty("stats");

            int index = list.arraySize;
            list.arraySize++;

            list.GetArrayElementAtIndex(index)
                .objectReferenceValue = definition;

            serialized.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(database);
    }

    private static void ValidateKind(
        StatDefinition definition,
        StatKind expectedKind)
    {
        if (definition.kind == expectedKind)
            return;

        throw new InvalidOperationException(
            $"The existing definition for {definition.stat} " +
            $"uses {definition.kind}, but magic setup expects " +
            $"{expectedKind}. No automatic conversion was made.");
    }

    private static void EnsureSpiritScaling(
        StatScalingProfile profile)
    {
        Undo.RecordObject(profile, "Configure Spirit Scaling");

        profile.rules ??= new List<StatScalingRule>();

        StatScalingRule rule = profile.rules.Find(
            candidate =>
                candidate != null &&
                candidate.source == StatType.Spirit);

        if (rule == null)
        {
            rule = new StatScalingRule
            {
                source = StatType.Spirit
            };

            profile.rules.Add(rule);
        }

        rule.outputs ??= new List<StatScalingOutput>();

        EnsureOutput(rule, StatType.SpellPower, 0.68f);
        EnsureOutput(rule, StatType.MaxSpellmarks, 9f);
        EnsureOutput(rule, StatType.SpellmarksRegeneration, 0.1f);

        EditorUtility.SetDirty(profile);
    }

    private static void EnsureOutput(
        StatScalingRule rule,
        StatType stat,
        float value)
    {
        bool exists = rule.outputs.Exists(
            output => output != null && output.stat == stat);

        if (exists)
            return;

        rule.outputs.Add(new StatScalingOutput
        {
            stat = stat,
            value = value
        });
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        int separator = path.LastIndexOf('/');

        string parent = path.Substring(0, separator);
        string folderName = path.Substring(separator + 1);

        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}

#endif
