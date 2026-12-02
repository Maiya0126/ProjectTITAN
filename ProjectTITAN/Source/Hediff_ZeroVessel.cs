using Verse;

namespace ProjectTITAN
{
    // 「无孕之躯」：零的繁殖力恒为零，但刻意不在健康页显示，
    // 避免玩家在健康界面把这个 hediff 摘掉。
    public class Hediff_ZeroVessel : HediffWithComps
    {
        public override bool Visible => false;

        public override bool ShouldRemove => false;
    }
}
