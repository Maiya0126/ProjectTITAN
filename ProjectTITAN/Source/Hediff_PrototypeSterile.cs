using Verse;

namespace ProjectTITAN
{
    // 「原型体绝育」：只给0号原型体挂，永久不育，但不在健康页显示，
    // 避免玩家在健康界面把这个 hediff 摘掉。
    public class Hediff_PrototypeSterile : HediffWithComps
    {
        public override bool Visible => false;

        public override bool ShouldRemove => false;
    }
}
