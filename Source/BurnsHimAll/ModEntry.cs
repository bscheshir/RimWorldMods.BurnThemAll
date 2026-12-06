using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace BurnsHimAll
{
    public sealed class BurnsHimAllMod : Mod
    {
        public static BurnsHimAllSettings Settings { get; private set; }

        public BurnsHimAllMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<BurnsHimAllSettings>();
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
            Harmony harmony = new Harmony("BSCheshir.BurnsHimAll");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
        }
    }

    [StaticConstructorOnStartup]
    public static class BurnsHimAllAssets
    {
        public static readonly Texture2D IconBurnItem = ContentFinder<Texture2D>.Get("UI/Designators/BurnItem", false) ?? BaseContent.BadTex;
    }
}
