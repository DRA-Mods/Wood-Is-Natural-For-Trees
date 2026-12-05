using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace WoodIsNaturalForTrees;

public static class StuffExtensions
{
    extension(ThingDef stuff)
    {
        public bool IsStuffNatural()
        {
            if (stuff is not { IsStuff: true })
                return false;
            if (WoodIsNaturalForTreesMod.Settings.thingsMadeFromStuffDef.TryGetValue(stuff.defName, out var result))
                return result;
            if (stuff.stuffProps.categories.NullOrEmpty())
                return false;
            if (WoodIsNaturalForTreesMod.Settings.thingsMadeFromStuffCategoryDef.NullOrEmpty())
                return false;
            return stuff.stuffProps.categories.All(c => WoodIsNaturalForTreesMod.Settings.thingsMadeFromStuffCategoryDef.Contains(c.defName));
        }
    }

    extension(StuffCategoryDef category)
    {
        public bool IsNatural() => category != null && WoodIsNaturalForTreesMod.Settings.thingsMadeFromStuffCategoryDef.Contains(category.defName);
    }

    extension(List<StuffCategoryDef> list)
    {
        public bool IsAnyNatural()
        {
            if (list.NullOrEmpty())
                return false;

            for (var i = 0; i < list.Count; i++)
            {
                if (list[i].IsNatural())
                    return true;
            }

            return false;
        }
    }
}