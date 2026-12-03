using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectTITAN
{
    // 0号（TITAN_ThrumboPrototype）在王者血脉觉醒后可选择永久转化为人形「零」
    [StaticConstructorOnStartup]
    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    public static class Patch_TitanZeroAscension
    {
        private static Texture2D cachedIcon;

        private static Texture2D GetIcon()
        {
            if (cachedIcon == null)
            {
                // 觉醒按钮使用「零」的人形正面像，替代原版蓝图图标
                cachedIcon = ContentFinder<Texture2D>.Get("UI/Icons/TITAN_ZeroPortrait", false);
                if (cachedIcon == null)
                {
                    ThingDef schema = DefDatabase<ThingDef>.GetNamedSilentFail("Schematic");
                    cachedIcon = schema?.uiIcon ?? BaseContent.BadTex;
                }
            }
            return cachedIcon;
        }

        static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo g in __result) yield return g;

            Pawn proto = __instance;
            if (proto.kindDef?.defName != "TITAN_ThrumboPrototype") yield break;
            if (proto.Faction != Faction.OfPlayer) yield break;
            if (proto.Map == null || proto.Dead) yield break;

            HediffDef kings = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_KingsBloodline");
            if (kings == null || proto.health?.hediffSet?.HasHediff(kings) != true) yield break;

            yield return new Command_Action
            {
                defaultLabel = "TITAN_Gizmo_AscendZero".Translate(),
                defaultDesc = "TITAN_Gizmo_AscendZeroDesc".Translate(),
                icon = GetIcon(),
                action = () =>
                {
                    Find.WindowStack.Add(new Dialog_MessageBox(
                        "TITAN_ZeroAscension_Dialog".Translate(),
                        "TITAN_ZeroAscension_Confirm".Translate(),
                        () => Ascend(proto),
                        "TITAN_ZeroAscension_Keep".Translate(),
                        null,
                        "TITAN_ZeroAscension_Title".Translate(),
                        false));
                }
            };
        }

        private static bool ZeroExists()
        {
            IEnumerable<Pawn> mapPawns = PawnsFinder.AllMaps_Spawned;
            IEnumerable<Pawn> worldPawns = Find.World?.worldPawns?.AllPawnsAlive ?? Enumerable.Empty<Pawn>();
            return mapPawns.Concat(worldPawns)
                .Any(p => p.kindDef?.defName == "TITAN_Zero" && !p.Dead);
        }

        private static void Ascend(Pawn proto)
        {
            if (proto.Map == null || proto.Dead) return;

            if (ZeroExists())
            {
                Messages.Message("TITAN_Message_ZeroAlreadyExists".Translate(), MessageTypeDefOf.RejectInput);
                return;
            }

            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("TITAN_Zero");
            if (kind?.race == null)
            {
                Log.Error("[TITAN] TITAN_Zero / TITAN_ZeroRace def missing.");
                return;
            }

            Map map = proto.Map;
            IntVec3 pos = proto.Position;
            Rot4 rot = proto.Rotation;

            Pawn zero = null;
            TitanPawnGuard.BeginAllowed();
            try
            {
                zero = PawnGenerator.GeneratePawn(kind, Faction.OfPlayer);
            }
            finally
            {
                TitanPawnGuard.EndAllowed();
            }
            if (zero == null) return;

            // 身份：性别、名字、年龄（继承 0号生物学年龄，下限 13 岁保证成年工作与发育）
            zero.gender = Gender.Female;
            zero.Name = new NameSingle("TITAN_Name_Zero".Translate());
            long ageTicks = Math.Max(proto.ageTracker.AgeBiologicalTicks, 13L * 3600000L);
            zero.ageTracker.AgeBiologicalTicks = ageTicks;
            zero.ageTracker.AgeChronologicalTicks = ageTicks;
            zero.story.bodyType = BodyTypeDefOf.Female;
            // 肤色：固定瓷白（其它模组的肢体/躯干绘制会读肤色，避免随机深色出现黑块）
            zero.story.skinColorOverride = new Color(0.98f, 0.96f, 0.94f);

            // 基因：清空生成器随机塞进来的基因，让她「干净」地觉醒
            // （她没有后代，基因没有传承意义，随机基因只会带来无关加成与界面噪音）
            if (ModsConfig.BiotechActive && zero.genes != null)
            {
                List<Gene> randomGenes = zero.genes.GenesListForReading;
                for (int i = randomGenes.Count - 1; i >= 0; i--)
                {
                    zero.genes.RemoveGene(randomGenes[i]);
                }
            }

            // 文化：跟随殖民地主流意识形态（生成器默认给随机文化）
            if (ModsConfig.IdeologyActive)
            {
                Ideo colonyIdeo = Faction.OfPlayer?.ideos?.PrimaryIdeo;
                if (colonyIdeo != null) zero.ideo?.SetIdeo(colonyIdeo);
            }

            BackstoryDef child = DefDatabase<BackstoryDef>.GetNamedSilentFail("TITAN_Zero_Childhood");
            BackstoryDef adult = DefDatabase<BackstoryDef>.GetNamedSilentFail("TITAN_Zero_Adulthood");
            if (child != null) zero.story.Childhood = child;
            if (adult != null) zero.story.Adulthood = adult;

            // 技能：刚成人形，一切从零；只有实验室观察与敲击兽天性留下的几项
            ResetSkills(zero);
            SetSkill(zero, SkillDefOf.Intellectual, 10, Passion.Major);
            SetSkill(zero, SkillDefOf.Animals, 10, Passion.Major);
            SetSkill(zero, SkillDefOf.Medicine, 8, Passion.Minor);
            SetSkill(zero, SkillDefOf.Plants, 6, Passion.Minor);
            SetSkill(zero, SkillDefOf.Melee, 12, Passion.None);
            SetSkill(zero, SkillDefOf.Social, 4, Passion.None);
            SetSkill(zero, SkillDefOf.Shooting, 0, Passion.None);
            // 特性：只给她设定里确定的两条（零之相 + 善良），先清掉生成器随机塞进来的
            ResetTraits(zero);
            GiveTrait(zero, "TITAN_ZeroAspect");
            GiveTrait(zero, "TITAN_ZeroBeastkin");
            GiveTrait(zero, "Kind");
            GiveTrait(zero, "TITAN_ZeroAppetite");

            GenSpawn.Spawn(zero, pos, map, rot);

            // 转移植入与王者血脉
            TransferHediff(proto, zero, "TITAN_Implant_CrimsonHeart");
            TransferHediff(proto, zero, "TITAN_Implant_VoidMembrane");
            TransferHediff(proto, zero, "TITAN_Implant_VerdantSpine");
            TransferHediff(proto, zero, "TITAN_KingsBloodline");

            // 不可孕育：可恋爱、可亲密，但泰坦造物的躯壳不会孕育新生命
            HediffDef vesselDef = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_ZeroVessel");
            if (vesselDef != null) zero.health.AddHediff(vesselDef);

            WriteRimTalkPersona(zero);

            Current.Game?.GetComponent<GameComponent_CodexTracker>()?.Discover("TITAN_Codex_Zero");

            // 旧兽形消散（无尸体、无心情惩罚）
            proto.DeSpawn();
            proto.Destroy(DestroyMode.Vanish);

            Find.LetterStack.ReceiveLetter(
                "TITAN_Letter_ZeroAscension".Translate(),
                "TITAN_Letter_ZeroAscension_Desc".Translate(),
                LetterDefOf.PositiveEvent,
                zero);
        }

        private static void ResetSkills(Pawn p)
        {
            if (p.skills?.skills == null) return;
            foreach (SkillRecord rec in p.skills.skills)
            {
                rec.Level = 0;
                rec.passion = Passion.None;
            }
        }

        private static void SetSkill(Pawn p, SkillDef def, int level, Passion passion)
        {
            SkillRecord rec = p.skills?.GetSkill(def);
            if (rec == null) return;
            rec.Level = level;
            rec.passion = passion;
        }

        // 觉醒时把 RimTalk 人格写进零身上（RimTalk 未安装时静默跳过）
        internal static void WriteRimTalkPersona(Pawn zero)
        {
            try
            {
                HediffDef personaDef = DefDatabase<HediffDef>.GetNamedSilentFail("RimTalk_PersonaData");
                if (personaDef == null || zero?.health?.hediffSet == null) return;

                string persona = "TITAN_Zero_Persona".Translate().RawText;
                if (string.IsNullOrEmpty(persona)) return;

                Hediff old = zero.health.hediffSet.GetFirstHediffOfDef(personaDef);
                if (old != null) zero.health.RemoveHediff(old);

                Hediff hd = HediffMaker.MakeHediff(personaDef, zero);
                if (hd == null) return;

                AccessTools.Field(hd.GetType(), "Personality")?.SetValue(hd, persona);
                AccessTools.Field(hd.GetType(), "TalkInitiationWeight")?.SetValue(hd, 0.8f);
                zero.health.AddHediff(hd);
            }
            catch (Exception ex)
            {
                Log.Warning("[TITAN] RimTalk persona inject failed: " + ex.Message);
            }
        }

        private static void ResetTraits(Pawn p)
        {
            TraitSet set = p.story?.traits;
            if (set?.allTraits == null) return;
            for (int i = set.allTraits.Count - 1; i >= 0; i--)
                set.RemoveTrait(set.allTraits[i]);
        }

        private static void GiveTrait(Pawn p, string defName)
        {
            TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            if (def != null && p.story?.traits != null)
                p.story.traits.GainTrait(new Trait(def));
        }

        private static void TransferHediff(Pawn from, Pawn to, string hediffDefName)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(hediffDefName);
            if (def == null) return;
            if (from.health?.hediffSet?.HasHediff(def) == true && to.health?.hediffSet?.HasHediff(def) != true)
                to.health.AddHediff(def);
        }
    }
}
