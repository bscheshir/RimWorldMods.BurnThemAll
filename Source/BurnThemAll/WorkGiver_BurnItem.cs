using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace BurnThemAll
{
    public class WorkGiver_BurnItem : WorkGiver_Scanner
    {
        public override PathEndMode PathEndMode => PathEndMode.Touch;

        public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
        {
            foreach (Designation designation in pawn.Map.designationManager.SpawnedDesignationsOfDef(BurnDefOf.BHA_BurnItem))
            {
                if (designation.target.HasThing)
                {
                    yield return designation.target.Thing;
                }
            }
        }

        public override bool ShouldSkip(Pawn pawn, bool forced = false)
        {
            if (forced)
            {
                return true;
            }

            return !BurnCalculator_Tools.FindBestTool(pawn, includeCooldownSpew: false).IsValid;
        }

        public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            if (!BurnLogic.HasBurnDesignation(t) || BurnLogic.IsTargetCurrentlyBurning(t))
            {
                return false;
            }

            if (!pawn.CanReserve(t, 1, -1, null, forced))
            {
                return false;
            }

            IncendiaryTool tool = BurnCalculator_Tools.FindBestTool(pawn, includeCooldownSpew: false);
            if (!tool.IsValid)
            {
                return false;
            }

            return BurnCalculator.TryFindSafeStandCell(pawn, t, tool, out _) == BurnPositionStatus.Ok;
        }

        public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false)
        {
            return JobMaker.MakeJob(BurnDefOf.BHA_BurnItemJob, t);
        }
    }
}
