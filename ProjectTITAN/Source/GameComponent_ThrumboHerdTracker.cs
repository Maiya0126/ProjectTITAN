using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
using UnityEngine;

namespace ProjectTITAN
{
    public class GameComponent_ThrumboHerdTracker : GameComponent
    {
        private int currentTier = 0;
        public int CurrentTier => currentTier;
        private int lastThrumboCount = -1;
        private bool needsReapply = true;
        public bool NeedsReapply => needsReapply;
        private static readonly int[] TierThresholds = { 10, 20, 50 };
        private static readonly string[] TierHediffs = { "TITAN_HerdBuff_Tier1", "TITAN_HerdBuff_Tier2", "TITAN_HerdBuff_Tier3" };
        private static readonly string[] TierThoughts = { "TITAN_HerdMood_Tier1", "TITAN_HerdMood_Tier2", "TITAN_HerdMood_Tier3" };
        private static readonly string[] TierLetters = { "TITAN_HerdAchievement_Tier1", "TITAN_HerdAchievement_Tier2", "TITAN_HerdAchievement_Tier3" };

        public GameComponent_ThrumboHerdTracker(Game game) { }

        private bool zeroMigrated;
        private bool prototypeSterilityMigrated;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref currentTier, "currentTier", 0);
            Scribe_Values.Look(ref lastThrumboCount, "lastThrumboCount", -1);
            Scribe_Values.Look(ref needsReapply, "needsReapply", true);
            Scribe_Values.Look(ref zeroMigrated, "zeroMigrated", false);
            Scribe_Values.Look(ref prototypeSterilityMigrated, "prototypeSterilityMigrated", false);
        }

        // 老存档迁移：早期觉醒的「零」缺少无孕之躯与新版人格权重，读档时一次补齐
        public override void FinalizeInit()
        {
            base.FinalizeInit();
            if (!prototypeSterilityMigrated)
            {
                prototypeSterilityMigrated = true;
                MigratePrototypeSterility();
            }
            if (zeroMigrated) return;
            zeroMigrated = true;
            MigrateExistingZeros();
        }

        private void MigrateExistingZeros()
        {
            HediffDef vessel = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_ZeroVessel");
            TraitDef appetite = DefDatabase<TraitDef>.GetNamedSilentFail("TITAN_ZeroAppetite");
            HediffDef kings = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_KingsBloodline");
            IEnumerable<Pawn> zeros = Find.Maps
                .SelectMany(m => m.mapPawns.AllPawnsSpawned)
                .Concat(Find.World?.worldPawns?.AllPawnsAlive ?? Enumerable.Empty<Pawn>())
                .Where(p => p.kindDef?.defName == "TITAN_Zero");

            foreach (Pawn zero in zeros)
            {
                if (vessel != null && !zero.health.hediffSet.HasHediff(vessel))
                    zero.health.AddHediff(vessel);
                if (appetite != null && zero.story?.traits != null && !zero.story.traits.HasTrait(appetite))
                    zero.story.traits.GainTrait(new Trait(appetite, 0, false));
                // 老存档的王者血脉里没有新增的共鸣低语/王权号令 comp，重建一次让技能按钮出现
                if (kings != null)
                {
                    Hediff old = zero.health.hediffSet.GetFirstHediffOfDef(kings);
                    HediffWithComps oldComps = old as HediffWithComps;
                    if (oldComps != null && oldComps.comps.FindAll(c => c is HediffComp_ZeroAbility).Count < kings.comps.FindAll(c => c is HediffCompProperties_ZeroAbility).Count)
                    {
                        HediffComp_ZeroAbility.SuppressLearnMessage = true;
                        try
                        {
                            zero.health.RemoveHediff(old);
                            zero.health.AddHediff(kings);
                        }
                        finally
                        {
                            HediffComp_ZeroAbility.SuppressLearnMessage = false;
                        }
                    }
                }
                Patch_TitanZeroAscension.WriteRimTalkPersona(zero);
            }
        }

        // 老存档迁移：给已存在的0号原型体补挂不育状态，其他实验体不动
        private void MigratePrototypeSterility()
        {
            IEnumerable<Pawn> prototypes = Find.Maps
                .SelectMany(m => m.mapPawns.AllPawnsSpawned)
                .Concat(Find.World?.worldPawns?.AllPawnsAlive ?? Enumerable.Empty<Pawn>())
                .Where(p => p.kindDef?.defName == "TITAN_ThrumboPrototype");

            foreach (Pawn prototype in prototypes)
            {
                TitanPawnGuard.EnsurePrototypeSterile(prototype);
            }
        }

        public void TickHerd()
        {
            if (needsReapply && currentTier > 0)
            {
                needsReapply = false;
                ApplyNewBuffs(currentTier);
            }

            int count = CountColonyThrumbos();
            if (count != lastThrumboCount)
            {
                lastThrumboCount = count;

                int newTier = 0;
                for (int i = TierThresholds.Length - 1; i >= 0; i--)
                {
                    if (count >= TierThresholds[i]) { newTier = i + 1; break; }
                }

                if (newTier > currentTier)
                {
                    ApplyTierChange(currentTier, newTier);
                    currentTier = newTier;
                }
                else if (newTier < currentTier)
                {
                    RemoveOldBuffs(currentTier);
                    ApplyNewBuffs(newTier);
                    currentTier = newTier;
                }
            }

            if (currentTier > 0)
            {
                EnsureAllHaveBuff(currentTier);
            }
        }

        private int CountColonyThrumbos()
        {
            return Find.Maps
                .SelectMany(m => TitanImplantUtils.ColonyThrumboKindPawns(m))
                .Count();
        }

        private void ApplyTierChange(int oldTier, int newTier)
        {
            for (int i = 0; i < newTier; i++)
            {
                var tracker = Current.Game.GetComponent<GameComponent_CodexTracker>();
                if (tracker != null && !tracker.IsTierAchieved(TierHediffs[i]))
                {
                    tracker.AchieveTier(TierHediffs[i]);
                    SendAchievementLetter(i);
                }
            }

            RemoveOldBuffs(oldTier);
            ApplyNewBuffs(newTier);
        }

        private void RemoveOldBuffs(int oldTier)
        {
            for (int i = 0; i < TierHediffs.Length; i++)
            {
                HediffDef buffDef = DefDatabase<HediffDef>.GetNamedSilentFail(TierHediffs[i]);
                ThoughtDef thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(TierThoughts[i]);
                if (buffDef != null)
                {
                    foreach (var pawn in Find.Maps.SelectMany(m => TitanImplantUtils.ColonyThrumboKindPawns(m)))
                        RemoveHediff(pawn, buffDef);
                }
                if (thoughtDef != null)
                {
                    foreach (var pawn in Find.Maps.SelectMany(m => m.mapPawns.FreeColonists))
                        RemoveMemoryThought(pawn, thoughtDef);
                }
            }
        }

        private void ApplyNewBuffs(int newTier)
        {
            if (newTier <= 0 || newTier > TierHediffs.Length) return;
            int idx = newTier - 1;

            HediffDef buffDef = DefDatabase<HediffDef>.GetNamedSilentFail(TierHediffs[idx]);
            ThoughtDef thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(TierThoughts[idx]);

            if (buffDef != null)
            {
                foreach (var pawn in Find.Maps.SelectMany(m => TitanImplantUtils.ColonyThrumboKindPawns(m)))
                    pawn.health.GetOrAddHediff(buffDef).Severity = 1.0f;
            }
            if (thoughtDef != null)
            {
                foreach (var pawn in Find.Maps.SelectMany(m => m.mapPawns.FreeColonists))
                {
                    pawn.needs.mood.thoughts.memories.TryGainMemory(thoughtDef);
                }
            }
        }

        private void RemoveHediff(Pawn pawn, HediffDef def)
        {
            var hediff = pawn.health.hediffSet.GetFirstHediffOfDef(def);
            if (hediff != null) pawn.health.RemoveHediff(hediff);
        }

        private void RemoveMemoryThought(Pawn pawn, ThoughtDef def)
        {
            var memory = pawn.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(def);
            if (memory != null) pawn.needs.mood.thoughts.memories.RemoveMemory(memory);
        }

        private void SendAchievementLetter(int tierIndex)
        {
            string titleKey = "TITAN_Letter_HerdAchievement_Title";
            string descKey = TierLetters[tierIndex];
            Find.LetterStack.ReceiveLetter(
                titleKey.Translate(),
                descKey.Translate(),
                LetterDefOf.PositiveEvent
            );
        }

        private void EnsureAllHaveBuff(int tier)
        {
            int idx = tier - 1;
            HediffDef buffDef = DefDatabase<HediffDef>.GetNamedSilentFail(TierHediffs[idx]);
            if (buffDef != null)
            {
                foreach (var pawn in Find.Maps.SelectMany(m => TitanImplantUtils.ColonyThrumboKindPawns(m)))
                {
                    if (!pawn.health.hediffSet.HasHediff(buffDef))
                        pawn.health.GetOrAddHediff(buffDef).Severity = 1.0f;
                }
            }
            ThoughtDef thoughtDef = DefDatabase<ThoughtDef>.GetNamedSilentFail(TierThoughts[idx]);
            if (thoughtDef != null)
            {
                foreach (var pawn in Find.Maps.SelectMany(m => m.mapPawns.FreeColonists))
                {
                    pawn.needs.mood.thoughts.memories.TryGainMemory(thoughtDef);
                }
            }
        }
    }
}