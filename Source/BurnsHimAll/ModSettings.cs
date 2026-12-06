using Verse;

namespace BurnsHimAll
{
    public sealed class BurnsHimAllSettings : ModSettings
    {
        public const bool DefaultCorpsesOnly = true;
        public const bool DefaultAvoidRotStink = true;

        public bool corpsesOnly = DefaultCorpsesOnly;
        public bool avoidRotStink = DefaultAvoidRotStink;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref corpsesOnly, "corpsesOnly", DefaultCorpsesOnly);
            Scribe_Values.Look(ref avoidRotStink, "avoidRotStink", DefaultAvoidRotStink);
            base.ExposeData();
        }
    }
}
