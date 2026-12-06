using RimWorld;
using Verse;

namespace ProjectTITAN
{
    // 拥有王者血脉的单位（0号原型体或零）在主基地时，给全体殖民者心情加成，离开后给短暂减益
    public class GameComponent_KingsBloodlinePresence : GameComponent
    {
        private const int CheckInterval = 250;
        private bool lastPresent = true;

        public GameComponent_KingsBloodlinePresence(Game game) { }

        public override void GameComponentTick()
        {
            if (Find.TickManager.TicksGame % CheckInterval != 0) return;

            HediffDef bloodline = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_KingsBloodline");
            ThoughtDef blessing = DefDatabase<ThoughtDef>.GetNamedSilentFail("TITAN_Thought_KingsBlessing");
            ThoughtDef away = DefDatabase<ThoughtDef>.GetNamedSilentFail("TITAN_Thought_KingsAway");
            if (bloodline == null || blessing == null || away == null) return;

            bool present = AnyHolderAtHome(bloodline);
            bool changed = present != lastPresent;
            lastPresent = present;

            foreach (Map map in Find.Maps)
            {
                foreach (Pawn pawn in map.mapPawns.FreeColonists)
                {
                    if (pawn == null || pawn.needs?.mood == null) continue;
                    if (pawn.health?.hediffSet?.HasHediff(bloodline) == true) continue;

                    MemoryThoughtHandler memories = pawn.needs.mood.thoughts.memories;
                    if (present)
                    {
                        RemoveAll(memories, away);
                        memories.TryGainMemory(blessing);
                    }
                    else
                    {
                        RemoveAll(memories, blessing);
                        if (changed) memories.TryGainMemory(away);
                    }
                }
            }
        }

        private static bool AnyHolderAtHome(HediffDef bloodline)
        {
            foreach (Map map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn.Faction != Faction.OfPlayer || pawn.Dead || pawn.health == null) continue;
                    if (pawn.health.hediffSet.HasHediff(bloodline)) return true;
                }
            }
            return false;
        }

        private static void RemoveAll(MemoryThoughtHandler memories, ThoughtDef def)
        {
            Thought_Memory memory = memories.GetFirstMemoryOfDef(def);
            while (memory != null)
            {
                memories.RemoveMemory(memory);
                memory = memories.GetFirstMemoryOfDef(def);
            }
        }
    }
}
