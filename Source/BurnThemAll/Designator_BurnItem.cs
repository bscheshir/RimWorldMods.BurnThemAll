using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace BurnThemAll
{
    public class Designator_BurnItem : Designator
    {
        public override DrawStyleCategoryDef DrawStyleCategory => DrawStyleCategoryDefOf.Orders;

        public Designator_BurnItem()
        {
            defaultLabel = "BHA_Designator_Label".Translate();
            defaultDesc = "BHA_Designator_Desc".Translate();
            icon = BurnThemAllAssets.IconBurnItem;
            soundDragSustain = SoundDefOf.Designate_DragStandard;
            soundDragChanged = SoundDefOf.Designate_DragStandard_Changed;
            useMouseIcon = true;
            soundSucceeded = SoundDefOf.Designate_Claim;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 c)
        {
            if (!c.InBounds(Map) || c.Fogged(Map))
            {
                return false;
            }

            List<Thing> things = c.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
            {
                if (CanDesignateThing(things[i]).Accepted)
                {
                    return true;
                }
            }

            return false;
        }

        public override void DesignateSingleCell(IntVec3 c)
        {
            List<Thing> things = c.GetThingList(Map);
            for (int i = 0; i < things.Count; i++)
            {
                if (CanDesignateThing(things[i]).Accepted)
                {
                    DesignateThing(things[i]);
                }
            }
        }

        public override AcceptanceReport CanDesignateThing(Thing t)
        {
            return BurnLogic.CanEverBurnTarget(t) && !BurnLogic.HasBurnDesignation(t);
        }

        public override void DesignateThing(Thing t)
        {
            BurnLogic.SetBurnDesignation(t, true);
        }
    }
}
