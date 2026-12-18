using HarmonyLib;
using LOR_DiceSystem;
using Mod;
using System.Collections.Generic;

namespace AlltheBookLib
{
    public class AlltheBookLibInitializer : ModInitializer
    {
        // いつもの
        public static void RemoveError()
        {
            Singleton<ModContentManager>.Instance.GetErrorLogs().RemoveAll(errorLog =>
                errorLog.Contains(packageId) &&
                errorLog.Contains("The same assembly name already exists"));
        }
        // いつもの
        public override void OnInitializeMod()
        {
            ChangeSpectralOffice();
            // こいつは使うか分からんけど便宜上置いてる。
            new Harmony(packageId).PatchAll();
            RemoveError();
        }
        // 今後の拡張性を考えて改変する部分はmodごとの関数にする
        public void ChangeSpectralOffice()
        {
            // コアを取得する処理
            BookXmlInfo spectralpage2 = Singleton<BookXmlList>.Instance.GetData(new LorId(spectralofficeid, 2));
            // 元パッシブを削除
            spectralpage2.EquipEffect.PassiveList.RemoveAt(1);
            // 此方で用意したパッシブを挿入
            spectralpage2.EquipEffect.PassiveList.Insert(1, new LorId(packageId, 1));
            BookXmlInfo spectralpage10000001 = Singleton<BookXmlList>.Instance.GetData(new LorId(spectralofficeid, 10000001));
            spectralpage10000001.EquipEffect.OnlyCard.Add(8);
            spectralpage10000001.EquipEffect.OnlyCard.Add(10);
            BookXmlInfo spectralpage10000002 = Singleton<BookXmlList>.Instance.GetData(new LorId(spectralofficeid, 10000002));
            spectralpage10000002.EquipEffect.PassiveList.RemoveAt(1);
            spectralpage10000002.EquipEffect.PassiveList.Insert(1, new LorId(packageId, 1));
            spectralpage10000002.EquipEffect.OnlyCard.Add(8);
            spectralpage10000002.EquipEffect.OnlyCard.Add(10);
            BookXmlInfo spectralpage10000003 = Singleton<BookXmlList>.Instance.GetData(new LorId(spectralofficeid, 10000003));
            spectralpage10000003.EquipEffect.OnlyCard.Add(8);
            spectralpage10000003.EquipEffect.OnlyCard.Add(10);
            // ページ自体を取る処理、今回は「閃光」
            DiceCardXmlInfo spectralid2 = ItemXmlDataList.instance.GetCardItem(new LorId(spectralofficeid, 2));
            // ページのダイスのListを取る処理。Listだから0スタートなのに注意。
            List<DiceBehaviour> spectralid2dice = spectralid2.DiceBehaviourList;
            spectralid2dice[0].Min = 3;
            // 何故かMaxではなくDiceが最大値
            spectralid2dice[0].Dice = 7;
            spectralid2dice[1].Min = 2;
            spectralid2dice[1].Dice = 5;
            DiceCardXmlInfo spectralid3 = ItemXmlDataList.instance.GetCardItem(new LorId(spectralofficeid, 3));
            List<DiceBehaviour> spectralid3dice = spectralid3.DiceBehaviourList;
            // ダイスの削除はこれ
            spectralid3dice.RemoveAt(2);
            DiceCardXmlInfo spectralid7 = ItemXmlDataList.instance.GetCardItem(new LorId(spectralofficeid, 7));
            // 基本的に元Scriptの前にAtb_を付けたScript名にする
            spectralid7.Script = "AtB_AlterStrength2aroundCostHighlander";
            DiceCardXmlInfo spectralid8 = ItemXmlDataList.instance.GetCardItem(new LorId(spectralofficeid, 8));
            // バニラの命名法則に従って最後に_onlyを付ける
            spectralid8.Keywords.Add("SpectralOffice_only");
            // 専用ページ化、元が専用ページ化のパッチがない等で動作しなかったら適宜此方でパッチを用意
            spectralid8.optionList.Add(CardOption.OnlyPage);
            DiceCardXmlInfo spectralid10 = ItemXmlDataList.instance.GetCardItem(new LorId(spectralofficeid, 10));
            spectralid10.Keywords.Add("SpectralOffice_only");
            spectralid10.optionList.Add(CardOption.OnlyPage);
        }
        //いつもの
        public static string packageId = "AlltheBookLib";
        //それぞれのmodのpackageIdもこうやって定義する これは分光事務所
        public static string spectralofficeid = "AlterCostHighlanderjimusho";
    }
    // 元のmodにある共通処理とかは此処に入れる
    public static class AtBUtil
    {
        // 「流光」状態
        static public bool IsCostHighlander(BattleUnitModel owner)
        {
            List<int> list = new List<int>();
            foreach (BattleDiceCardModel battleDiceCardModel in owner.allyCardDetail.GetAllDeck())
            {
                int originCost = battleDiceCardModel.GetOriginCost();
                if (list.Contains(originCost))
                {
                    return false;
                }
                list.Add(originCost);
            }
            return true;
        }
    }
    // 「循環」の初回
    public class DiceCardSelfAbility_AtB_AlterStrength2aroundCostHighlander : DiceCardSelfAbilityBase
    {
        public override string[] Keywords
        {
            get
            {
                return new string[]
                {
                    "EnergyCostHighlander",
                    "Strength_Keyword"
                };
            }
        }
        public override void OnUseCard()
        {
            if (AtBUtil.IsCostHighlander(owner))
            {
                foreach (BattleUnitModel battleUnitModel in BattleObjectManager.instance.GetAliveList(card.owner.faction))
                {
                    battleUnitModel.bufListDetail.AddKeywordBufByCard(KeywordBuf.Strength, 2, owner);
                }
            }
            card.card.XmlData.Script = "AtB_AlterStrength2aroundCostHighlander_after";
        }
    }
    // 「循環」の2回目以降
    public class DiceCardSelfAbility_AtB_AlterStrength2aroundCostHighlander_after : DiceCardSelfAbilityBase
    {
        public override string[] Keywords
        {
            get
            {
                return new string[]
                {
                    "EnergyCostHighlander",
                    "Strength_Keyword"
                };
            }
        }
        public override void OnUseCard()
        {
            if (AtBUtil.IsCostHighlander(owner))
            {
                foreach (BattleUnitModel battleUnitModel in BattleObjectManager.instance.GetAliveList(card.owner.faction))
                {
                    battleUnitModel.bufListDetail.AddKeywordBufByCard(KeywordBuf.Strength, 1, owner);
                }
            }
        }
    }
    public class PassiveAbility_AtB_AlterPrism1 : PassiveAbilityBase
    {
        // 眠かったから中身は未実装
    }
}
