namespace Magus.Common.Dota.ModelsV2;

public class UnitAbility : Ability
{
    /// <summary>
    /// Defaults false, only ever enabled. Checked 03/10/2026 against 7.41f
    /// </summary>
    public bool IsBreakable { get; set; }

    public bool IsGrantedByScepter { get; set; }

    public bool HasScepterUpgrade { get; set; }

    public bool IsGrantedByShard { get; set; }

    public bool HasShardUpgrade { get; set; }
    
    // TODO LevelsBetweenUpgrades? only meepo + invoker attribute
    // TODO RequiredLevel? - meepo, invoker, earthspirit, and special_bonus_attributes
}
