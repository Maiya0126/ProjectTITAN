using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ProjectTITAN
{
    // 冲角突进专用：瞄准时用半径圈直接标出冲锋距离（格数）
    public class Command_ZeroCharge : Command_Target
    {
        public Pawn casterPawn;
        public float radius;

        public override void ProcessInput(Event ev)
        {
            SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
            Find.DesignatorManager.Deselect();
            Find.Targeter.BeginTargeting(
                targetingParams,
                delegate (LocalTargetInfo t) { action(t); },
                delegate (LocalTargetInfo t)
                {
                    if (casterPawn != null && casterPawn.Spawned)
                    {
                        GenDraw.DrawRadiusRing(casterPawn.Position, radius, new Color(0.35f, 0.95f, 1f));
                    }
                },
                null,
                null,
                null,
                null,
                true,
                null,
                null);
        }
    }
}
