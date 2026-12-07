using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace BurnThemAll
{
    public struct IncendiaryTool
    {
        public ThingWithComps Weapon;
        public Verb Verb;
        public Ability Ability;
        public float Range;
        public float MinRange;
        public float ExplosionRadius;
        public float ForcedMissRadius;
        public float SpewWidth;
        public bool IsSpew;

        public bool IsValid => Verb != null || Ability != null;
    }

    public static class BurnCalculator_Tools
    {
        public static IncendiaryTool FindBestTool(Pawn pawn, bool includeCooldownSpew)
        {
            List<IncendiaryTool> tools = FindAllTools(pawn, includeCooldownSpew);
            return tools.Count > 0 ? tools[0] : default;
        }

        public static List<IncendiaryTool> FindAllTools(Pawn pawn, bool includeCooldownSpew)
        {
            List<IncendiaryTool> result = new List<IncendiaryTool>();
            if (pawn == null || pawn.WorkTagIsDisabled(WorkTags.Violent))
            {
                return result;
            }

            if (pawn.equipment?.Primary != null && TryExtractWeaponTool(pawn.equipment.Primary, out IncendiaryTool primaryTool))
            {
                result.Add(primaryTool);
            }

            if (pawn.inventory?.innerContainer != null)
            {
                ThingOwner<Thing> inv = pawn.inventory.innerContainer;
                for (int i = 0; i < inv.Count; i++)
                {
                    if (inv[i] is ThingWithComps twc && TryExtractWeaponTool(twc, out IncendiaryTool invTool))
                    {
                        result.Add(invTool);
                    }
                }
            }

            if (pawn.abilities?.abilities != null)
            {
                List<Ability> abilities = pawn.abilities.abilities;
                for (int i = 0; i < abilities.Count; i++)
                {
                    Ability ab = abilities[i];
                    if (ab?.def == null || !TryExtractSpewAbility(ab, includeCooldownSpew, out IncendiaryTool spewTool))
                    {
                        continue;
                    }

                    result.Add(spewTool);
                }
            }

            return result;
        }

        private static bool TryExtractWeaponTool(ThingWithComps weapon, out IncendiaryTool tool)
        {
            tool = default;
            CompEquippable eq = weapon.GetComp<CompEquippable>();
            if (eq?.PrimaryVerb == null)
            {
                return false;
            }

            Verb verb = eq.PrimaryVerb;
            VerbProperties props = verb.verbProps;
            if (props == null || props.IsMeleeAttack || !IsIncendiaryByStatsOrTags(weapon.def, props))
            {
                return false;
            }

            ProjectileProperties proj = props.defaultProjectile?.projectile;
            float explosionRadius = proj != null ? Mathf.Max(0f, proj.explosionRadius) : 0f;

            tool = new IncendiaryTool
            {
                Weapon = weapon,
                Verb = verb,
                Range = Mathf.Max(1.5f, props.range),
                MinRange = Mathf.Max(0f, props.minRange),
                ExplosionRadius = explosionRadius,
                ForcedMissRadius = Mathf.Max(0f, props.ForcedMissRadius),
                SpewWidth = 0f,
                IsSpew = false
            };
            return true;
        }

        private static bool IsIncendiaryByStatsOrTags(ThingDef def, VerbProperties props)
        {
            ProjectileProperties proj = props.defaultProjectile?.projectile;
            if (proj != null)
            {
                if (proj.ai_IsIncendiary
                    || proj.damageDef == DamageDefOf.Flame
                    || proj.damageDef == DamageDefOf.Burn
                    || proj.postExplosionSpawnThingDef == ThingDefOf.Fire
                    || proj.preExplosionSpawnThingDef == ThingDefOf.Fire
                    || proj.explosionChanceToStartFire > 0f)
                {
                    return true;
                }
            }

            if (def?.weaponTags != null)
            {
                for (int i = 0; i < def.weaponTags.Count; i++)
                {
                    string tag = def.weaponTags[i];
                    if (!string.IsNullOrEmpty(tag))
                    {
                        string lower = tag.ToLowerInvariant();
                        if (lower.Contains("incendiary") || lower.Contains("flame") || lower.Contains("molotov"))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool TryExtractSpewAbility(Ability ab, bool includeCooldownSpew, out IncendiaryTool tool)
        {
            tool = default;
            CompAbilityEffect_FireSpew spewComp = ab.CompOfType<CompAbilityEffect_FireSpew>();
            bool isSpewVerb = ab.verb is Verb_SpewFire;

            if (spewComp == null && !isSpewVerb)
            {
                return false;
            }

            if (!includeCooldownSpew && !ab.CanCast)
            {
                return false;
            }

            float range = ab.verb?.verbProps?.range ?? 7.9f;
            float width = spewComp?.Props is CompProperties_AbilityFireSpew spewProps && spewProps.lineWidthEnd > 0f
                ? spewProps.lineWidthEnd
                : 2.9f;

            tool = new IncendiaryTool
            {
                Ability = ab,
                Verb = ab.verb,
                Range = Mathf.Max(1.5f, range),
                MinRange = Mathf.Max(0f, ab.verb?.verbProps?.minRange ?? 0f),
                ExplosionRadius = 0f,
                ForcedMissRadius = 0f,
                SpewWidth = width,
                IsSpew = true
            };
            return true;
        }
    }
}
