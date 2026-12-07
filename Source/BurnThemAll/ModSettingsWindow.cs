using UnityEngine;
using Verse;

namespace BurnThemAll
{
    public static class ModSettingsWindow
    {
        public static void Draw(Rect inRect, BurnThemAllSettings settings)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.CheckboxLabeled(
                "BHA_Setting_CorpsesOnly".Translate(),
                ref settings.corpsesOnly,
                "BHA_Setting_CorpsesOnly_Desc".Translate());

            listing.CheckboxLabeled(
                "BHA_Setting_AvoidRotStink".Translate(),
                ref settings.avoidRotStink,
                "BHA_Setting_AvoidRotStink_Desc".Translate());

            listing.End();
        }
    }
}
