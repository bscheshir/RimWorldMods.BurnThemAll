using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace BurnsHimAll
{
    public class JobDriver_BurnItem : JobDriver
    {
        private Thing TargetItem => job.GetTarget(TargetIndex.A).Thing;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetItem, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => !BurnLogic.HasBurnDesignation(TargetItem));

            Toil checkDone = Toils_General.Label();
            yield return checkDone;

            yield return Toils_Jump.JumpIf(Toils_General.Label(), () => BurnLogic.IsTargetCurrentlyBurning(TargetItem));

            Toil findSpot = Toils_General.Do(() =>
            {
                IncendiaryTool tool = BurnCalculator.FindBestTool(pawn, includeCooldownSpew: false);
                if (!tool.IsValid || BurnCalculator.TryFindSafeStandCell(pawn, TargetItem, tool, out IntVec3 standCell) != BurnPositionStatus.Ok)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                EquipInventoryWeaponIfNeeded(tool);
                job.SetTarget(TargetIndex.B, standCell);
            });
            yield return findSpot;

            Toil gotoSpot = Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            yield return gotoSpot;

            Toil attackTarget = Toils_General.Do(() =>
            {
                if (BurnLogic.IsTargetCurrentlyBurning(TargetItem))
                {
                    return;
                }

                IncendiaryTool tool = BurnCalculator.FindBestTool(pawn, includeCooldownSpew: false);
                if (!tool.IsValid)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                if (tool.Ability != null)
                {
                    tool.Ability.Activate(TargetItem, TargetItem);
                }
                else if (tool.Verb != null)
                {
                    tool.Verb.TryStartCastOn(TargetItem, surpriseAttack: false, canHitNonTargetPawns: true);
                }
            });
            attackTarget.defaultCompleteMode = ToilCompleteMode.Delay;
            attackTarget.defaultDuration = 90;
            attackTarget.WithProgressBarToilDelay(TargetIndex.A);
            attackTarget.AddPreTickAction(() =>
            {
                if (BurnLogic.IsTargetCurrentlyBurning(TargetItem))
                {
                    ReadyForNextToil();
                }
            });
            yield return attackTarget;

            yield return Toils_Jump.JumpIf(checkDone, () => !BurnLogic.IsTargetCurrentlyBurning(TargetItem) && !TargetItem.DestroyedOrNull());
        }

        private void EquipInventoryWeaponIfNeeded(IncendiaryTool tool)
        {
            if (tool.Weapon == null || pawn.equipment?.Primary == tool.Weapon)
            {
                return;
            }

            if (pawn.inventory != null && pawn.inventory.innerContainer.Contains(tool.Weapon))
            {
                pawn.inventory.innerContainer.Remove(tool.Weapon);
                if (pawn.equipment.Primary != null)
                {
                    ThingWithComps oldPrimary = pawn.equipment.Primary;
                    pawn.equipment.Remove(oldPrimary);
                    pawn.inventory.innerContainer.TryAdd(oldPrimary);
                }

                pawn.equipment.AddEquipment(tool.Weapon);
            }
        }
    }
}
