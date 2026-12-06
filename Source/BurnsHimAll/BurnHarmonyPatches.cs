using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace BurnsHimAll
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

    [HarmonyPatch]
    public static class Patch_WorkGiver_FightFires_HasJobOnThing
    {
        public static bool Prepare() => TargetMethod() != null;

        public static MethodBase TargetMethod()
        {
            Type type = AccessTools.TypeByName("RimWorld.WorkGiver_FightFires");
            return type != null ? AccessTools.Method(type, "HasJobOnThing") : null;
        }

        public static bool Prefix(Thing t, ref bool __result)
        {
            if (BurnLogic.IsProtectedBurnFireOrTarget(t))
            {
                __result = false;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch]
    public static class Patch_JobGiver_FightFires_TryGiveJob
    {
        public static bool Prepare() => TargetMethod() != null;

        public static MethodBase TargetMethod()
        {
            Type type = AccessTools.TypeByName("RimWorld.JobGiver_FightFires")
                ?? AccessTools.TypeByName("RimWorld.JobGiver_AIFightFires");
            return type != null ? AccessTools.Method(type, "TryGiveJob") : null;
        }

        public static void Postfix(ref Job __result)
        {
            if (__result != null && BurnLogic.IsProtectedBurnFireOrTarget(__result.targetA.Thing))
            {
                __result = null;
            }
        }
    }

    [HarmonyPatch(typeof(ReservationManager), nameof(ReservationManager.Reserve))]
    public static class Patch_ReservationManager_Reserve
    {
        public static bool Prefix(Job job, LocalTargetInfo target, ref bool __result)
        {
            if (target.HasThing && BurnLogic.IsProtectedBurnFireOrTarget(target.Thing))
            {
                if (job?.def == JobDefOf.BeatFire || job?.def == JobDefOf.ExtinguishSelf)
                {
                    __result = false;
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
        public static bool Prepare() => TargetMethod() != null;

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
