using System.Collections.Generic;
using RimWorld;
using Verse;

namespace BurnsHimAll
{
    public static class BurnLogic
    {
        public static bool CanEverBurnTarget(Thing thing)
        {
            if (thing == null || thing.Destroyed || !thing.Spawned)
            {
                return false;
            }

            if (thing is Pawn || thing is Building || thing is Fire)
            {
                return false;
            }

            bool corpsesOnly = BurnsHimAllMod.Settings?.corpsesOnly ?? true;
            if (corpsesOnly && !(thing is Corpse))
            {
                return false;
            }

            return thing.FlammableNow || thing.GetStatValue(StatDefOf.Flammability) > 0.01f;
        }

        public static bool HasBurnDesignation(Thing thing)
        {
            if (thing?.Map == null || !thing.Spawned)
            {
                return false;
            }

            return thing.Map.designationManager.DesignationOn(thing, BurnDefOf.BHA_BurnItem) != null;
        }

        public static void SetBurnDesignation(Thing thing, bool active)
        {
            if (thing?.Map == null || !thing.Spawned)
            {
                return;
            }

            DesignationManager dm = thing.Map.designationManager;
            Designation existing = dm.DesignationOn(thing, BurnDefOf.BHA_BurnItem);

            if (active && existing == null && CanEverBurnTarget(thing))
            {
                dm.AddDesignation(new Designation(thing, BurnDefOf.BHA_BurnItem));
            }
            else if (!active && existing != null)
            {
                dm.RemoveDesignation(existing);
            }
        }

        public static bool IsTargetCurrentlyBurning(Thing target)
        {
            if (target == null || target.Destroyed || !target.Spawned)
            {
                return true;
            }

            if (target.IsBurning())
            {
                return true;
            }

            List<Thing> things = target.Position.GetThingList(target.Map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Fire fire && fire.parent == target)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsProtectedFire(Thing t)
        {
            if (t == null)
            {
                return false;
            }

            if (HasBurnDesignation(t))
            {
                return true;
            }

            if (t is Fire fire)
            {
                if (fire.parent != null && HasBurnDesignation(fire.parent))
                {
                    return true;
                }

                if (fire.Map != null && HasMarkedThingAtCell(fire.Position, fire.Map))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool HasMarkedThingAtCell(IntVec3 c, Map map)
        {
            if (!c.InBounds(map))
            {
                return false;
            }

            List<Thing> things = c.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (HasBurnDesignation(things[i]))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsOnlyProtectedFireNear(IntVec3 center, Map map, float radius)
        {
            bool foundProtected = false;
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
                    if (things[j] is Fire fire)
                    {
                        if (IsProtectedFire(fire))
                        {
                            foundProtected = true;
                        }
                        else
                        {
                            return false;
                        }
                    }
                }
            }

            return foundProtected;
        }
    }
}
