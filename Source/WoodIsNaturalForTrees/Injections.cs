using RimWorld;
using Verse;
using Waylith.Injection;

namespace WoodIsNaturalForTrees;

public static class Injections
{
    // Classifies if a building is natural, depends on stuff, or not natural
    [InjectedField(Default = NaturalType.Never)]
    public static extern ref NaturalType IsNatural(this BuildingProperties props);

    // The same classification for a def's alternative costs, used while that cost list applies
    [InjectedField(Default = NaturalType.Never)]
    public static extern ref NaturalType IsNatural(this CostListForDifficulty costs);

    // Cached result of StuffExtensions.IsStuffNatural for stuff defs, filled in by RegenerateDefData
    [InjectedField(Default = false)]
    public static extern ref bool IsNatural(this StuffProperties props);
}
