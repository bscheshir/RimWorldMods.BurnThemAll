using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace BurnThemAll
{
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_Pawn_GetGizmos
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo gizmo in __result)
            {
                yield return gizmo;
            }

            foreach (Gizmo burnGizmo in BurnGizmos.GetPawnGizmos(__instance))
            {
                yield return burnGizmo;
            }
        }
    }

    [HarmonyPatch(typeof(FloatMenuMakerMap), nameof(FloatMenuMakerMap.GetOptions))]
    public static class Patch_FloatMenuMakerMap_GetOptions
    {
        public static void Postfix(List<Pawn> selectedPawns, Vector3 clickPos, ref List<FloatMenuOption> __result)
        {
            if (selectedPawns == null || selectedPawns.Count != 1 || __result == null)
            {
                return;
            }

            IntVec3 cell = IntVec3.FromVector3(clickPos);
            BurnContextMenu.AddOptions(selectedPawns[0], cell, __result);
        }
    }

    [HarmonyPatch(typeof(FloatMenuOptionProvider_ExtinguishFires), "GetSingleOption")]
    public static class Patch_FloatMenuOptionProvider_ExtinguishFires_GetSingleOption
    {
        public static bool Prefix(FloatMenuContext context, ref FloatMenuOption __result)
        {
            Map map = context?.FirstSelectedPawn?.Map;
            if (map != null && BurnLogic.HasMarkedThingAtCell(context.ClickedCell, map))
            {
                __result = null;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.EnableAndInitialize))]
    public static class Patch_Pawn_WorkSettings_EnableAndInitialize
    {
        public static void Postfix(Pawn_WorkSettings __instance, Pawn ___pawn)
        {
            if (___pawn == null || BurnDefOf.BHA_Incineration == null)
            {
                return;
            }

            if (!___pawn.WorkTypeIsDisabled(BurnDefOf.BHA_Incineration) && __instance.GetPriority(BurnDefOf.BHA_Incineration) == 0)
            {
                __instance.SetPriority(BurnDefOf.BHA_Incineration, 3);
            }
        }
    }

    [HarmonyPatch]
    public static class Patch_WorkGiver_FightFires_FireIsBeingHandled
    {
        [HarmonyTargetMethod]
        public static MethodBase TargetMethod()
        {
            Type type = typeof(Pawn).Assembly.GetType("RimWorld.WorkGiver_FightFires");
            return AccessTools.Method(type, "FireIsBeingHandled", new[] { typeof(Fire), typeof(Pawn) });
        }

        public static bool Prefix(Fire f, ref bool __result)
        {
            if (BurnLogic.IsProtectedFire(f))
            {
                __result = true;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(JobDriver_BeatFire), "StartBeatingFireIfAnyAt")]
    public static class Patch_JobDriver_BeatFire_StartBeatingFireIfAnyAt
    {
        public static bool Prefix(JobDriver_BeatFire __instance, IntVec3 cell, ref bool __result)
        {
            if (__instance?.pawn?.Map != null && BurnLogic.HasMarkedThingAtCell(cell, __instance.pawn.Map))
            {
                __result = false;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Pawn_NativeVerbs), nameof(Pawn_NativeVerbs.TryBeatFire))]
    public static class Patch_Pawn_NativeVerbs_TryBeatFire
    {
        private static bool isRedirecting;

        public static bool Prefix(Pawn_NativeVerbs __instance, Fire targetFire, Pawn ___pawn, ref bool __result)
        {
            if (isRedirecting || !BurnLogic.IsProtectedFire(targetFire))
            {
                return true;
            }

            float searchRadius = ___pawn.Drafted ? 1.5f : 4.9f;
            Fire alternative = FindNearbyUnprotectedFire(___pawn, searchRadius);
            if (alternative != null)
            {
                if (___pawn?.jobs?.curDriver != null)
                {
                    ___pawn.jobs.curDriver.job.targetA = alternative;
                }

                isRedirecting = true;
                try
                {
                    __result = __instance.TryBeatFire(alternative);
                }
                finally
                {
                    isRedirecting = false;
                }

                return false;
            }

            if (___pawn?.jobs?.curDriver != null)
            {
                ___pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
            }

            __result = false;
            return false;
        }

        private static Fire FindNearbyUnprotectedFire(Pawn pawn, float radius)
        {
            Map map = pawn?.Map;
            if (map == null)
            {
                return null;
            }

            int count = GenRadial.NumCellsInRadius(radius);
            for (int i = 0; i < count; i++)
            {
                IntVec3 c = pawn.Position + GenRadial.RadialPattern[i];
                if (!c.InBounds(map) || BurnLogic.HasMarkedThingAtCell(c, map))
                {
                    continue;
                }

                List<Thing> things = c.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    if (things[j] is Fire fire && !BurnLogic.IsProtectedFire(fire))
                    {
                        return fire;
                    }
                }
            }

            return null;
        }
    }

    [HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob))]
    public static class Patch_Pawn_JobTracker_StartJob
    {
        public static bool Prefix(Pawn ___pawn, Job newJob)
        {
            if (newJob == null)
            {
                return true;
            }

            if (newJob.def == JobDefOf.ExtinguishFiresNearby)
            {
                if (newJob.targetQueueA != null)
                {
                    newJob.targetQueueA.RemoveAll(t => t.HasThing && BurnLogic.IsProtectedFire(t.Thing));
                }

                if (newJob.targetQueueA == null || newJob.targetQueueA.Count == 0)
                {
                    return false;
                }

                return true;
            }

            if (newJob.def == JobDefOf.BeatFire || newJob.def == JobDefOf.ExtinguishSelf)
            {
                if (newJob.targetA.HasThing && BurnLogic.IsProtectedFire(newJob.targetA.Thing))
                {
                    return false;
                }

                if (___pawn?.Map != null && newJob.targetA.IsValid && BurnLogic.HasMarkedThingAtCell(newJob.targetA.Cell, ___pawn.Map))
                {
                    return false;
                }
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(FireUtility), nameof(FireUtility.TryStartFireIn))]
    public static class Patch_FireUtility_TryStartFireIn
    {
        public static bool Prefix(IntVec3 c, Map map, ref bool __result)
        {
            if (map != null && BurnLogic.HasMarkedThingAtCell(c, map))
            {
                __result = false;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch]
    public static class Patch_Building_FirefoamPopper_CanEverPop
    {
        [HarmonyPrepare]
        public static bool Prepare() => TargetMethod() != null;

        [HarmonyTargetMethod]
        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Building_FirefoamPopper), "CanEverPop");
        }

        public static void Postfix(Building_FirefoamPopper __instance, ref bool __result)
        {
            if (__result && __instance?.Map != null && BurnLogic.IsOnlyProtectedFireNear(__instance.Position, __instance.Map, 3.9f))
            {
                __result = false;
            }
        }
    }
}
