using HarmonyLib;
using RimWorld;
using Verse;

namespace ProjectTITAN
{
    // 人形零身上的「裙子」是她自己的毛皮，不该按裸露判定。
    // 意识形态的社交看法由观察者发起，但暴露判定查的是目标（零），
    // 所以在四个 HasUncovered* 静态判定上统一短路：目标是零就视为已遮蔽。
    // 零看别人裸体时仍走原版逻辑，不会影响她对其他人的看法。
    internal static class ZeroNudity
    {
        public static bool IsZero(Pawn p)
        {
            return p != null && p.kindDef != null && p.kindDef.defName == "TITAN_Zero";
        }
    }

    [HarmonyPatch(typeof(ThoughtWorker_Precept_GroinUncovered), nameof(ThoughtWorker_Precept_GroinUncovered.HasUncoveredGroin))]
    public static class Patch_ZeroNudity_Groin
    {
        public static void Postfix(Pawn p, ref bool __result)
        {
            if (__result && ZeroNudity.IsZero(p)) __result = false;
        }
    }

    [HarmonyPatch(typeof(ThoughtWorker_Precept_GroinOrChestUncovered), nameof(ThoughtWorker_Precept_GroinOrChestUncovered.HasUncoveredGroinOrChest))]
    public static class Patch_ZeroNudity_GroinOrChest
    {
        public static void Postfix(Pawn p, ref bool __result)
        {
            if (__result && ZeroNudity.IsZero(p)) __result = false;
        }
    }

    [HarmonyPatch(typeof(ThoughtWorker_Precept_GroinChestOrHairUncovered), nameof(ThoughtWorker_Precept_GroinChestOrHairUncovered.HasUncoveredGroinChestOrHair))]
    public static class Patch_ZeroNudity_GroinChestOrHair
    {
        public static void Postfix(Pawn p, ref bool __result)
        {
            if (__result && ZeroNudity.IsZero(p)) __result = false;
        }
    }

    [HarmonyPatch(typeof(ThoughtWorker_Precept_GroinChestHairOrFaceUncovered), nameof(ThoughtWorker_Precept_GroinChestHairOrFaceUncovered.HasUncoveredGroinChestHairOrFace))]
    public static class Patch_ZeroNudity_GroinChestHairOrFace
    {
        public static void Postfix(Pawn p, ref bool __result)
        {
            if (__result && ZeroNudity.IsZero(p)) __result = false;
        }
    }
}
