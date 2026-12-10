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

    // Cached result of MaterialExtensions.CalculateIsNaturalMaterial, filled in by RegenerateDefData.
    // On ThingDef rather than StuffProperties, as building ingredients don't have to be stuff.
    [InjectedField(Default = false)]
    public static extern ref bool IsNaturalMaterial(this ThingDef def);
}
