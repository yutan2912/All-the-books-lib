using System.Collections.Generic;

namespace AlltheBookLib
{
    // 「ハナ協会2課」(AlterHana2mod) の調整
    public static class Hana2Change
    {
        public const string pid = "AlterHana2mod";

        public static void Apply()
        {
            AtBChanger c = new AtBChanger("ハナ協会2課", pid);
            c.PassiveCost(2, 7, 8); // ハナはあなたのために
            c.CardScript(8, "Alterhana2poweranddmgup", "AtB_Alterhana2poweranddmgup"); // 戦笛
            c.Finish();
        }
    }

    // 戦笛: ダメージ量増加は自分の有利効果が3つ以上の時だけ配る
    public class DiceCardSelfAbility_AtB_Alterhana2poweranddmgup : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始]味方2名にランダムにパワーを1付与。自分の有利効果が3つ以上なら、ダメージ量増加も1付与。";

        public override string[] Keywords => new string[] { "Strength_Keyword" };

        public override void OnStartBattle()
        {
            bool dmgUp = AtBBattle.PositiveBufCount(owner) >= 3;
            foreach (BattleUnitModel unit in AtBBattle.RandomAllies(owner.faction, 2, owner))
            {
                unit.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Strength, 1, owner);
                if (dmgUp)
                {
                    unit.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.DmgUp, 1, owner);
                }
            }
        }
    }
}
