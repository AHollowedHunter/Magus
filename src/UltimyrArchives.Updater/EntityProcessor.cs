using Magus.Data.Models.Dota;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using UltimyrArchives.Updater.Constants;
using UltimyrArchives.Updater.Converters;
using UltimyrArchives.Updater.DotaFilePaths;
using UltimyrArchives.Updater.Extensions;
using UltimyrArchives.Updater.Utils;

namespace UltimyrArchives.Updater;

internal sealed class EntityProcessor(ILogger<EntityProcessor> logger, GameFileProviderFactory gameFileProviderFactory)
{
    private static readonly string[] HeroInvalidKeys = ["Version", "npc_dota_hero_target_dummy", "npc_dota_hero_base"];
    private static readonly string[] AbilityInvalidKeys = ["Version", "dota_base_ability", "dota_empty_ability", "default_attack"];

    private static readonly Func<KVOPair, bool> HeroFilter = pair
        => !HeroInvalidKeys.Any(x => x.Equals(pair.Key, StringComparison.InvariantCultureIgnoreCase));

    private static readonly Func<KVOPair, bool> AbilityFilter = pair
        => !AbilityInvalidKeys.Any(x => x.Equals(pair.Key, StringComparison.InvariantCultureIgnoreCase));

    private static readonly Func<KVOPair, bool> NotVersion = pair => pair.Key is not "Version";

    public async Task<IReadOnlyList<Entity>> GetProcessedAsync()
    {
        logger.LogInformation("Processing Entities.");
        var stopwatch = Stopwatch.StartNew();

        var entities = await GetEntitiesAsync();

        stopwatch.Stop();
        logger.LogInformation("Finished Processing Entities, took {timeTaken}.", stopwatch.Elapsed);

        return entities;
    }

    private async Task<Entity[]> GetEntitiesAsync()
    {
        Localizations localizations;

        using var pak01Provider = gameFileProviderFactory.CreatePak01Provider();
        localizations = await new LocalizationsBuilder(pak01Provider)
            .WithAbilities(StringUtils.CleanSimple) // TODO should 'clean' here or later when formatting values? 
            .WithDota(StringUtils.CleanSimple)
            .WithHeroLore(StringUtils.CleanSimple)
            .BuildAsync();
        
        var kvAbilityIds = await pak01Provider.GetKVDocumentAsync(Pak01.NpcAbilityIds);
        var kvAbilities  = await pak01Provider.GetKVDocumentAsync(Pak01.NpcAbilities);
        var kvItems      = await pak01Provider.GetKVDocumentAsync(Pak01.Items);
        var kvHeroes     = await pak01Provider.GetKVDocumentAsync(Pak01.NpcHeroes);

        var baseAbility      = kvAbilities.GetSingleValue(InternalName.AbilityBase);
        var baseHero         = kvHeroes.GetSingleValue(InternalName.HeroBase);
        var itemConverter    = new ItemConverter(baseAbility, ConvertAbilityIds(kvAbilityIds, "ItemAbilities"));
        var abilityConverter = new UnitAbilityConverter(baseAbility, ConvertAbilityIds(kvAbilityIds, "UnitAbilities"));
        var heroConverter    = new HeroConverter(baseHero, abilityConverter);

        var items         = ConvertEntities(kvItems.Root.Where(NotVersion), itemConverter);
        var unitAbilities = ConvertEntities(kvAbilities.Root.Where(AbilityFilter), abilityConverter);
        var heroes        = ConvertEntities(kvHeroes.Root.Where(HeroFilter), heroConverter);
        foreach (var heroName in heroes.Keys)
        {
            // TODO how to handle abilities now in with hero and changed structure?
            // also exclude unused abilities (e.g. not included in AbilityN)
            var heroAbilityFile = await pak01Provider.GetKVDocumentAsync(Pak01.GetHeroAbilities(heroName));
            unitAbilities.AddRange(ConvertEntities(heroAbilityFile.Root.Where(NotVersion), abilityConverter));
        }

        // TODO process

        return [];
    }

    private Dictionary<string, TEntity> ConvertEntities<TEntity>(IEnumerable<KVOPair> entities, IKVObjectConverter<TEntity> converter)
    {
        Dictionary<string, TEntity> converted = new(StringComparer.InvariantCultureIgnoreCase);
        foreach ((string name, KVObject entity) in entities)
        {
            if (entity.Count is 0)
            {
                logger.EntityNoChildren(name, typeof(TEntity).Name);
                continue;
            }

            try
            {
                if (!converted.TryAdd(name, converter.Convert(name, entity)))
                    logger.EntityDuplicate(name, typeof(TEntity).Name);
            }
            catch (Exception ex)
            {
                logger.EntityParsingError(name, typeof(TEntity).Name, ex);
            }
        }

        return converted;
    }

    private Dictionary<string, int> ConvertAbilityIds(KVObject kvAbilityIds, string groupKey)
    {
        Dictionary<string, int> abilityIds = new(StringComparer.InvariantCultureIgnoreCase);
        foreach ((string name, KVObject ability) in kvAbilityIds[groupKey]["Locked"])
        {
            // TODO collect all ids and log all duplicates at end?
            var abilityId = ability.ToInt32(CultureInfo.InvariantCulture);
            if (!abilityIds.TryAdd(name, abilityId))
                logger.LogWarning("Possible duplicate ability_id for {name}, tried adding {newId} alongside {existingId}", name, abilityId, abilityIds[name]);
        }

        return abilityIds;
    }
}
