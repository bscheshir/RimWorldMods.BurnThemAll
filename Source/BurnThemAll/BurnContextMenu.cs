using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace BurnThemAll
{
    public static class BurnContextMenu
    {
        public static void AddOptions(Pawn pawn, IntVec3 clickCell, List<FloatMenuOption> opts)
        {
            if (pawn == null || !pawn.IsColonistPlayerControlled || pawn.Map == null)
            {
                return;
            }

            List<Thing> things = clickCell.GetThingList(pawn.Map);
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (!BurnLogic.CanEverBurnTarget(thing))
                {
                    continue;
                }

                bool hasMark = BurnLogic.HasBurnDesignation(thing);
                if (hasMark)
                {
                    opts.Add(new FloatMenuOption(
                        "BHA_FloatMenu_UnmarkBurn".Translate(thing.LabelShortCap),
                        () => BurnLogic.SetBurnDesignation(thing, false)));
                }
                else
                {
                    opts.Add(new FloatMenuOption(
                        "BHA_FloatMenu_MarkBurn".Translate(thing.LabelShortCap),
                        () => BurnLogic.SetBurnDesignation(thing, true)));
                }

                IncendiaryTool tool = BurnCalculator_Tools.FindBestTool(pawn, includeCooldownSpew: false);
                if (!tool.IsValid)
                {
                    opts.Add(new FloatMenuOption(
                        "BHA_FloatMenu_NoTool".Translate(thing.LabelShortCap),
                        null));
                    continue;
                }

                BurnPositionStatus posStatus = BurnCalculator.TryFindSafeStandCell(pawn, thing, tool, out _);
                if (posStatus != BurnPositionStatus.Ok)
                {
                    string reasonKey = posStatus == BurnPositionStatus.Unreachable
                        ? "BHA_FloatMenu_Unreachable"
                        : posStatus == BurnPositionStatus.OnlyInRotStink
                            ? "BHA_FloatMenu_OnlyRotStink"
                            : posStatus == BurnPositionStatus.TooCloseOrUnsafe
                                ? "BHA_FloatMenu_TooCloseOrUnsafe"
                                : "BHA_FloatMenu_NoLineOfSight";

                    opts.Add(new FloatMenuOption(
                        reasonKey.Translate(thing.LabelShortCap),
                        null));
                    continue;
                }

                opts.Add(new FloatMenuOption(
                    "BHA_FloatMenu_BurnNow".Translate(thing.LabelShortCap),
                    () =>
                    {
                        BurnLogic.SetBurnDesignation(thing, true);
                        Job job = JobMaker.MakeJob(BurnDefOf.BHA_BurnItemJob, thing);
                        pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
                    }));
            }
        }
    }
}
