using LOR_DiceSystem;

namespace AlltheBookLib
{
    // 「瑠璃色の雨」(Lasuli_Rain) の調整
    public static class LasuliChange
    {
        public const string pid = "Lasuli_Rain";

        public static void Apply()
        {
            AtBChanger c = new AtBChanger("瑠璃色の雨", pid);
            // メモの「雨」は、この名前のページが無いので「傘」(ID 1)のことと判断(ダイス2つを上げる「強化」になるのは傘だけ)
            c.Dice(1, 0, 3, 4, 5, 6);
            c.Dice(1, 1, 2, 4, 6, 9);
            c.CardScript(1, "rhinoCard", "AtB_Lasuli_UmbrellaEnergy");
            // 9コストの「霖」(同名ページが2つあるので両方): コストは最大6
            c.CardScript(7, "yanSword", "AtB_Lasuli_yanSwordMax6");
            c.CardScript(11, "Lasuri_Rin", "AtB_Lasuli_RinMax6");
            c.Finish();
        }
    }

    // 傘: 元の「戦闘開始時 保護2」に「使用時 光1回復」を追加
    public class DiceCardSelfAbility_AtB_Lasuli_UmbrellaEnergy : DiceCardSelfAbility_rhinoCard
    {
        public static string Desc = "[戦闘開始] 今回の幕の間、[保護]2を得る / [使用時] 光を1回復";
        public override string[] Keywords => new string[] { "bstart_Keyword", "Protection_Keyword", "Energy_Keyword" };

        public override void OnUseCard()
        {
            owner.cardSlotDetail.RecoverPlayPointByCard(1);
        }
    }

    // 霖(ID 7、バニラの「霖」と同じ処理): コストは光の最大値、ただし最大6
    public class DiceCardSelfAbility_AtB_Lasuli_yanSwordMax6 : DiceCardSelfAbility_yanSword
    {
        public static string Desc = "このページのコストは自分の光の最大値と同じ値になる(最大6)。\n[使用時] このページの全ダイスの威力が感情レベル分増加。光を全て回復。";

        public override int GetCostLast(BattleUnitModel unit, BattleDiceCardModel self, int oldCost)
        {
            return System.Math.Min(base.GetCostLast(unit, self, oldCost), 6);
        }
    }

    // 霖(ID 11、元modの Lasuri_Rin の写し): コストは光の最大値、ただし最大6
    public class DiceCardSelfAbility_AtB_Lasuli_RinMax6 : DiceCardSelfAbilityBase
    {
        public static string Desc = "このページのコストは自分の光の最大値と同じ値になる(最大6)。\n[使用時] このページの全ダイスの威力が感情レベル分増加。光を全て回復。";

        // 使ったページは3幕後に手元に戻る(元modと同じ)
        public class BattleUnitBuf_AtB_addAfter : BattleUnitBuf
        {
            private int _count;
            private readonly LorId _cardId;

            public BattleUnitBuf_AtB_addAfter(LorId cardId, int turnCount)
            {
                _cardId = cardId;
                _count = turnCount;
            }

            public override void OnRoundStart()
            {
                _count--;
                if (_count <= 0)
                {
                    _owner.allyCardDetail.AddNewCard(_cardId);
                    Destroy();
                }
            }
        }

        public override int GetCostLast(BattleUnitModel unit, BattleDiceCardModel self, int oldCost)
        {
            return System.Math.Min(unit.cardSlotDetail.GetMaxPlayPoint(), 6);
        }

        public override void OnUseCard()
        {
            card.ApplyDiceStatBonus(DiceMatch.AllDice, new DiceStatBonus { power = owner.emotionDetail.EmotionLevel });
            owner.cardSlotDetail.RecoverPlayPointByCard(owner.cardSlotDetail.GetMaxPlayPoint());
            card.card.exhaust = true;
            owner.bufListDetail.AddBuf(new BattleUnitBuf_AtB_addAfter(card.card.GetID(), 3));
        }
    }
}
