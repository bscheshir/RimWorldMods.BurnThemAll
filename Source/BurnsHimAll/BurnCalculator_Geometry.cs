using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace BurnsHimAll
{
    public static class BurnCalculator_Geometry
    {
        public static bool TryFindBestExplosionAimFromStand(Pawn caster, IntVec3 standCell, Thing requiredTarget, IncendiaryTool tool, out IntVec3 bestAim, out int bestHitCount)
        {
            bestAim = requiredTarget.Position;
            bestHitCount = 0;
            Map map = caster.Map;
            float blastRadius = Mathf.Max(0.5f, tool.ExplosionRadius);
            float safeRadius = tool.ExplosionRadius + tool.ForcedMissRadius + 1.1f;

            int searchRadiusCount = tool.ExplosionRadius > 0.1f ? GenRadial.NumCellsInRadius(tool.ExplosionRadius) : 1;
            for (int i = 0; i < searchRadiusCount; i++)
            {
                IntVec3 aim = requiredTarget.Position + GenRadial.RadialPattern[i];
                if (!aim.InBounds(map) || standCell.DistanceTo(aim) < blastRadius + tool.ForcedMissRadius + 1.2f)
                {
                    continue;
                }

                if (!GenSight.LineOfSight(standCell, aim, map, skipFirstCell: true))
                {
                    continue;
                }

                if (tool.ExplosionRadius > 0f && HasFriendlyInExplosionRadius(caster, map, aim, safeRadius))
                {
                    continue;
                }

                int hits = CountMarkedTargetsInRadius(map, aim, blastRadius);
                if (hits > bestHitCount)
                {
                    bestHitCount = hits;
                    bestAim = aim;
                }
            }

            return bestHitCount > 0;
        }

        private static int CountMarkedTargetsInRadius(Map map, IntVec3 center, float radius)
        {
            int hits = 0;
            int count = GenRadial.NumCellsInRadius(radius);
            for (int i = 0; i < count; i++)
            {
                IntVec3 c = center + GenRadial.RadialPattern[i];
                if (!c.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = c.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    Thing t = things[j];
                    if (BurnLogic.HasBurnDesignation(t) && !BurnLogic.IsTargetCurrentlyBurning(t))
                    {
                        hits++;
                    }
                }
            }

            return hits;
        }

        public static bool HasFriendlyInExplosionRadius(Pawn caster, Map map, IntVec3 center, float safeRadius)
        {
            int count = GenRadial.NumCellsInRadius(safeRadius);
            for (int i = 0; i < count; i++)
            {
                IntVec3 c = center + GenRadial.RadialPattern[i];
                if (!c.InBounds(map))
                {
                    continue;
                }

                List<Thing> things = c.GetThingList(map);
                for (int j = 0; j < things.Count; j++)
                {
                    if (things[j] is Pawn p && !p.Dead && IsFriendlyOrNeutralPawn(caster, p))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool IsFriendlyOrNeutralPawn(Pawn caster, Pawn other)
        {
            if (other == caster)
            {
                return true;
            }

            if (other.IsColonist || other.IsPrisoner || other.IsSlave)
            {
                return true;
            }

            return caster.Faction != null && other.Faction != null && !other.Faction.HostileTo(caster.Faction);
        }

        public static bool TryFindBestSpewAimFromStand(Pawn caster, IntVec3 standCell, Thing requiredTarget, IncendiaryTool tool, out IntVec3 bestAim, out int bestHitCount)
        {
            bestAim = requiredTarget.Position;
            bestHitCount = 0;
            Map map = caster.Map;

            List<IntVec3> candidateAims = new List<IntVec3> { requiredTarget.Position };
            int scanCount = GenRadial.NumCellsInRadius(tool.Range);
            for (int i = 0; i < scanCount; i++)
            {
                IntVec3 c = standCell + GenRadial.RadialPattern[i];
                if (!c.InBounds(map) || c == standCell || c == requiredTarget.Position)
                {
                    continue;
                }

                if (BurnLogic.HasMarkedThingAtCell(c, map) && GenSight.LineOfSight(standCell, c, map, skipFirstCell: true))
                {
                    candidateAims.Add(c);
                }
            }

            for (int i = 0; i < candidateAims.Count; i++)
            {
                IntVec3 aim = candidateAims[i];
                List<IntVec3> coneCells = GetSpewConeCells(standCell, aim, tool.Range, tool.SpewWidth, map);

                if (!coneCells.Contains(requiredTarget.Position))
                {
                    continue;
                }

                bool hitsFriendly = false;
                int markedHitCount = 0;

                for (int j = 0; j < coneCells.Count; j++)
                {
                    IntVec3 cell = coneCells[j];
                    List<Thing> things = cell.GetThingList(map);
                    for (int k = 0; k < things.Count; k++)
                    {
                        Thing t = things[k];
                        if (t is Pawn p && !p.Dead && IsFriendlyOrNeutralPawn(caster, p))
                        {
                            hitsFriendly = true;
                            break;
                        }

                        if (BurnLogic.HasBurnDesignation(t) && !BurnLogic.IsTargetCurrentlyBurning(t))
                        {
                            markedHitCount++;
                        }
                    }

                    if (hitsFriendly)
                    {
                        break;
                    }
                }

                if (!hitsFriendly && markedHitCount > bestHitCount)
                {
                    bestHitCount = markedHitCount;
                    bestAim = aim;
                }
            }

            return bestHitCount > 0;
        }

        public static List<IntVec3> GetSpewConeCells(IntVec3 origin, IntVec3 aim, float range, float maxConeWidth, Map map)
        {
            List<IntVec3> result = new List<IntVec3>();
            Vector2 start = new Vector2(origin.x, origin.z);
            Vector2 dir = new Vector2(aim.x - origin.x, aim.z - origin.z);
            if (dir.sqrMagnitude < 0.001f)
            {
                return result;
            }

            dir.Normalize();
            float maxHalfWidth = Mathf.Max(0.65f, maxConeWidth * 0.5f);
            int scanCount = GenRadial.NumCellsInRadius(range + 1f);

            for (int i = 0; i < scanCount; i++)
            {
                IntVec3 c = origin + GenRadial.RadialPattern[i];
                if (!c.InBounds(map) || c == origin)
                {
                    continue;
                }

                Vector2 rel = new Vector2(c.x - start.x, c.z - start.y);
                float forward = Vector2.Dot(rel, dir);
                if (forward < 0.8f || forward > range)
                {
                    continue;
                }

                float perp = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);
                float halfWidth = Mathf.Lerp(0.6f, maxHalfWidth, forward / range);
                if (perp <= halfWidth && GenSight.LineOfSight(origin, c, map, skipFirstCell: true))
                {
                    result.Add(c);
                }
            }

            return result;
        }
    }
}
