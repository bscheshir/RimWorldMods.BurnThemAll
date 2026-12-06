using RimWorld;
using Verse;

namespace BurnsHimAll
{
    [DefOf]
    public static class BurnDefOf
    {
        public static DesignationDef BHA_BurnItem;
        public static JobDef BHA_BurnItemJob;
        public static WorkTypeDef BHA_Incineration;

        static BurnDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(BurnDefOf));
        }
    }
}
