using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace BurnsHimAll
{
    public enum BurnPositionStatus
    {
        Ok,
        Unreachable,
        NoLineOfSight,
        OnlyInRotStink
    }

    public static class BurnCalculator
    {
        public static BurnPositionStatus TryFindSafeStandCell(Pawn pawn, Thing target, IncendiaryTool tool, out IntVec3 bestCell)
        {
            return TryFindSafeStandAndAim(pawn, target, tool, out bestCell, out _);
        }

        public static BurnPositionStatus TryFindSafeStandAndAim(Pawn pawn, Thing target, IncendiaryTool tool, out IntVec3 bestCell, out IntVec3 bestAimCell)
        {
            bestCell = IntVec3.Invalid;
            bestAimCell = target != null ? target.Position : IntVec3.Invalid;

            if (pawn?.Map == null || target == null || !target.Spawned || !tool.IsValid)
            {
                return BurnPositionStatus.Unreachable;
            }

            Map map = pawn.Map;
            IntVec3 targetPos = target.Position;
            float maxRange = tool.Range;
            float safeRadius = tool.ExplosionRadius + tool.ForcedMissRadius;
            float minSafeDist = Mathf.Max(tool.MinRange, tool.IsSpew ? 1.5f : safeRadius + 1.2f);
            bool avoidRotStink = BurnsHimAllMod.Settings?.avoidRotStink ?? true;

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
                if (distToTarget < minSafeDist || distToTarget > maxRange)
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

                IntVec3 candidateAim = targetPos;
                int spewTargetsHit = 1;

                if (tool.IsSpew)
                {
                    if (!BurnCalculator_Geometry.TryFindBestSpewAimFromStand(pawn, cell, target, tool, out candidateAim, out spewTargetsHit))
                    {
                        continue;
                    }
                }
                else if (safeRadius > 0f && BurnCalculator_Geometry.HasFriendlyInExplosionRadius(pawn, map, candidateAim, safeRadius + 1.1f))
                {
                    continue;
                }

                anySafeFromFriendly = true;

                bool inRotStink = cell.AnyGas(map, GasType.RotStink);
                if (avoidRotStink && inRotStink)
                {
                    continue;
                }

                float score = (spewTargetsHit * 100f) - pawn.Position.DistanceTo(cell) - (inRotStink ? 50f : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCell = cell;
                    bestAimCell = candidateAim;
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

            if (!anyWithLos || !anySafeFromFriendly)
            {
                return BurnPositionStatus.NoLineOfSight;
            }

            return BurnPositionStatus.OnlyInRotStink;
        }
    }
}
