using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace BurnsHimAll
{
    public static class BurnGizmos
    {
        private static Designator_BurnItem cachedDesignator;

        public static IEnumerable<Gizmo> GetPawnGizmos(Pawn pawn)
        {
            if (pawn == null || !pawn.IsColonistPlayerControlled || pawn.Map == null)
            {
                yield break;
            }

            IncendiaryTool tool = BurnCalculator.FindBestTool(pawn, includeCooldownSpew: true);
            if (!tool.IsValid)
            {
                yield break;
            }

            if (cachedDesignator == null)
            {
                cachedDesignator = new Designator_BurnItem();
            }

            Command_Action cmd = new Command_Action
            {
                defaultLabel = "BHA_Gizmo_BurnLabel".Translate(),
                defaultDesc = "BHA_Gizmo_BurnDesc".Translate(),
                icon = BurnsHimAllAssets.IconBurnItem,
                action = () => Find.DesignatorManager.Select(cachedDesignator)
            };

            yield return cmd;
        }
    }
}
