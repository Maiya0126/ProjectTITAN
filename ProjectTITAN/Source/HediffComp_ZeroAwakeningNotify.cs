using RimWorld;
using Verse;

namespace ProjectTITAN
{
    // 王者血脉第一次出现在0号身上时，用一封带故事性的信件告诉玩家：她可以变了。
    public class HediffCompProperties_ZeroAwakeningNotify : HediffCompProperties
    {
        public HediffCompProperties_ZeroAwakeningNotify()
        {
            compClass = typeof(HediffComp_ZeroAwakeningNotify);
        }
    }

    public class HediffComp_ZeroAwakeningNotify : HediffComp
    {
        private bool notified;

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref notified, "notified", false);
        }

        public override void CompPostPostAdd(DamageInfo? dinfo)
        {
            base.CompPostPostAdd(dinfo);
            if (notified) return;

            Pawn pawn = parent?.pawn;
            if (pawn == null || pawn.Dead) return;
            if (pawn.kindDef?.defName != "TITAN_ThrumboPrototype") return;
            if (pawn.Faction != Faction.OfPlayer) return;

            notified = true;
            Find.LetterStack.ReceiveLetter(
                "TITAN_Letter_ZeroAwakening_Title".Translate(),
                "TITAN_Letter_ZeroAwakening_Text".Translate(),
                LetterDefOf.PositiveEvent,
                pawn);
        }
    }
}
