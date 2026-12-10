using System.Linq;
using RimWorld;
using Verse;

namespace WoodIsNaturalForTrees;

public static class MaterialExtensions
{
    private static WoodIsNaturalForTreesSettings Settings => WoodIsNaturalForTreesMod.Settings;

    extension(Def def)
    {
        // The capitalized label, or the def name for defs without one. Used to sort, search and display.
        public string LabelOrDefName => def.LabelCap.NullOrEmpty() ? def.defName : def.LabelCap.ToString();
    }

    extension(ThingDef def)
    {
        // The buildings that get classified, and whose cost lists define the materials shown in the settings.
        // Matches the defs MeditationUtility.CountsAsArtificialBuilding can treat as artificial.
        public bool IsClassifiedBuilding => def.building != null
            && (def.category == ThingCategory.Building || def.thingCategories.NotNullAndContains(ThingCategoryDefOf.BuildingsSpecial));

        // Stuff without categories is treated like any other ingredient that isn't stuff.
        public bool HasStuffCategories => (def.stuffProps?.categories).HasData();

        // Whether a material counts as natural with the current settings. Materials are items used to
        // build something: stuff, or any other ingredient in a building's cost list. Called while
        // regenerating def data and in the settings UI; everything else reads the cached IsNaturalMaterial.
        public bool CalculateIsNaturalMaterial()
        {
            if (def is not { category: ThingCategory.Item })
                return false;
            if (Settings.thingsMadeFromStuffDef.TryGetValue(def.defName, out var result))
                return result;
            return def.IsNaturalMaterialByCategory();
        }

        // Whether the material is natural based on its stuff categories alone, ignoring any override.
        // Always false for materials that aren't stuff or have no categories.
        public bool IsNaturalMaterialByCategory()
        {
            if (def is not { IsStuff: true } || !def.HasStuffCategories)
                return false;
            return def.stuffProps.categories.All(c => c.IsNatural());
        }
    }

    extension(StuffCategoryDef category)
    {
        public bool IsNatural() => category != null && Settings.thingsMadeFromStuffCategoryDef.Contains(category.defName);
    }
}
