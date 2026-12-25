using LOR_DiceSystem;
using System.Collections.Generic;

namespace AlltheBookLib
{
    // 「NagiStar and the City」(Mod.NagiStarAndtheCity) の調整。SAtC調整メモの内容
    public static class NagiStarChange
    {
        public const string pid = "Mod.NagiStarAndtheCity";

        // バニラの速度パッシブ(@origin)
        static readonly LorId speed = new LorId(10001);   // 速度
        static readonly LorId speed2 = new LorId(10004);  // 速度2
        static readonly LorId speed3 = new LorId(10008);  // 速度3

        public static void Apply()
        {
            AtBChanger c = new AtBChanger("NagiStar", pid);

            // ---------- パッシブのコスト ----------
            c.PassiveCost(101002, 2, 4);   // 冷静な指示
            c.PassiveCost(102003, 5, 6);   // 前進戦術
            c.PassiveCost(103006, 3, 5);   // 豪胆な攻撃
            c.PassiveCost(103001, 7, 8);   // 意志の力
            c.PassiveCost(104002, 4, 3);   // 振動ブレード(アッパー)
            c.PassiveCost(107001, 4, 5);   // 技量
            c.PassiveCost(1202006, 2, 3);  // 乱戦
            c.PassiveCost(1300001, 4, 5);  // ヒートアップ
            c.PassiveCost(200102, 5, 8);   // K社市販武装セット
            c.PassiveCost(200104, 3, 5);   // K社の支給武装
            c.PassiveCost(201001, 6, 8);   // 帯電
            c.PassiveCost(302002, 4, 5);   // 重責
            c.PassiveCost(303001, 2, 4);   // 徴収
            c.PassiveCost(305001, 8, 9);   // 密剣
            c.PassiveCost(305003, 2, 5);   // 伝達
            c.PassiveCost(306003, 3, 4);   // 品格
            c.PassiveCost(306004, 3, 4);   // 良質な画材
            c.PassiveCost(306103, 3, 4);   // セブンの剣術
            c.PassiveCost(401101, 5, 4);   // 喧嘩術-上(アッパー)
            c.PassiveCost(401102, 5, 4);   // 喧嘩術2-上(アッパー)
            c.PassiveCost(502002, 3, 7);   // 陸渡り
            c.PassiveCost(502003, 2, 3);   // さざ波
            c.PassiveCost(503002, 5, 6);   // 緑色の刻印
            c.PassiveCost(503003, 3, 4);   // 勢い突く
            c.PassiveCost(601003, 5, 6);   // 皆はハナより出でり

            // プリズマアトリエ「特注武器」「武器」を同時に付けられないようにする(同じInnerTypeは重複不可)
            c.Do("プリズマの武器パッシブの重複不可", () =>
            {
                PassiveXmlInfo p1 = c.Passive(505003);
                PassiveXmlInfo p2 = c.Passive(505004);
                AtBChanger.Expect(p1.InnerTypeId == -1 && p2.InnerTypeId == -1, "InnerTypeが" + p1.InnerTypeId + "/" + p2.InnerTypeId);
                p1.InnerTypeId = 79505003;
                p2.InnerTypeId = 79505003;
            });

            // ---------- 核心ページ ----------
            // 速度2→速度3
            foreach (int book in new int[] { 101001, 102001, 107001, 108001, 108002, 601001, 504001, 305005, 1202002 })
            {
                c.ReplacePassive(book, speed2, speed3);
            }
            // 速度3→速度(「速度初期光4化」など。光は元から4)
            foreach (int book in new int[] { 101002, 101003, 101004, 101005, 106003, 505002, 202002, 203003, 1202004, 1202005, 204001, 204002, 204003, 204004 })
            {
                c.ReplacePassive(book, speed3, speed);
            }
            // 初期光3化
            foreach (int book in new int[] { 108003, 303001, 303002, 306002, 201002, 203002, 207002 })
            {
                c.Light(book, 4, 3);
            }
            // ナイフ一家 A班班長: 「喧嘩術-上」を構成員の物に統合
            c.ReplacePassive(401001, c.Id(401201), c.Id(401101));
            // 北辰派 遡行者の欠片: 「時空遡行」を削除
            c.RemovePassive(305000, c.Id(305900));
            // 北辰派 兵卒: 「鼓舞」を「乱戦」に差し替え
            c.ReplacePassive(305006, c.Id(305103), c.Id(1202006));
            // 夜光庵 頭目: 混乱抵抗値58
            c.Break(307001, 64, 58);
            // 鉤事務所: 耐性を全て普通に
            c.Do("核心ページ1301002の耐性", () =>
            {
                BookEquipEffect e = c.Book(1301002).EquipEffect;
                e.SResist = e.PResist = e.HResist = AtkResist.Normal;
                e.SBResist = e.PBResist = e.HBResist = AtkResist.Normal;
            });
            // ツヴァイ協会 総力戦
            c.HpBreak(1202001, 120, 66, 106, 54); // 部長
            c.ReplacePassive(1202001, c.Id(10001), speed3); // 部長は元modの「速度4」(10001)を持っている
            c.HpBreak(1202002, 110, 61, 105, 53); // 副部長
            c.StartDraw(1202001, 2, 0);
            c.StartDraw(1202002, 2, 0);
            c.StartDraw(1202003, 2, 0);
            c.StartDraw(1202004, 1, 0);
            c.StartDraw(1202005, 1, 0);
            c.StartDraw(1202006, 1, 0);
            // 過去の英雄の欠片: 芸術化、「最強」を「伝説の記憶」に
            c.Do("核心ページ204000", () =>
            {
                BookXmlInfo book = c.Book(204000);
                PassiveXmlInfo legend = AtBChanger.PassiveOf(new LorId(AlltheBookLibInitializer.packageId, 2));
                AtBChanger.CopyPassiveInfo(AtBChanger.PassiveOf(new LorId(250322)), legend);
                legend.rare = Rarity.Unique;
                AlltheBookLibInitializer.ReplacePassive(book, new LorId(250322), legend.id);
                book.Rarity = Rarity.Unique;
            });
            // アショーカ工房「ダルマの遺志」・香車組「進み続ける意志」の2行目を変更(全核心ページ)
            SwapPassive(c, 504001, 3);
            SwapPassive(c, 402001, 4);

            // ---------- 接待(招待状から外す) ----------
            c.RemoveStages(110000);                         // 四卦事務所
            c.RemoveStages(308000);                         // 絶対防衛隊
            c.RemoveStages(403000);                         // 突撃ィィィィ族
            c.RemoveStages(205000, 205001, 205002, 205003); // レーディア・コーポレーション/滅楽園

            // ---------- バトルページ 0コスト ----------
            c.RemoveDice(102001, 2, 1);                     // 構える: 2ダイス目を抹消
            c.CardCost(108006, 0, 1);                       // 徹甲弾用意
            c.CardScript(201001, "SAtC_NorthanChargeEnergy", "AtB_SAtC_NorthanChargeEnergy"); // 力場
            c.CardCost(206001, 0, 1);                       // 糸を引く
            c.Dice(206001, 1, 2, 4, 3, 5);
            c.Dice(505005, 0, 3, 7, 2, 6);                  // 解禁術式
            c.Dice(505005, 1, 2, 4, 1, 3);
            c.CardScript(505005, "drawAndEnergy", "AtB_SAtC_drawAndEnergyArt");
            c.Dice(801001, 1, 2, 7, 2, 4);                  // 連火
            c.RemoveDice(801001, 3, 2);
            c.CardCost(203001, 0, 1);                       // エネルギー輸送
            c.CardCost(503001, 0, 1);                       // 武器の仕込み
            c.CardScript(503001, "SAtC_PenetratepowerReady", "AtB_SAtC_PenetratepowerReady");

            // ---------- 1コスト ----------
            c.DiceScript(108002, 0, "energy1atk", "");      // 取次ぎ: 1ダイス目の効果と反撃を削除
            c.RemoveDice(108002, 3, 2);
            c.CardScript(301000, "SAtC_Raredrop_SoulBox", "AtB_SAtC_Raredrop_SoulBox"); // 闇の一瞥
            c.Dice(402001, 0, 3, 7, 3, 6);                  // 厚い人情
            c.Dice(402001, 1, 2, 7, 1, 3);
            c.CardScript(501001, "SAtC_WarpEnergyQuick", "AtB_SAtC_WarpEnergyQuick"); // 電子圧着
            c.CardScript(1202002, "SAtC_Zwei02", "AtB_SAtC_Zwei02"); // 冷静な構え
            c.DiceScript(1202002, 0, "", "endurance1pw");   // バニラの「マッチ勝利時 次の幕に忍耐1」
            c.CardScript(305004, "SAtC_GainprotectAllienum", "AtB_SAtC_GainprotectAllienum"); // 陣形を！

            // ---------- 2コスト ----------
            c.LimitOne(102004);                             // 百火繚乱
            c.CardScript(103005, "endurance1friend", "AtB_SAtC_endurance1friendRandom3"); // 陣地作成
            c.CardScript(104004, "SAtC_quick2AndDraw1", "AtB_SAtC_quick2AndDraw1"); // 猛進
            c.CardScript(106001, "SAtC_Embress_endurance1frienddiscard", "AtB_SAtC_Embress_endurance1frienddiscard"); // 辛抱強く
            c.CardScript(201003, "SAtC_enduranceWarpAnddrawenergy", "AtB_SAtC_enduranceWarpAnddrawenergy"); // エネルギー障壁
            c.RemoveDice(201003, 3, 2);
            c.RemoveDice(202005, 4, 3);                     // 手慣れた作業
            c.LimitOne(303002);                             // 血気夜光
            c.Dice(305002, 1, 4, 7, 3, 7);                  // 別行動
            c.CardScript(505002, "SAtC_PrizmaPoweronly", "AtB_SAtC_PrizmaPoweronly"); // とっておきの攻撃
            c.CardScript(801003, "SAtC_Nuance_Emotion", "AtB_SAtC_Nuance_Emotion"); // 感情集中
            c.Dice(801003, 1, 3, 6, 4, 7);
            c.RemoveDice(801003, 3, 2);

            // ---------- 3コスト ----------
            c.CardScript(202003, "SAtC_protection1FriendsAndWarpCharge7", "AtB_SAtC_protection1FriendsAndWarpCharge7"); // 前線維持
            c.CardScript(202006, "SAtC_Drawcardall1", "AtB_SAtC_Drawcardall1"); // 今ならお得！
            c.CardScript(204005, "SAtC_RcorpEx_RabbitWarpChargeExtra", "AtB_SAtC_RcorpEx_RabbitWarpChargeExtra"); // 緊急制圧
            c.Dice(207004, 1, 3, 7, 4, 7);                  // 最終交渉
            c.Dice(207004, 3, 3, 6, 4, 6);
            c.RemoveDice(207004, 4, 2);
            c.CardScript(303003, "SAtC_SlashUp1AllalliesThisRound", "AtB_SAtC_SlashUp1AllalliesThisRound"); // 墨染の刃先
            c.CardScript(305010, "SAtC_HokushinBlackPower", "AtB_SAtC_HokushinBlackPower"); // 練武剛健
            c.CardScript(305005, "SAtC_GainEndurance2andDraw1", "AtB_SAtC_GainEndurance2andDraw1"); // 防衛陣形
            c.CardScript(502005, "SAtC_SeeloweUnique", "AtB_SAtC_SeeloweUnique"); // 団結陣形
            c.CardScript(1200002, "SAtC_ZweiAssociateSkill", "AtB_SAtC_ZweiAssociateSkill"); // 技量-ツヴァイ協会
            c.DiceScript(1200002, 2, "binding2atk", "binding1atk");

            // ---------- 4コスト以上 ----------
            c.Dice(801004, 1, 6, 10, 6, 9);                 // 燃え盛る激情: 攻撃ダイスの最大値-1
            c.Dice(801004, 2, 4, 10, 4, 9);
            c.CardScript(402000, "SAtC_RicardoFragment", "AtB_SAtC_RicardoFragment"); // アニキの覚悟

            // ---------- 専用ページ・その他 ----------
            c.RemoveDice(103002, 4, 3, 1);                  // マルチカウンター: 2,4ダイス目を削除
            c.CardScript(103001, "SAtC_SilktreebufAll", "AtB_SAtC_SilktreebufAll"); // 絆の出撃
            c.CardScript(108007, "SAtC_RaotheiUnique", "AtB_SAtC_RaotheiUnique"); // 貫通指示

            c.Finish();
        }

        // 元パッシブを、AlltheBookLibのPassiveList.xmlに用意した新パッシブに差し替える(コスト等は元のを写す)
        static void SwapPassive(AtBChanger c, int originalId, int atbId)
        {
            c.Do("パッシブ" + originalId + "の効果変更", () =>
            {
                PassiveXmlInfo mine = AtBChanger.PassiveOf(new LorId(AlltheBookLibInitializer.packageId, atbId));
                AtBChanger.CopyPassiveInfo(c.Passive(originalId), mine);
            });
            c.ReplacePassiveEverywhere(c.Id(originalId), new LorId(AlltheBookLibInitializer.packageId, atbId));
        }
    }

    // ================= パッシブ =================

    // 過去の英雄の欠片「伝説の記憶」(元は「最強」)
    public class PassiveAbility_AtB_LegendMemory : PassiveAbilityBase
    {
        public override void OnRollSpeedDice()
        {
            SpeedDice best = null;
            foreach (SpeedDice dice in owner.speedDiceResult)
            {
                if (!dice.breaked && (best == null || dice.value > best.value))
                {
                    best = dice;
                }
            }
            if (best != null)
            {
                best.value += 10;
            }
        }
    }

    // 「死亡時にランダムな味方に託す」バフの共通部分
    public abstract class BattleUnitBuf_AtB_PassOnDeath : BattleUnitBuf
    {
        protected abstract BattleUnitBuf MakeCopy();

        public override void OnDie()
        {
            base.OnDie();
            PassTo(_owner, MakeCopy());
            Destroy();
        }

        // ownerの味方(owner以外の生存者)からランダム1人に付与
        public static void PassTo(BattleUnitModel owner, BattleUnitBuf buf)
        {
            List<BattleUnitModel> targets = AtBBattle.RandomAllies(owner.faction, 1, owner);
            if (targets.Count > 0)
            {
                targets[0].bufListDetail.AddBuf(buf);
            }
        }
    }

    // アショーカ工房 工房長「ダルマの遺志」
    public class PassiveAbility_AtB_NagiSAtC_Asoka1 : PassiveAbilityBase
    {
        private bool died;

        public class BattleUnitBuf_AtB_Dharma : BattleUnitBuf_AtB_PassOnDeath
        {
            protected override BattleUnitBuf MakeCopy()
            {
                return new BattleUnitBuf_AtB_Dharma();
            }

            public override void OnRoundStart()
            {
                _owner.bufListDetail.AddKeywordBufThisRoundByEtc(KeywordBuf.Strength, 2, _owner);
                _owner.bufListDetail.AddKeywordBufThisRoundByEtc(KeywordBuf.Quickness, 2, _owner);
            }
        }

        public override void OnRoundStart()
        {
            owner.cardSlotDetail.RecoverPlayPoint(2);
            owner.allyCardDetail.DrawCards(2);
        }

        public override void OnDie()
        {
            died = true;
        }

        // 死んだキャラでも呼ばれる幕の終了時
        public override void OnRoundEndTheLast_ignoreDead()
        {
            if (died)
            {
                died = false;
                BattleUnitBuf_AtB_PassOnDeath.PassTo(owner, new BattleUnitBuf_AtB_Dharma());
            }
        }
    }

    // 香車組 組長「進み続ける意志」
    public class PassiveAbility_AtB_NagiSAtC_Kyosha1 : PassiveAbilityBase
    {
        private bool died;

        public class BattleUnitBuf_AtB_Kyosha : BattleUnitBuf_AtB_PassOnDeath
        {
            protected override BattleUnitBuf MakeCopy()
            {
                return new BattleUnitBuf_AtB_Kyosha();
            }

            public override int GetSpeedDiceAdder(int speedDiceResult)
            {
                return 5;
            }

            public override int SpeedDiceNumAdder()
            {
                return 1;
            }
        }

        public override void OnRoundStart()
        {
            owner.cardSlotDetail.RecoverPlayPoint(2);
            owner.allyCardDetail.DrawCards(2);
        }

        public override void OnDie()
        {
            died = true;
        }

        public override void OnRoundEndTheLast_ignoreDead()
        {
            if (died)
            {
                died = false;
                BattleUnitBuf_AtB_PassOnDeath.PassTo(owner, new BattleUnitBuf_AtB_Kyosha());
            }
        }
    }

    // ================= バトルページ =================

    // 力場: 充電10以上なら光回復の代わりに全ダイス威力+1
    public class DiceCardSelfAbility_AtB_SAtC_NorthanChargeEnergy : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] [充電]3獲得。獲得後の[充電]が10以上ならこのページの全ダイス威力 +1";
        public override string[] Keywords => new string[] { "WarpCharge" };

        public override void OnUseCard()
        {
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.WarpCharge, 3);
            if (AtBBattle.WarpChargeStack(owner) >= 10)
            {
                card.ApplyDiceStatBonus(DiceMatch.AllDice, new DiceStatBonus { power = 1 });
            }
        }
    }

    // 解禁術式: 光1回復・1枚ドローに加え、デッキが全て「芸術」なら全ダイス威力+1
    public class DiceCardSelfAbility_AtB_SAtC_drawAndEnergyArt : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] 光を1回復し、ページを1枚引く。デッキのページが全て「芸術」レアリティなら、このページの全ダイス威力 +1";
        public override string[] Keywords => new string[] { "Energy_Keyword", "DrawCard_Keyword" };

        public override void OnUseCard()
        {
            owner.cardSlotDetail.RecoverPlayPointByCard(1);
            owner.allyCardDetail.DrawCards(1);
            if (owner.allyCardDetail.GetAllDeck().TrueForAll(x => x.XmlData.Rarity == Rarity.Unique))
            {
                card.ApplyDiceStatBonus(DiceMatch.AllDice, new DiceStatBonus { power = 1 });
            }
        }
    }

    // 武器の仕込み: 光回復1→2
    public class DiceCardSelfAbility_AtB_SAtC_PenetratepowerReady : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] 幕の終了時に光を2回復し、次の幕に[貫通威力増加]1を得る";
        public override string[] Keywords => new string[] { "bstart_Keyword", "Energy_Keyword" };

        public class BattleUnitBuf_AtB_penetrateReady : BattleUnitBuf
        {
            public override void OnRoundEndTheLast()
            {
                _owner.cardSlotDetail.RecoverPlayPointByCard(2);
                _owner.bufListDetail.AddKeywordBufByEtc(KeywordBuf.PenetratePowerUp, 1, _owner);
                Destroy();
            }
        }

        public override void OnStartBattle()
        {
            owner.bufListDetail.AddBuf(new BattleUnitBuf_AtB_penetrateReady());
        }
    }

    // 闇の一瞥: 光回復3→2
    public class DiceCardSelfAbility_AtB_SAtC_Raredrop_SoulBox : DiceCardSelfAbilityBase
    {
        public static string Desc = "[装着時発動] 光を2回復し、ページを3枚引く。 / この効果で引いたページは使わないと幕の終了時に消滅する。";
        public override string[] Keywords => new string[] { "Energy_Keyword", "DrawCard_Keyword" };

        public class BattleDiceCardBuf_AtB_SoulBoxBuf : BattleDiceCardBuf
        {
            private bool used;
            // 元modのキーワード(アイコン・説明)をそのまま使う
            public override string keywordId => "SAtC_SoulBoxBuf";
            public override string keywordIconId => "SAtC_SoulBoxBuf";

            public override void OnUseCard(BattleUnitModel owner)
            {
                base.OnUseCard(owner);
                used = true;
            }

            public override void OnRoundEnd()
            {
                base.OnRoundEnd();
                if (!used)
                {
                    _card.temporary = true;
                }
                Destroy();
            }
        }

        public override void OnUseInstance(BattleUnitModel unit, BattleDiceCardModel self, BattleUnitModel targetUnit)
        {
            List<BattleDiceCardModel> before = unit.allyCardDetail.GetHand();
            unit.cardSlotDetail.RecoverPlayPointByCard(2);
            unit.allyCardDetail.DrawCards(3);
            foreach (BattleDiceCardModel item in unit.allyCardDetail.GetHand())
            {
                if (!before.Contains(item))
                {
                    item.AddBuf(new BattleDiceCardBuf_AtB_SoulBoxBuf());
                }
            }
        }
    }

    // 電子圧着: 充電4→2
    public class DiceCardSelfAbility_AtB_SAtC_WarpEnergyQuick : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] [充電]2獲得。光を2回復し次の幕に[クイック]1を得る";
        public override string[] Keywords => new string[] { "WarpCharge", "Energy_Keyword", "Quickness_Keyword" };

        public override void OnUseCard()
        {
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.WarpCharge, 2);
            owner.cardSlotDetail.RecoverPlayPointByCard(2);
            owner.bufListDetail.AddKeywordBufByCard(KeywordBuf.Quickness, 1, owner);
        }
    }

    // 冷静な構え: 使用時の忍耐を削除(1ダイス目にバニラの「マッチ勝利時 忍耐1」)
    public class DiceCardSelfAbility_AtB_SAtC_Zwei02 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] 光2回復";
        public override string[] Keywords => new string[] { "Energy_Keyword" };

        public override void OnUseCard()
        {
            owner.cardSlotDetail.RecoverPlayPointByCard(2);
        }
    }

    // 陣形を！: 最大3
    public class DiceCardSelfAbility_AtB_SAtC_GainprotectAllienum : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] 生存している味方の人数だけ[保護]と[混乱保護]を得る(最大3)";
        public override string[] Keywords => new string[] { "bstart_Keyword", "Protection_Keyword", "BreakProtection_Keyword" };

        public override void OnStartBattle()
        {
            int num = System.Math.Min(BattleObjectManager.instance.GetAliveList(owner.faction).Count, 3);
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Protection, num, owner);
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.BreakProtection, num, owner);
        }
    }

    // 陣地作成: 味方全体→ランダムな味方3人
    public class DiceCardSelfAbility_AtB_SAtC_endurance1friendRandom3 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] 次の幕にランダムな味方3人に[忍耐]1を付与";
        public override string[] Keywords => new string[] { "Endurance_Keyword" };

        public override void OnUseCard()
        {
            foreach (BattleUnitModel unit in AtBBattle.RandomAllies(owner.faction, 3))
            {
                unit.bufListDetail.AddKeywordBufByCard(KeywordBuf.Endurance, 1, owner);
            }
        }
    }

    // 猛進: クイック1(元modは説明文が「1枚ドロー・クイック2」なのに中身は「2枚ドロー・クイック1」だった。説明文の方に合わせてクイックを1に)
    public class DiceCardSelfAbility_AtB_SAtC_quick2AndDraw1 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] ページを1枚引いて次の幕に[クイック]1を得る";
        public override string[] Keywords => new string[] { "Quickness_Keyword", "DrawCard_Keyword" };

        public override void OnUseCard()
        {
            owner.bufListDetail.AddKeywordBufByCard(KeywordBuf.Quickness, 1, owner);
            owner.allyCardDetail.DrawCards(1);
        }
    }

    // 辛抱強く: 味方全体→ランダムな味方2人
    public class DiceCardSelfAbility_AtB_SAtC_Embress_endurance1frienddiscard : DiceCardSelfAbilityBase
    {
        public static string Desc = "このページを捨てた場合、次の幕にランダムな味方2人に[忍耐]1を付与";
        public override string[] Keywords => new string[] { "Endurance_Keyword" };

        public override void OnDiscard(BattleUnitModel unit, BattleDiceCardModel self)
        {
            base.OnDiscard(unit, self);
            foreach (BattleUnitModel ally in AtBBattle.RandomAllies(unit.faction, 2))
            {
                ally.bufListDetail.AddKeywordBufByCard(KeywordBuf.Endurance, 1, unit);
            }
        }
    }

    // エネルギー障壁: 忍耐2→1
    public class DiceCardSelfAbility_AtB_SAtC_enduranceWarpAnddrawenergy : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] [忍耐]1 獲得 / [使用時] [充電]7を消耗し光を3回復、ページを2枚引く";
        public override string[] Keywords => new string[] { "WarpCharge", "bstart_Keyword", "Endurance_Keyword", "Energy_Keyword", "DrawCard_Keyword" };

        public override void OnStartBattle()
        {
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Endurance, 1, owner);
        }

        public override void OnUseCard()
        {
            if (owner.bufListDetail.GetActivatedBuf(KeywordBuf.WarpCharge) is BattleUnitBuf_warpCharge charge && charge.stack >= 7)
            {
                charge.UseStack(7, true);
                owner.cardSlotDetail.RecoverPlayPointByCard(3);
                owner.allyCardDetail.DrawCards(2);
            }
        }
    }

    // とっておきの攻撃: +4→+2
    public class DiceCardSelfAbility_AtB_SAtC_PrizmaPoweronly : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] このページの全ダイス威力 +2。以降、この能力を失う。";

        public override void OnUseCard()
        {
            card.ApplyDiceStatBonus(DiceMatch.AllDice, new DiceStatBonus { power = 2 });
            card.card.XmlData.Script = "";
        }
    }

    // 感情集中: ポジティブエモーション3→2
    public class DiceCardSelfAbility_AtB_SAtC_Nuance_Emotion : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] ポジティブエモーション 2 蓄積。感情レベルが5以上なら代わりに[パワー]2を得る";
        public override string[] Keywords => new string[] { "Strength_Keyword" };

        public override void OnUseCard()
        {
            if (owner.emotionDetail.EmotionLevel >= 5)
            {
                owner.bufListDetail.AddKeywordBufByCard(KeywordBuf.Strength, 2, owner);
            }
            else
            {
                owner.battleCardResultLog?.SetUseCardEvent(PrintEffect);
            }
        }

        private void PrintEffect()
        {
            int count = owner.emotionDetail.CreateEmotionCoin(EmotionCoinType.Positive, 2);
            AtBBattle.ShowEmotionCoin(owner, EmotionCoinType.Positive, count);
        }
    }

    // 前線維持: 充電7→5
    public class DiceCardSelfAbility_AtB_SAtC_protection1FriendsAndWarpCharge7 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] [充電]5を獲得し、次の幕に全ての味方に[保護]1付与";
        public override string[] Keywords => new string[] { "WarpCharge", "Protection_Keyword" };

        public override void OnUseCard()
        {
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.WarpCharge, 5);
            foreach (BattleUnitModel unit in BattleObjectManager.instance.GetAliveList(owner.faction))
            {
                unit.bufListDetail.AddKeywordBufByCard(KeywordBuf.Protection, 1, owner);
            }
        }
    }

    // 今ならお得！: 全ての味方→ランダムな味方3人
    public class DiceCardSelfAbility_AtB_SAtC_Drawcardall1 : DiceCardSelfAbilityBase
    {
        public static string Desc = "このページを捨てるとランダムな味方3人がページを1枚引く";
        public override string[] Keywords => new string[] { "DrawCard_Keyword" };

        public override void OnDiscard(BattleUnitModel unit, BattleDiceCardModel self)
        {
            foreach (BattleUnitModel ally in AtBBattle.RandomAllies(unit.faction, 3))
            {
                ally.allyCardDetail.DrawCards(1);
            }
        }
    }

    // 緊急制圧: コスト減少を削除
    public class DiceCardSelfAbility_AtB_SAtC_RcorpEx_RabbitWarpChargeExtra : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] [充電]5獲得。相手よりも速度が高いとき、追加で[充電]3獲得";
        public override string[] Keywords => new string[] { "WarpCharge" };

        public override void OnUseCard()
        {
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.WarpCharge, 5);
            BattleUnitModel target = card.target;
            int slot = card.targetSlotOrder;
            if (target != null && slot >= 0 && slot < target.speedDiceResult.Count && card.speedDiceResultValue > target.speedDiceResult[slot].value)
            {
                owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.WarpCharge, 3);
            }
        }
    }

    // 墨染の刃先: 1人あたり最大+2
    public class DiceCardSelfAbility_AtB_SAtC_SlashUp1AllalliesThisRound : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] 今回の幕の間、全ての味方の斬撃ダイス威力 +1(この効果は最大+2)";
        public override string[] Keywords => new string[] { "bstart_Keyword" };

        public class BattleUnitBuf_AtB_SlashUpThisRound : BattleUnitBuf
        {
            public override void BeforeRollDice(BattleDiceBehavior behavior)
            {
                if (behavior.Detail == BehaviourDetail.Slash)
                {
                    behavior.ApplyDiceStatBonus(new DiceStatBonus { power = stack });
                }
            }

            public override void OnRoundEnd()
            {
                Destroy();
            }
        }

        public override void OnStartBattle()
        {
            foreach (BattleUnitModel unit in BattleObjectManager.instance.GetAliveList(owner.faction))
            {
                BattleUnitBuf buf = unit.bufListDetail.GetActivatedBufList().Find(x => x is BattleUnitBuf_AtB_SlashUpThisRound && !x.IsDestroyed());
                if (buf == null)
                {
                    unit.bufListDetail.AddBuf(new BattleUnitBuf_AtB_SlashUpThisRound { stack = 1 });
                }
                else if (buf.stack < 2)
                {
                    buf.stack++;
                }
            }
        }
    }

    // 練武剛健: 保護1 混乱保護1 パワー2
    public class DiceCardSelfAbility_AtB_SAtC_HokushinBlackPower : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] 次の幕に[保護]1,[混乱保護]1,[パワー]2を得る";
        public override string[] Keywords => new string[] { "Strength_Keyword", "Protection_Keyword", "BreakProtection_Keyword" };

        public override void OnUseCard()
        {
            owner.bufListDetail.AddKeywordBufByCard(KeywordBuf.Protection, 1, owner);
            owner.bufListDetail.AddKeywordBufByCard(KeywordBuf.BreakProtection, 1, owner);
            owner.bufListDetail.AddKeywordBufByCard(KeywordBuf.Strength, 2, owner);
        }
    }

    // 防衛陣形: 忍耐2→1
    public class DiceCardSelfAbility_AtB_SAtC_GainEndurance2andDraw1 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] [忍耐]1を獲得 / [使用時] ページを1枚引く";
        public override string[] Keywords => new string[] { "bstart_Keyword", "Endurance_Keyword", "DrawCard_Keyword" };

        public override void OnStartBattle()
        {
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Endurance, 1, owner);
        }

        public override void OnUseCard()
        {
            owner.allyCardDetail.DrawCards(1);
        }
    }

    // 団結陣形: 全体→ランダム3人
    public class DiceCardSelfAbility_AtB_SAtC_SeeloweUnique : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] 次の幕にランダムな味方3人に[忍耐]3を付与";
        public override string[] Keywords => new string[] { "Endurance_Keyword" };

        public override void OnUseCard()
        {
            foreach (BattleUnitModel unit in AtBBattle.RandomAllies(owner.faction, 3))
            {
                unit.bufListDetail.AddKeywordBufByCard(KeywordBuf.Endurance, 3, owner);
            }
        }
    }

    // 技量-ツヴァイ協会: 守備ダイス威力増加は最大2まで(自動抽出も元modと同じく付ける)
    public class DiceCardSelfAbility_AtB_SAtC_ZweiAssociateSkill : DiceCardSelfAbilityBase, IAtBWaveStartInDeck
    {
        public static string Desc = "[自動抽出] / [戦闘開始] 今回の幕の間、全味方の守備ダイス威力 +1(守備ダイス威力増加が2以上の味方には付与しない) / [使用時] ページを1枚引く";
        public override string[] Keywords => new string[] { "SAtC_AutoDrawStart", "bstart_Keyword", "DrawCard_Keyword" };

        public void OnWaveStart_inDeck(BattleUnitModel unit, BattleDiceCardModel self)
        {
            unit.allyCardDetail.DrawCardsAllSpecific(self.GetID());
        }

        public override void OnStartBattle()
        {
            foreach (BattleUnitModel unit in BattleObjectManager.instance.GetAliveList(owner.faction))
            {
                BattleUnitBuf buf = unit.bufListDetail.GetActivatedBuf(KeywordBuf.DefensePowerUp);
                if (buf == null || buf.stack < 2)
                {
                    unit.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.DefensePowerUp, 1, owner);
                    buf = unit.bufListDetail.GetActivatedBuf(KeywordBuf.DefensePowerUp);
                    if (buf != null && buf.stack > 2)
                    {
                        buf.stack = 2;
                    }
                }
            }
        }

        public override void OnUseCard()
        {
            owner.allyCardDetail.DrawCards(1);
        }
    }

    // アニキの覚悟: 混乱復帰を削除(混乱耐性「抵抗」は説明文通り今回の幕の間)
    public class DiceCardSelfAbility_AtB_SAtC_RicardoFragment : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] [パワー]3を獲得。今回の幕の間、混乱耐性が全て「抵抗」になる";
        public override string[] Keywords => new string[] { "bstart_Keyword", "Strength_Keyword" };

        public class BattleUnitBuf_AtB_StaggerResist : BattleUnitBuf
        {
            public override AtkResist GetResistBP(AtkResist origin, BehaviourDetail detail)
            {
                return AtkResist.Endure;
            }

            public override void OnRoundEnd()
            {
                Destroy();
            }
        }

        public override void OnStartBattle()
        {
            owner.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Strength, 3, owner);
            owner.bufListDetail.AddBuf(new BattleUnitBuf_AtB_StaggerResist());
        }
    }

    // 絆の出撃: 全ての味方→ランダムな味方3人
    public class DiceCardSelfAbility_AtB_SAtC_SilktreebufAll : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] ランダムな味方3人に[パワー]と[保護]を1付与";
        public override string[] Keywords => new string[] { "Silktree_OnlyCard", "bstart_Keyword", "Strength_Keyword", "Protection_Keyword" };

        public override void OnStartBattle()
        {
            foreach (BattleUnitModel unit in AtBBattle.RandomAllies(owner.faction, 3))
            {
                unit.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Strength, 1, owner);
                unit.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Protection, 1, owner);
            }
        }
    }

    // 貫通指示: 全ての味方→ランダムな味方3人
    public class DiceCardSelfAbility_AtB_SAtC_RaotheiUnique : DiceCardSelfAbility_drawCard
    {
        public static string Desc = "[戦闘開始] ランダムな味方3人の手元に[徹甲弾]を1枚追加 / [使用時] ページを1枚引く";
        public override string[] Keywords => new string[] { "Raothei_OnlyCard", "bstart_Keyword", "bullet_keyword", "DrawCard_Keyword" };

        public override void OnStartBattle()
        {
            foreach (BattleUnitModel unit in AtBBattle.RandomAllies(owner.faction, 3))
            {
                unit.allyCardDetail.AddNewCard(602020);
            }
        }
    }
}
