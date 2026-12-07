using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace BurnThemAll
{
    public enum BurnPositionStatus
    {
        Ok,
        Unreachable,
        NoLineOfSight,
        TooCloseOrUnsafe,
        OnlyInRotStink
    }

    public static class BurnCalculator
    {
        public static BurnPositionStatus TryFindSafeStandCell(Pawn pawn, Thing target, IncendiaryTool tool, out IntVec3 bestCell)
        {
            return TryFindSafeStandAndAim(pawn, target, tool, out bestCell, out _, out _);
        }

        public static BurnPositionStatus TryFindBestToolStandAndAim(Pawn pawn, Thing target, out IncendiaryTool bestTool, out IntVec3 bestCell, out IntVec3 bestAimCell)
        {
            bestTool = default;
            bestCell = IntVec3.Invalid;
            bestAimCell = target != null ? target.Position : IntVec3.Invalid;

            List<IncendiaryTool> tools = BurnCalculator_Tools.FindAllTools(pawn, includeCooldownSpew: false);
            if (tools.Count == 0)
            {
                return BurnPositionStatus.Unreachable;
            }

            BurnPositionStatus fallbackStatus = BurnPositionStatus.Unreachable;
            int maxTargetsHit = -1;
            float bestTieScore = float.MinValue;

            for (int i = 0; i < tools.Count; i++)
            {
                IncendiaryTool tool = tools[i];
                BurnPositionStatus status = TryFindSafeStandAndAim(pawn, target, tool, out IntVec3 cell, out IntVec3 aim, out int targetsHit);
                if (status != BurnPositionStatus.Ok)
                {
                    if (status > fallbackStatus)
                    {
                        fallbackStatus = status;
                    }

                    continue;
                }

                float tieScore = -pawn.Position.DistanceTo(cell) + (tool.Weapon == pawn.equipment?.Primary ? 2f : 0f);
                if (targetsHit > maxTargetsHit || (targetsHit == maxTargetsHit && tieScore > bestTieScore))
                {
                    maxTargetsHit = targetsHit;
                    bestTieScore = tieScore;
                    bestTool = tool;
                    bestCell = cell;
                    bestAimCell = aim;
                }
            }

            return bestCell.IsValid ? BurnPositionStatus.Ok : fallbackStatus;
        }

        public static BurnPositionStatus TryFindSafeStandAndAim(Pawn pawn, Thing target, IncendiaryTool tool, out IntVec3 bestCell, out IntVec3 bestAimCell, out int bestTargetsHit)
        {
            bestCell = IntVec3.Invalid;
            bestAimCell = target != null ? target.Position : IntVec3.Invalid;
            bestTargetsHit = 0;

            if (pawn?.Map == null || target == null || !target.Spawned || !tool.IsValid)
            {
                return BurnPositionStatus.Unreachable;
            }

            Map map = pawn.Map;
            IntVec3 targetPos = target.Position;
            float maxRange = tool.Range;
            float safeRadius = tool.ExplosionRadius + tool.ForcedMissRadius;
            float minSafeDist = Mathf.Max(tool.MinRange, tool.IsSpew ? 1.5f : safeRadius + 1.2f);
            bool avoidRotStink = BurnThemAllMod.Settings?.avoidRotStink ?? true;

            bool anyReachable = false;
            bool anyWithLos = false;
            bool anySafeFromFriendly = false;
            float bestScore = float.MinValue;

            int radialCount = GenRadial.NumCellsInRadius(maxRange);
            for (int i = 0; i < radialCount; i++)
            {
                IntVec3 cell = targetPos + GenRadial.RadialPattern[i];
                if (!cell.InBounds(map) || !cell.Standable(map))
                {
                    continue;
                }

                float distToTarget = cell.DistanceTo(targetPos);
                if (distToTarget > maxRange)
                {
                    continue;
                }

                if (!pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly))
                {
                    continue;
                }

                anyReachable = true;

                if (!GenSight.LineOfSight(cell, targetPos, map, skipFirstCell: true))
                {
                    continue;
                }

                anyWithLos = true;

                if (distToTarget < minSafeDist)
                {
                    continue;
                }

                IntVec3 candidateAim = targetPos;
                int targetsHit = 1;

                if (tool.IsSpew)
                {
                    if (!BurnCalculator_Geometry.TryFindBestSpewAimFromStand(pawn, cell, target, tool, out candidateAim, out targetsHit))
                    {
                        continue;
                    }
                }
                else
                {
                    if (!BurnCalculator_Geometry.TryFindBestExplosionAimFromStand(pawn, cell, target, tool, out candidateAim, out targetsHit))
                    {
                        continue;
                    }
                }

                anySafeFromFriendly = true;

                bool inRotStink = cell.AnyGas(map, GasType.RotStink);
                if (avoidRotStink && inRotStink)
                {
                    continue;
                }

                float score = (targetsHit * 100f) - pawn.Position.DistanceTo(cell) - (inRotStink ? 50f : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCell = cell;
                    bestAimCell = candidateAim;
                    bestTargetsHit = targetsHit;
                }
            }

            if (bestCell.IsValid)
            {
                return BurnPositionStatus.Ok;
            }

            if (!anyReachable)
            {
                return BurnPositionStatus.Unreachable;
            }

            if (!anyWithLos)
            {
                return BurnPositionStatus.NoLineOfSight;
            }

            if (!anySafeFromFriendly)
            {
                return BurnPositionStatus.TooCloseOrUnsafe;
            }

            return BurnPositionStatus.OnlyInRotStink;
        }
    }
}
