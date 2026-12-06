using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace BurnsHimAll
{
    public enum BurnPositionStatus
    {
        Ok,
        NoLineOfSight,
        OnlyInRotStink,
        Unreachable
    }

    public struct IncendiaryTool
    {
        public ThingWithComps Weapon;
        public Verb Verb;
        public Ability Ability;

        public bool IsValid => Verb != null || Ability != null;
        public float Range => Ability != null ? Ability.verb.verbProps.range : Verb.verbProps.range;
        public float MinRange => Ability != null ? Ability.verb.verbProps.minRange : Verb.verbProps.minRange;
    }

    public static class BurnCalculator
    {
        public static bool IsIncendiaryThing(Thing thing)
        {
            if (thing?.def == null)
            {
                return false;
            }

            if (thing.def.weaponTags != null && thing.def.weaponTags.Contains("Incendiary"))
            {
                return true;
            }

            if (thing.def.Verbs != null)
            {
                for (int i = 0; i < thing.def.Verbs.Count; i++)
                {
                    VerbProperties vp = thing.def.Verbs[i];
                    if (vp.defaultProjectile?.projectile?.damageDef == DamageDefOf.Flame)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static IncendiaryTool FindBestTool(Pawn pawn, bool includeCooldownSpew = false)
        {
            if (pawn == null)
            {
                return default;
            }

            if (pawn.equipment?.Primary != null && IsIncendiaryThing(pawn.equipment.Primary))
            {
                Verb verb = pawn.equipment.PrimaryEq?.PrimaryVerb;
                if (verb != null)
                {
                    return new IncendiaryTool { Weapon = pawn.equipment.Primary, Verb = verb };
                }
            }

            if (pawn.inventory?.innerContainer != null)
            {
                ThingOwner<Thing> items = pawn.inventory.innerContainer;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] is ThingWithComps twc && IsIncendiaryThing(twc))
                    {
                        CompEquippable eq = twc.GetComp<CompEquippable>();
                        if (eq?.PrimaryVerb != null)
                        {
                            return new IncendiaryTool { Weapon = twc, Verb = eq.PrimaryVerb };
                        }
                    }
                }
            }

            if (pawn.abilities?.abilities != null)
            {
                List<Ability> abilities = pawn.abilities.abilities;
                for (int i = 0; i < abilities.Count; i++)
                {
                    Ability ab = abilities[i];
                    if (ab?.def != null && (ab.def.defName == "FireSpew" || ab.verb?.verbProps?.defaultProjectile?.projectile?.damageDef == DamageDefOf.Flame))
                    {
                        if (includeCooldownSpew || ab.CanCast)
                        {
                            return new IncendiaryTool { Ability = ab, Verb = ab.verb };
                        }
                    }
                }
            }

            return default;
        }

        public static bool ShouldAvoidRotStink(Pawn pawn)
        {
            if (!(BurnsHimAllMod.Settings?.avoidRotStink ?? true))
            {
                return false;
            }

            if (pawn == null || !GasUtility.IsAffectedByExposure(pawn))
            {
                return false;
            }

            return pawn.GetStatValue(StatDefOf.ToxicEnvironmentResistance) < 1f;
        }

        public static BurnPositionStatus TryFindSafeStandCell(Pawn pawn, Thing target, IncendiaryTool tool, out IntVec3 result)
        {
            result = IntVec3.Invalid;
            if (pawn == null || target == null || !tool.IsValid || pawn.Map == null)
            {
                return BurnPositionStatus.NoLineOfSight;
            }

            Map map = pawn.Map;
            bool avoidGas = ShouldAvoidRotStink(pawn);

            if (IsCellGeometryValid(map, pawn.Position, target, tool) && !pawn.Position.IsForbidden(pawn))
            {
                if (!avoidGas || !pawn.Position.AnyGas(map, GasType.RotStink))
                {
                    result = pawn.Position;
                    return BurnPositionStatus.Ok;
                }
            }

            bool foundAnyLos = false;
            bool foundCleanLos = false;
            IntVec3 bestCell = IntVec3.Invalid;
            float bestDistSq = float.MaxValue;
            int radius = GenRadial.NumCellsInRadius(tool.Range);

            for (int i = 1; i < radius; i++)
            {
                IntVec3 cell = target.Position + GenRadial.RadialPattern[i];
                if (!cell.InBounds(map) || !IsCellGeometryValid(map, cell, target, tool))
                {
                    continue;
                }

                foundAnyLos = true;
                if (avoidGas && cell.AnyGas(map, GasType.RotStink))
                {
                    continue;
                }

                foundCleanLos = true;
                if (cell.IsForbidden(pawn))
                {
                    continue;
                }

                float distSq = cell.DistanceToSquared(pawn.Position);
                if (distSq < bestDistSq && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Deadly))
                {
                    bestDistSq = distSq;
                    bestCell = cell;
                }
            }

            if (bestCell.IsValid)
            {
                result = bestCell;
                return BurnPositionStatus.Ok;
            }

            if (!foundAnyLos)
            {
                return BurnPositionStatus.NoLineOfSight;
            }

            return foundCleanLos ? BurnPositionStatus.Unreachable : BurnPositionStatus.OnlyInRotStink;
        }

        private static bool IsCellGeometryValid(Map map, IntVec3 cell, Thing target, IncendiaryTool tool)
        {
            if (!cell.Standable(map))
            {
                return false;
            }

            return tool.Verb != null && tool.Verb.CanHitTargetFrom(cell, target);
        }
    }
}
