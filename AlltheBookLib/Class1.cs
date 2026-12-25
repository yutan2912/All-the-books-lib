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
            // 専用ページのパッチ(BookModel_SetXmlInfo)で使うようになったから、改変より先に当てる
            try
            {
                new Harmony(packageId).PatchAll();
            }
            catch (System.Exception e)
            {
                Singleton<ModContentManager>.Instance.AddErrorLog("[" + packageId + "] パッチの適用に失敗: " + e);
            }
            // modごとの改変はTryChange経由で呼ぶ。1つが失敗しても他のmodの改変は続く
            TryChange("分光事務所", spectralofficeid, ChangeSpectralOffice);
            TryChange("NagiStar", NagiStarChange.pid, NagiStarChange.Apply);
            TryChange("ハナ協会2課", Hana2Change.pid, Hana2Change.Apply);
            TryChange("瑠璃色の雨", LasuliChange.pid, LasuliChange.Apply);
            TryChange("炎天事務所", EntenChange.pid, EntenChange.Apply);
            TryChange("Tonkiti", TonkitiChange.pid, TonkitiChange.Apply);
            TryChange("隠れた星", HiddenStarsChange.pid, HiddenStarsChange.Apply);
            // 射影報酬ロックは「接待の削除」より後に呼ぶ(消した接待の本を必要な本に数えないため)
            TryChange("隠れた星の射影報酬ロック", HiddenStarsChange.pid, ProjectionLock.Apply);
            RemoveError();
        }
        // 対象modが有効じゃない時は何もしない。改変中に失敗したらMod画面のエラーに出す
        public static void TryChange(string modName, string modPackageId, System.Action change)
        {
            if (!Singleton<ModContentManager>.Instance.GetAllMods().Exists(mod =>
                mod.activated && mod.invInfo.workshopInfo.uniqueId == modPackageId))
            {
                return;
            }
            try
            {
                change();
            }
            catch (System.Exception e)
            {
                Singleton<ModContentManager>.Instance.AddErrorLog("[" + packageId + "] " + modName + "の改変に失敗: " + e);
            }
        }
        // パッシブの差し替え。RemoveAt(1)みたいに位置で消すと、元modの並びが変わった時に別のパッシブを消すからIDで探す
        public static void ReplacePassive(BookXmlInfo book, LorId from, LorId to)
        {
            int index = book.EquipEffect.PassiveList.FindIndex(id => id == from);
            if (index < 0)
            {
                throw new System.Exception("核心ページ" + book.id.id + "にパッシブ" + from.id + "が無い");
            }
            book.EquipEffect.PassiveList[index] = to;
        }
        // 専用ページの登録。本体のEquipEffect.OnlyCardはintで本体のページIDとして探されるから、modのページは入れられない
        // だから核心ページごとに足すページをここに溜めて、BookModel_SetXmlInfoのパッチで足す
        public static Dictionary<LorId, List<LorId>> onlyCards = new Dictionary<LorId, List<LorId>>();
        public static void AddOnlyCard(LorId bookId, LorId cardId)
        {
            if (!onlyCards.TryGetValue(bookId, out List<LorId> list))
            {
                list = new List<LorId>();
                onlyCards[bookId] = list;
            }
            if (!list.Contains(cardId))
            {
                list.Add(cardId);
            }
        }
        // 今後の拡張性を考えて改変する部分はmodごとの関数にする
        public void ChangeSpectralOffice()
        {
            // コアを取得する処理
            BookXmlInfo spectralpage2 = Singleton<BookXmlList>.Instance.GetData(new LorId(spectralofficeid, 2));
            // 元パッシブ「スペクトル」(分光の1)を此方で用意したパッシブ(AlltheBookLibの1)に差し替え
            ReplacePassive(spectralpage2, new LorId(spectralofficeid, 1), new LorId(packageId, 1));
            BookXmlInfo spectralpage10000002 = Singleton<BookXmlList>.Instance.GetData(new LorId(spectralofficeid, 10000002));
            ReplacePassive(spectralpage10000002, new LorId(spectralofficeid, 1), new LorId(packageId, 1));
            // 司書用の核心ページ3種に「拡散相互反射」(8)と「極光」(10)を専用ページとして足す
            foreach (int bookId in new int[] { 10000001, 10000002, 10000003 })
            {
                AddOnlyCard(new LorId(spectralofficeid, bookId), new LorId(spectralofficeid, 8));
                AddOnlyCard(new LorId(spectralofficeid, bookId), new LorId(spectralofficeid, 10));
            }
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
            // 専用ページ化。装備できる核心ページは上のAddOnlyCardで登録したもの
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
    // 専用ページを足すパッチ。足すページの登録はAlltheBookLibInitializer.AddOnlyCardで
    [HarmonyPatch(typeof(BookModel), "SetXmlInfo")]
    public class BookModel_SetXmlInfo
    {
        public static void Postfix(BookModel __instance, List<DiceCardXmlInfo> ____onlyCards)
        {
            if (____onlyCards == null || !AlltheBookLibInitializer.onlyCards.TryGetValue(__instance.BookId, out List<LorId> cardIds))
            {
                return;
            }
            foreach (LorId cardId in cardIds)
            {
                DiceCardXmlInfo card = ItemXmlDataList.instance.GetCardItem(cardId, true);
                if (card != null && !____onlyCards.Exists(x => x.id == card.id))
                {
                    ____onlyCards.Add(card);
                }
            }
        }
    }
    // 「循環」の初回
    public class DiceCardSelfAbility_AtB_AlterStrength2aroundCostHighlander : DiceCardSelfAbilityBase
    {
        // ページの説明文。元modと同じく、modのスクリプトはこのDescが説明文になる
        public static string Desc = "[使用時]「流光」状態なら、味方全体に次の幕にパワー2を付与(このページの2回目以降の使用ではパワー1)";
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
        public static string Desc = "[使用時]「流光」状態なら、味方全体に次の幕にパワー1を付与";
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
    // スペクトル: 元modと同じ「光を過剰に回復したら、溢れた分だけ他の味方の光を回復」に、幕ごとに2回までの制限を付けたもの
    public class PassiveAbility_AtB_AlterPrism1 : PassiveAbilityBase
    {
        public const int LimitPerRound = 2;
        int used;

        public override void OnWaveStart()
        {
            used = 0;
        }

        public override void OnRoundEnd()
        {
            used = 0;
        }

        // 光を回復する直前に呼ばれる(下のパッチから)
        public void OnRecoverPlayPoint(int value)
        {
            if (used >= LimitPerRound || owner == null)
            {
                return;
            }
            int over = value + owner.cardSlotDetail.PlayPoint - owner.cardSlotDetail.GetMaxPlayPoint();
            if (over <= 0)
            {
                return;
            }
            List<BattleUnitModel> allies = BattleObjectManager.instance.GetAliveList(owner.faction).FindAll(x => x != owner);
            if (allies.Count == 0)
            {
                return;
            }
            used++;
            foreach (BattleUnitModel ally in allies)
            {
                ally.cardSlotDetail.RecoverPlayPointByCard(over);
            }
        }
    }

    // 光の回復を見張る。RecoverPlayPointByCard は中で RecoverPlayPoint を呼ぶので、同じ人の2回目は数えない
    [HarmonyPatch]
    public class AtB_AlterPrism1_RecoverPlayPoint
    {
        static readonly HashSet<BattlePlayingCardSlotDetail> busy = new HashSet<BattlePlayingCardSlotDetail>();

        public static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(BattlePlayingCardSlotDetail), "RecoverPlayPoint", new System.Type[] { typeof(int) });
            yield return AccessTools.Method(typeof(BattlePlayingCardSlotDetail), "RecoverPlayPointByCard", new System.Type[] { typeof(int) });
        }

        public static void Prefix(BattlePlayingCardSlotDetail __instance, int value, BattleUnitModel ____self, out bool __state)
        {
            __state = false;
            if (__instance == null || value <= 0 || ____self == null || ____self.passiveDetail == null || busy.Contains(__instance))
            {
                return;
            }
            busy.Add(__instance);
            __state = true;
            try
            {
                if (____self.passiveDetail.PassiveList?.Find(x => x is PassiveAbility_AtB_AlterPrism1) is PassiveAbility_AtB_AlterPrism1 prism)
                {
                    prism.OnRecoverPlayPoint(value);
                }
            }
            catch (System.Exception e)
            {
                AtBPatches.LogWarning("スペクトル: " + e);
            }
        }

        public static void Postfix(BattlePlayingCardSlotDetail __instance, bool __state)
        {
            if (__state)
            {
                busy.Remove(__instance);
            }
        }
    }
}
