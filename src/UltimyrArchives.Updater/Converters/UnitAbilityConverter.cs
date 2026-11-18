using AngleSharp.Text;
using Magus.Common.Dota.Enums;
using Magus.Common.Dota.ModelsV2;
using Magus.Common.Dota.ModelsV2.AbilityValue;
using System.Diagnostics;
using UltimyrArchives.Updater.Extensions;
using ValveResourceFormat.Serialization.KeyValues;

namespace UltimyrArchives.Updater.Converters;

public sealed class UnitAbilityConverter(KVObject baseAbility, Dictionary<string, int> unitAbilityIds) : AbilityConverter<UnitAbility>(baseAbility)
{
    public override UnitAbility Convert(string name, KVObject ability)
    {
        var abilityType   = ability.GetEnumOrDefault("AbilityType", BaseAbility.AbilityType);
        var abilityValues = ability.GetValueOrDefault("AbilityValues", []).Select(UnitAbilityValueConverter).ToArray();

        // Most abilities default to 4 levels, and the overriden as required
        byte maxLevel = 4;
        // Most cases uses MaxLevel
        if (ability.TryGetValue("MaxLevel", out var kvLevel))
            maxLevel = kvLevel.ToByte(CultureInfo.InvariantCulture);
        // Few cases use an AbilityValue instead (Meepo ult)
        else if (abilityValues.FirstOrDefault(v => v.Name == "max_level") is { } maxLevelAbilityValue)
            maxLevel = (byte) maxLevelAbilityValue.Value.Single();
        // TODO test this isn't hit. Want to remove as 'slow'
        else if (name == "meepo_divided_we_stand")
        {
            // TODO possible test condition?
            Debug.Assert(false, "failed to match meepo_divided_we_stand MaxLevel using ability value...");
            maxLevel = 4;
        }
        // Ultimate abilities appear to set MaxLevel, unless otherwise explicitly set
        // But we check last, as previous cases have priority
        else if (abilityType is AbilityType.ABILITY_TYPE_ULTIMATE)
            maxLevel = 3;

        // TODO why not use records and then BaseEntity with { ... }??? for all models?t
        return new UnitAbility
        {
            InternalName          = name,
            Id                    = unitAbilityIds[name],
            AbilityValues         = abilityValues,
            AbilitySharedCooldown = ability.GetStringOrDefault("AbilitySharedCooldown", formatProvider: CultureInfo.InvariantCulture),
            MaxLevel              = maxLevel,

            // Enums
            AbilityType            = abilityType,
            AbilityBehavior        = ability.GetEnumOrDefault("AbilityBehavior", BaseAbility.AbilityBehavior),
            AbilityUnitDamageType  = ability.GetEnumOrDefault<AbilityUnitDamageType>("AbilityUnitDamageType"),
            AbilityUnitTargetTeam  = ability.GetEnumOrDefault<AbilityUnitTargetTeam>("AbilityUnitTargetTeam"),
            AbilityUnitTargetType  = ability.GetEnumOrDefault<AbilityUnitTargetType>("AbilityUnitTargetType"),
            AbilityUnitTargetFlags = ability.GetEnumOrDefault<AbilityUnitTargetFlags>("AbilityUnitTargetFlags"),
            SpellImmunityType      = ability.GetEnumOrDefault<SpellImmunityType>("SpellImmunityType"),
            SpellDispellableType   = ability.GetEnumOrDefault<SpellDispellableType>("SpellDispellableType"),

            // Stats
            AbilityCastRange          = ability.GetValueOrDefault("AbilityCastRange")?.ParseTextArray<float>() ?? BaseAbility.AbilityCastRange,
            AbilityOvershootCastRange = ability.GetValueOrDefault("AbilityOvershootCastRange")?.ParseTextArray<float>() ?? BaseAbility.AbilityOvershootCastRange,
            AbilityCastRangeBuffer    = ability.GetValueOrDefault("AbilityCastRangeBuffer")?.ParseTextArray<float>() ?? BaseAbility.AbilityCastRangeBuffer,
            AbilityCastPoint          = ability.GetValueOrDefault("AbilityCastPoint")?.ParseTextArray<float>() ?? BaseAbility.AbilityCastPoint,
            AbilityChannelTime        = ability.GetValueOrDefault("AbilityChannelTime")?.ParseTextArray<float>() ?? BaseAbility.AbilityChannelTime,
            AbilityCooldown           = ability.GetValueOrDefault("AbilityCooldown")?.ParseTextArray<float>() ?? BaseAbility.AbilityCooldown,
            AbilityDuration           = ability.GetValueOrDefault("AbilityDuration")?.ParseTextArray<float>() ?? BaseAbility.AbilityDuration,
            AbilityCharges            = ability.GetValueOrDefault("AbilityCharges")?.ParseTextArray<float>() ?? BaseAbility.AbilityCharges,
            AbilityChargeRestoreTime  = ability.GetValueOrDefault("AbilityChargeRestoreTime")?.ParseTextArray<float>() ?? BaseAbility.AbilityChargeRestoreTime,
            AbilityDamage             = ability.GetValueOrDefault("AbilityDamage")?.ParseTextArray<float>() ?? BaseAbility.AbilityDamage,
            AbilityManaCost           = ability.GetValueOrDefault("AbilityManaCost")?.ParseTextArray<float>() ?? BaseAbility.AbilityManaCost,
            AbilityHealthCost         = ability.GetValueOrDefault("AbilityHealthCost")?.ParseTextArray<float>() ?? BaseAbility.AbilityHealthCost,

            // Unit Ability
            IsBreakable        = ability.GetBooleanOrDefault("IsBreakable", formatProvider: CultureInfo.InvariantCulture),
            IsGrantedByScepter = ability.GetBooleanOrDefault("IsGrantedByScepter", formatProvider: CultureInfo.InvariantCulture),
            HasScepterUpgrade  = ability.GetBooleanOrDefault("HasScepterUpgrade", formatProvider: CultureInfo.InvariantCulture),
            IsGrantedByShard   = ability.GetBooleanOrDefault("IsGrantedByShard", formatProvider: CultureInfo.InvariantCulture),
            HasShardUpgrade    = ability.GetBooleanOrDefault("HasShardUpgrade", formatProvider: CultureInfo.InvariantCulture),
        };
    }

    private static IAbilityValue UnitAbilityValueConverter(KVOPair kvoPair)
    {
        (string name, KVObject kvObject) = kvoPair;
        switch (kvObject.Count)
        {
            case 0:
                return new BasicValue(name, kvObject.ParseTextArray<float>());
            case <= 2 when kvObject.All(x => BasicValue.Keys.Contains(x.Key)):
                return new BasicValue(
                    name,
                    kvObject["value"].ParseTextArray<float>(),
                    kvObject.GetBooleanOrDefault("affected_by_aoe_increase"));
        }

        SpecialBonus[]? specialBonus = null;
        if (kvObject.Where(x => Rx.SpecialBonus.IsMatch(x.Key)) is { } specialBonuses)
            specialBonus =
            [
                .. specialBonuses.Select(x => new SpecialBonus(x.Key, SpecialBonusValue.Parse(x.Value.ToString(CultureInfo.InvariantCulture).Split())))
            ];
        return new HeroesAbilityValue
        {
            Name                        = name,
            Value                       = kvObject.GetValueOrDefault("value")?.ParseTextArray<float>() ?? [],
            AffectedByAOEIncrease       = kvObject.GetBooleanOrDefault("affected_by_aoe_increase"),
            SpecialBonuses              = specialBonus,
            Innate                      = kvObject.GetBooleanProperty("Innate"),
            RequiresScepter             = kvObject.GetBooleanProperty("RequiresScepter"),
            RequiresShard               = kvObject.GetBooleanProperty("RequiresShard"),
            LinkedSpecialBonus          = kvObject.GetStringOrDefault("LinkedSpecialBonus", formatProvider: CultureInfo.InvariantCulture),
            LinkedSpecialBonusField     = kvObject.GetStringOrDefault("LinkedSpecialBonusField", formatProvider: CultureInfo.InvariantCulture),
            LinkedSpecialBonusOperation = kvObject.GetStringOrDefault("LinkedSpecialBonusOperation", formatProvider: CultureInfo.InvariantCulture),
        };
    }
}
