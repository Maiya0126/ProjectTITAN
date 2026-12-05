using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ProjectTITAN
{
    // 三条泰坦技能挂在三项植入上：兽形 0号 范围大、人形 零 范围小但更强。
    // 用 HediffComp 提供 gizmo，植入被转移到人形时技能自动跟随。
    public class HediffCompProperties_ZeroAbility : HediffCompProperties
    {
        public string kind = "Charge";

        public HediffCompProperties_ZeroAbility()
        {
            compClass = typeof(HediffComp_ZeroAbility);
        }
    }

    public class HediffCompProperties_ZeroWhisper : HediffCompProperties_ZeroAbility
    {
        public HediffCompProperties_ZeroWhisper()
        {
            kind = "Whisper";
            compClass = typeof(HediffComp_ZeroWhisper);
        }
    }

    public class HediffComp_ZeroWhisper : HediffComp_ZeroAbility
    {
    }

    public class HediffCompProperties_ZeroDecree : HediffCompProperties_ZeroAbility
    {
        public HediffCompProperties_ZeroDecree()
        {
            kind = "Decree";
            compClass = typeof(HediffComp_ZeroDecree);
        }
    }

    public class HediffComp_ZeroDecree : HediffComp_ZeroAbility
    {
    }

    public class HediffComp_ZeroAbility : HediffComp
    {
        private int lastUsedTick = -99999;

        // 迁移时重建王者血脉会重新触发 CompPostPostAdd，用它压掉一次性的「学会技能」提示
        public static bool SuppressLearnMessage;

        private HediffCompProperties_ZeroAbility ZProps => props as HediffCompProperties_ZeroAbility;

        private static bool IsHumanForm(Pawn p)
        {
            return p.kindDef?.defName == "TITAN_Zero";
        }

        private int CooldownTicks
        {
            get
            {
                string kind = ZProps.kind;
                if (kind == "Charge") return 900;
                if (kind == "Shell") return 1800;
                if (kind == "Whisper") return 1800;
                if (kind == "Decree") return 2400;
                return 1200;
            }
        }

        private string LabelKey
        {
            get
            {
                string kind = ZProps.kind;
                if (kind == "Charge") return "TITAN_Ability_HornCharge";
                if (kind == "Shell") return "TITAN_Ability_ResonanceShell";
                if (kind == "Whisper") return "TITAN_Ability_ResonanceWhisper";
                if (kind == "Decree") return "TITAN_Ability_RoyalDecree";
                return "TITAN_Ability_HerdTremor";
            }
        }

        private string DescKey => LabelKey + "_Desc";

        private Texture2D Icon()
        {
            string kind = ZProps.kind;
            string path = "UI/Icons/TITAN_Ability_" + kind;
            return ContentFinder<Texture2D>.Get(path, false) ?? BaseContent.BadTex;
        }

        // 只有泰坦计划的 0号原型体与她的人形「零」能学会并使用这些能力
        private static bool IsZeroLine(Pawn p)
        {
            string kind = p?.kindDef?.defName;
            return kind == "TITAN_ThrumboPrototype" || kind == "TITAN_Zero";
        }

        // 获得植入的那一刻提示玩家：多了一条可用能力
        public override void CompPostPostAdd(DamageInfo? dinfo)
        {
            base.CompPostPostAdd(dinfo);
            Pawn pawn = parent?.pawn;
            if (pawn == null || pawn.Dead) return;
            if (!IsZeroLine(pawn)) return;
            if (SuppressLearnMessage) return;
            Messages.Message(
                "TITAN_Message_AbilityLearned".Translate(pawn.LabelShortCap, LabelKey.Translate()),
                pawn,
                MessageTypeDefOf.PositiveEvent);
        }

        public IEnumerable<Gizmo> GetAbilityGizmos()
        {
            Pawn pawn = parent?.pawn;
            if (pawn == null || pawn.Dead) yield break;
            if (!IsZeroLine(pawn)) yield break;

            int remain = CooldownTicks - (Find.TickManager.TicksGame - lastUsedTick);

            // 觉醒后的两条人形专属技能：只有「零」可以使用
            if ((ZProps.kind == "Whisper" || ZProps.kind == "Decree") && !IsHumanForm(pawn))
            {
                yield break;
            }

            // 冲角突进：改为指定目标方向
            if (ZProps.kind == "Charge")
            {
                Command_ZeroCharge chargeCmd = new Command_ZeroCharge
                {
                    casterPawn = pawn,
                    radius = IsHumanForm(pawn) ? 6f : 12f,
                    defaultLabel = LabelKey.Translate() + " (" + (IsHumanForm(pawn) ? 6 : 12) + ")",
                    defaultDesc = DescKey.Translate(),
                    icon = Icon(),
                    targetingParams = new TargetingParameters
                    {
                        canTargetLocations = true,
                        canTargetSelf = false,
                        validator = (TargetInfo t) => t.Cell.InBounds(pawn.Map)
                    },
                    action = delegate (LocalTargetInfo t) { CastAt(pawn, t); }
                };
                if (remain > 0) chargeCmd.Disable(LabelKey.Translate() + " (" + (remain / 60) + "s)");
                yield return chargeCmd;
                yield break;
            }

            Command_Action cmd = new Command_Action
            {
                defaultLabel = LabelKey.Translate(),
                defaultDesc = DescKey.Translate(),
                icon = Icon(),
                action = delegate { Cast(pawn); }
            };
            if (remain > 0)
            {
                cmd.Disable(LabelKey.Translate() + " (" + (remain / 60) + "s)");
            }
            yield return cmd;
        }

        private void CastAt(Pawn pawn, LocalTargetInfo target)
        {
            if (pawn.Map == null) return;
            if (target.IsValid && target.Cell != pawn.Position)
            {
                pawn.Rotation = Rot4.FromAngleFlat((target.Cell - pawn.Position).AngleFlat);
            }
            Cast(pawn);
        }

        private void Cast(Pawn pawn)
        {
            Map map = pawn.Map;
            if (map == null) return;
            bool human = IsHumanForm(pawn);
            lastUsedTick = Find.TickManager.TicksGame;

            if (ZProps.kind == "Charge") DoCharge(pawn, map, human);
            else if (ZProps.kind == "Shell") DoShell(pawn, human);
            else if (ZProps.kind == "Whisper") DoWhisper(pawn, map);
            else if (ZProps.kind == "Decree") DoDecree(pawn, map);
            else DoTremor(pawn, map, human);
        }

        private void DoCharge(Pawn pawn, Map map, bool human)
        {
            int range = human ? 6 : 12;
            float damage = human ? 18f : 12f;
            IntVec3 facing = pawn.Rotation.FacingCell;
            IntVec3 target = pawn.Position + facing * range;
            if (!target.InBounds(map) || !target.Standable(map))
            {
                target = CellFinder.RandomClosewalkCellNear(pawn.Position + facing * range, map, 3);
            }
            if (!target.IsValid || !target.InBounds(map) || !target.Standable(map) || target == pawn.Position)
            {
                target = CellFinder.RandomClosewalkCellNear(pawn.Position, map, range);
            }
            if (!target.IsValid) return;

            // 视觉反馈：起点的尘土与落点的冲击
            FleckMaker.ThrowDustPuff(pawn.Position.ToVector3Shifted(), map, 2f);
            FleckMaker.ThrowDustPuffThick(target.ToVector3Shifted(), map, 3f, Color.white);
            FleckMaker.ThrowMicroSparks(target.ToVector3Shifted(), map);

            pawn.jobs?.StopAll();
            pawn.Position = target;
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(target, map, human ? 1.9f : 2.9f, true))
            {
                Pawn victim = thing as Pawn;
                if (victim == null || victim == pawn || !victim.HostileTo(pawn)) continue;
                victim.TakeDamage(new DamageInfo(DamageDefOf.Blunt, damage, 0.4f, -1f, pawn));
                victim.stances?.stunner?.StunFor(human ? 90 : 60, pawn);
            }
        }

        private void DoShell(Pawn pawn, bool human)
        {
            HediffDef shell = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_Buff_ResonanceShell");
            if (shell == null) return;
            Hediff hediff = pawn.health.hediffSet.GetFirstHediffOfDef(shell);
            if (hediff == null)
            {
                hediff = HediffMaker.MakeHediff(shell, pawn);
                pawn.health.AddHediff(hediff);
            }
            HediffComp_Disappears disappears = hediff.TryGetComp<HediffComp_Disappears>();
            if (disappears != null)
            {
                disappears.ticksToDisappear = human ? 900 : 480;
            }

            // 开启时用原版护盾生成特效做视觉反馈
            Map map = pawn.Map;
            if (map != null)
            {
                EffecterDef onFx = DefDatabase<EffecterDef>.GetNamedSilentFail("BulletShieldGenerator_Reactivate");
                if (onFx != null)
                {
                    TargetInfo ti = new TargetInfo(pawn);
                    Effecter e = onFx.Spawn(pawn.Position, map, human ? 1f : 1.4f);
                    e.Trigger(ti, ti);
                    e.Cleanup();
                }
            }
        }

        private void DoTremor(Pawn pawn, Map map, bool human)
        {
            float radius = human ? 3.9f : 7.9f;
            int stun = human ? 180 : 120;

            // 视觉反馈：清亮的声波尘环（与共鸣低语的显示效果互换）
            for (int i = 0; i < 16; i++)
            {
                float angle = i * 22.5f * Mathf.Deg2Rad;
                IntVec3 ring = pawn.Position + new IntVec3(Mathf.RoundToInt(Mathf.Cos(angle) * radius), 0, Mathf.RoundToInt(Mathf.Sin(angle) * radius));
                if (ring.InBounds(map)) FleckMaker.ThrowDustPuff(ring.ToVector3Shifted(), map, 1.1f);
            }
            FleckMaker.ThrowDustPuffThick(pawn.Position.ToVector3Shifted(), map, human ? 2.4f : 3.4f, new Color(0.72f, 0.95f, 1f));

            EffecterDef wave = DefDatabase<EffecterDef>.GetNamedSilentFail("PsychicRitual_Complete");
            if (wave != null)
            {
                TargetInfo ti = new TargetInfo(pawn);
                Effecter fx = wave.Spawn(pawn.Position, map, human ? 0.8f : 1.1f);
                fx.Trigger(ti, ti);
                fx.Cleanup();
            }

            // 复用原版低鸣/嚎叫音效，配合扩散尘浪
            // 1.7 的 SoundStarter/SoundInfo 不在 Assembly-CSharp 公开类型里，无法安全调用音效；此处只做粒子反馈

            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(pawn.Position, map, radius, true))
            {
                Pawn victim = thing as Pawn;
                if (victim == null || victim == pawn || !victim.HostileTo(pawn)) continue;
                victim.stances?.stunner?.StunFor(stun, pawn);
            }
        }

        // 共鸣低语（人形专属）：安抚周围动物与友军，缓解疼痛、提振心情
        private void DoWhisper(Pawn pawn, Map map)
        {
            const float radius = 7f;

            // 视觉：厚重的尘浪与鸣响（与兽群低鸣的显示效果互换）
            FleckMaker.ThrowDustPuffThick(pawn.Position.ToVector3Shifted(), map, 3f, new Color(0.85f, 0.8f, 1f));
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f * Mathf.Deg2Rad;
                IntVec3 ring = pawn.Position + new IntVec3(Mathf.RoundToInt(Mathf.Cos(angle) * 3.9f), 0, Mathf.RoundToInt(Mathf.Sin(angle) * 3.9f));
                if (ring.InBounds(map)) FleckMaker.ThrowDustPuff(ring.ToVector3Shifted(), map, 1.6f);
            }
            FleckMaker.ThrowMicroSparks(pawn.Position.ToVector3Shifted(), map);

            // 音效：复用原版带音效的咆哮 Effecter
            EffecterDef roar = DefDatabase<EffecterDef>.GetNamedSilentFail("AnimalRoar")
                ?? DefDatabase<EffecterDef>.GetNamedSilentFail("TerrorRoar");
            if (roar != null)
            {
                TargetInfo ti = new TargetInfo(pawn);
                Effecter fx = roar.Spawn(pawn.Position, map, 0.8f);
                fx.Trigger(ti, ti);
                fx.Cleanup();
            }

            HediffDef calm = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_Buff_ResonanceWhisper");
            ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("TITAN_Thought_ResonanceWhisper");
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(pawn.Position, map, radius, true))
            {
                Pawn other = thing as Pawn;
                if (other == null || other == pawn || other.Dead || other.Destroyed) continue;
                if (other.HostileTo(pawn)) continue;
                if (!other.RaceProps.Animal && !other.RaceProps.Humanlike) continue;

                if (calm != null)
                {
                    Hediff h = other.health.hediffSet.GetFirstHediffOfDef(calm) ?? other.health.AddHediff(calm);
                    HediffComp_Disappears d = h.TryGetComp<HediffComp_Disappears>();
                    if (d != null) d.ticksToDisappear = 600;
                }
                if (thought != null && other.RaceProps.Humanlike && other.needs?.mood?.thoughts?.memories != null)
                {
                    other.needs.mood.thoughts.memories.TryGainMemory(thought, pawn);
                }
                if (other.RaceProps.Animal && other.mindState?.mentalStateHandler != null && other.mindState.mentalStateHandler.InMentalState)
                {
                    other.mindState.mentalStateHandler.Reset();
                }
            }
        }

        // 王权号令（人形专属）：给周围友军下达号令，短时间提升移动与近战
        private void DoDecree(Pawn pawn, Map map)
        {
            const float radius = 12f;

            for (int i = 0; i < 20; i++)
            {
                float angle = i * 18f * Mathf.Deg2Rad;
                IntVec3 ring = pawn.Position + new IntVec3(Mathf.RoundToInt(Mathf.Cos(angle) * 4.4f), 0, Mathf.RoundToInt(Mathf.Sin(angle) * 4.4f));
                if (ring.InBounds(map)) FleckMaker.ThrowDustPuff(ring.ToVector3Shifted(), map, 1.4f);
            }
            FleckMaker.ThrowDustPuffThick(pawn.Position.ToVector3Shifted(), map, 3.2f, new Color(1f, 0.82f, 0.32f));

            EffecterDef fx = DefDatabase<EffecterDef>.GetNamedSilentFail("BulletShieldGenerator_Reactivate");
            if (fx != null)
            {
                TargetInfo ti = new TargetInfo(pawn);
                Effecter e = fx.Spawn(pawn.Position, map, 1.2f);
                e.Trigger(ti, ti);
                e.Cleanup();
            }

            HediffDef buff = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_Buff_RoyalDecree");
            if (buff == null) return;
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(pawn.Position, map, radius, true))
            {
                Pawn other = thing as Pawn;
                if (other == null || other == pawn || other.Dead || other.Destroyed) continue;
                if (!other.RaceProps.Humanlike) continue;
                if (other.Faction != pawn.Faction) continue;

                Hediff h = other.health.hediffSet.GetFirstHediffOfDef(buff) ?? other.health.AddHediff(buff);
                HediffComp_Disappears d = h.TryGetComp<HediffComp_Disappears>();
                if (d != null) d.ticksToDisappear = 900;
            }
        }

        public override void CompExposeData()
        {
            Scribe_Values.Look(ref lastUsedTick, "lastUsedTick", -99999);
        }
    }

    // HediffComp 本身没有 gizmo 入口，这里统一从 pawn 的 hediff 里收集技能按钮
    [HarmonyPatch(typeof(Pawn), "GetGizmos")]
    public static class Patch_ZeroAbilityGizmos
    {
        static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo g in __result) yield return g;
            if (__instance?.health?.hediffSet?.hediffs == null) yield break;
            foreach (Hediff hediff in __instance.health.hediffSet.hediffs)
            {
                HediffWithComps hwc = hediff as HediffWithComps;
                if (hwc?.comps == null) continue;
                foreach (HediffComp c in hwc.comps)
                {
                    HediffComp_ZeroAbility comp = c as HediffComp_ZeroAbility;
                    if (comp == null) continue;
                    foreach (Gizmo g in comp.GetAbilityGizmos()) yield return g;
                }
            }
        }
    }
}
