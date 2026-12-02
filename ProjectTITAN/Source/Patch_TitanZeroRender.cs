using HarmonyLib;
using Verse;

namespace ProjectTITAN
{
    // 「零」使用自建的整图渲染树，但动态节点（Hediff/特性/基因/装备）仍会被
    // DynamicPawnRenderNodeSetup 追加进来，导致头上出现原版头、眼睛、眉毛、手一类异物。
    // 这里对所有节点做白名单：只允许容器节点和本模组整图节点绘制。
    [HarmonyPatch(typeof(PawnRenderNodeWorker), nameof(PawnRenderNodeWorker.CanDrawNow))]
    public static class Patch_TitanZeroRenderNodes
    {
        public static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
        {
            if (!__result) return;
            Pawn pawn = parms.pawn;
            if (pawn?.def?.defName != "TITAN_ZeroRace") return;
            if (node == null) return;

            // 容器/根节点不画东西，但必须放行，否则子节点永远不会被遍历
            if (!node.Props.useGraphic) return;
            if (node.parent == null) return;

            string path = node.Props.texPath;
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Things/Pawn/TITAN_ZeroRace"))
            {
                __result = false;
            }
        }
    }
}
