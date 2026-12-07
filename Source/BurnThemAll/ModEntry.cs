using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace BurnThemAll
{
    public sealed class BurnThemAllMod : Mod
    {
        public static BurnThemAllSettings Settings { get; private set; }

        public BurnThemAllMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<BurnThemAllSettings>();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            ModSettingsWindow.Draw(inRect, Settings);
            base.DoSettingsWindowContents(inRect);
        }

        public override string SettingsCategory()
        {
            return "BHA_SettingsCategory".Translate();
        }
    }

    [StaticConstructorOnStartup]
    public static class HarmonyInitializer
    {
        static HarmonyInitializer()
        {
            Harmony harmony = new Harmony("BSCheshir.BurnThemAll");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
        }
    }

    [StaticConstructorOnStartup]
    public static class BurnThemAllAssets
    {
        public static readonly Texture2D IconBurnItem = ContentFinder<Texture2D>.Get("UI/Designators/BurnItem", false) ?? BaseContent.BadTex;
    }
}
