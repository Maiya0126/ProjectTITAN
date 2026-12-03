using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectTITAN
{
    // 共鸣护壳：原版没有可复用的「持续护盾」图层，这里用贴着 pawn 的护盾泡 Mote 做环绕视觉
    public class Hediff_ResonanceShell : HediffWithComps
    {
        private Mote shellMote;

        // 护盾泡：每 tick 维持一次，pawn 移动时由 MoteAttached 自动跟随
        public override void PostTick()
        {
            base.PostTick();
            Pawn p = pawn;
            if (p == null || !p.Spawned || p.Map == null) return;
            ThingDef moteDef = DefDatabase<ThingDef>.GetNamedSilentFail("TITAN_Mote_ResonanceShell");
            if (moteDef == null) return;
            if (shellMote == null || shellMote.Destroyed)
            {
                float scale = p.RaceProps != null && p.RaceProps.Humanlike ? 0.82f : 1.35f;
                shellMote = MoteMaker.MakeAttachedOverlay(p, moteDef, Vector3.zero, scale);
            }
            if (shellMote != null)
            {
                shellMote.Maintain();
            }
        }

        public override void PostRemoved()
        {
            base.PostRemoved();
            Pawn p = pawn;
            if (shellMote != null && !shellMote.Destroyed)
            {
                shellMote.Destroy(DestroyMode.Vanish);
                shellMote = null;
            }
            if (p == null || p.Map == null) return;
            EffecterDef fx = DefDatabase<EffecterDef>.GetNamedSilentFail("Shield_Break");
            if (fx == null) return;
            TargetInfo ti = new TargetInfo(p);
            Effecter e = fx.Spawn(p.Position, p.Map, 1f);
            e.Trigger(ti, ti);
            e.Cleanup();
        }
    }
}
