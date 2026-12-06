using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectTITAN
{
    [StaticConstructorOnStartup]
    public static class TitanPawnGuard
    {
        private static readonly HashSet<string> GuardedPawnKinds = new HashSet<string>
        {
            "TITAN_ThrumboPrototype",
            "TITAN_Spark",
            "TITAN_No7_AcidThrumbo",
            "TITAN_No13_SwampThrumbo",
            "TITAN_No26_ToyThrumbo",
            "TITAN_No42_AuroraThrumbo",
            "TITAN_No45_FireThrumbo",
            "TITAN_No50_DesertThrumbo",
            "TITAN_No64_PrairieThrumbo",
            "TITAN_No88_JungleThrumbo",
            "TITAN_Warlord",
            "TITAN_VoidWalker",
            "TITAN_Matriarch",
            "TITAN_Hunter"
        };

        [ThreadStatic]
        private static int allowDepth;

        public static void BeginAllowed()
        {
            allowDepth++;
        }

        public static void EndAllowed()
        {
            if (allowDepth > 0)
                allowDepth--;
        }

        public static bool IsAllowed => allowDepth > 0;

        static TitanPawnGuard()
        {
            var harmony = new Harmony("com.projecttitan.pawnguard");
            var original = AccessTools.Method(typeof(PawnGenerator), "GeneratePawn", new[] { typeof(PawnGenerationRequest) });
            var prefix = AccessTools.Method(typeof(TitanPawnGuard), "Prefix_GeneratePawn");
            var postfix = AccessTools.Method(typeof(TitanPawnGuard), "Postfix_GeneratePawn");
            if (original != null)
                harmony.Patch(original, prefix: new HarmonyMethod(prefix), postfix: new HarmonyMethod(postfix));
            Log.Message("[Project T.I.T.A.N.] PawnGuard loaded — TITAN pawns can only spawn via mod events.");
        }

        static bool Prefix_GeneratePawn(PawnGenerationRequest request, ref Pawn __result)
        {
            if (IsAllowed) return true;

            // 先确认是不是本模组管辖的TITAN kind，其他请求立即放行，避免误伤普通殖民者与婴儿
            PawnKindDef kind = request.KindDef;
            if (kind == null || !GuardedPawnKinds.Contains(kind.defName)) return true;

            // 分娩生成新生儿时必须放行，否则42号等可繁殖实验体会在分娩时触发空引用
            if ((request.AllowedDevelopmentalStages & DevelopmentalStage.Newborn) != 0) return true;

            Log.Warning($"[Project T.I.T.A.N.] Blocked unauthorized spawn of {kind.defName}. Only mod events can spawn TITAN experiment subjects.");
            __result = null;
            return false;
        }

        static void Postfix_GeneratePawn(Pawn __result)
        {
            if (__result != null && __result.kindDef?.defName == "TITAN_ThrumboPrototype")
                EnsurePrototypeSterile(__result);
        }

        // 只给0号原型体挂不育状态，其他敲击兽与特殊编号敲击兽都不动
        internal static void EnsurePrototypeSterile(Pawn pawn)
        {
            if (pawn?.health?.hediffSet == null) return;
            HediffDef sterile = DefDatabase<HediffDef>.GetNamedSilentFail("TITAN_PrototypeSterile");
            if (sterile == null || pawn.health.hediffSet.HasHediff(sterile)) return;
            pawn.health.AddHediff(sterile);
        }
    }
}
