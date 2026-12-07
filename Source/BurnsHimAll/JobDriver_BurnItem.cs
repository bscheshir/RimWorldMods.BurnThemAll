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
            Toil endJob = Toils_General.Label();

            yield return checkDone;
            yield return Toils_Jump.JumpIf(endJob, () => BurnLogic.IsTargetCurrentlyBurning(TargetItem));

            Toil findSpot = Toils_General.Do(() =>
            {
                IncendiaryTool tool = BurnCalculator_Tools.FindBestTool(pawn, includeCooldownSpew: false);
                if (!tool.IsValid || BurnCalculator.TryFindSafeStandAndAim(pawn, TargetItem, tool, out IntVec3 standCell, out IntVec3 aimCell) != BurnPositionStatus.Ok)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                EquipInventoryWeaponIfNeeded(tool);
                job.SetTarget(TargetIndex.B, standCell);
                job.SetTarget(TargetIndex.C, aimCell);
            });
            yield return findSpot;

            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);

            Toil castAttack = new Toil();
            castAttack.initAction = () =>
            {
                if (BurnLogic.IsTargetCurrentlyBurning(TargetItem))
                {
                    ReadyForNextToil();
                    return;
                }

                IncendiaryTool tool = BurnCalculator_Tools.FindBestTool(pawn, includeCooldownSpew: false);
                if (!tool.IsValid)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                LocalTargetInfo aimTarget = job.GetTarget(TargetIndex.C).IsValid
                    ? job.GetTarget(TargetIndex.C)
                    : new LocalTargetInfo(TargetItem);

                pawn.rotationTracker.FaceTarget(aimTarget);
                if (tool.Ability != null)
                {
                    tool.Ability.Activate(aimTarget, aimTarget);
                }
                else if (tool.Verb != null)
                {
                    tool.Verb.TryStartCastOn(aimTarget, surpriseAttack: false, canHitNonTargetPawns: true);
                }
            };
            castAttack.tickAction = () =>
            {
                if (BurnLogic.IsTargetCurrentlyBurning(TargetItem) || !pawn.stances.FullBodyBusy)
                {
                    ReadyForNextToil();
                }
            };
            castAttack.defaultCompleteMode = ToilCompleteMode.Never;
            yield return castAttack;

            Toil waitIgnition = Toils_General.Wait(60);
            waitIgnition.AddPreTickAction(() =>
            {
                if (BurnLogic.IsTargetCurrentlyBurning(TargetItem))
                {
                    ReadyForNextToil();
                }
            });
            yield return waitIgnition;

            yield return Toils_Jump.JumpIf(checkDone, () => !BurnLogic.IsTargetCurrentlyBurning(TargetItem) && !TargetItem.DestroyedOrNull());
            yield return endJob;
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
