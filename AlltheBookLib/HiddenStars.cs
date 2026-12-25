using HarmonyLib;
using LOR_DiceSystem;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace AlltheBookLib
{
    // 「隠れた星」(UdjatLyra) の調整
    public static class HiddenStarsChange
    {
        public const string pid = "UdjatLyra";

        public static void Apply()
        {
            AtBChanger c = new AtBChanger("隠れた星", pid);

            // ===== ウアジェト =====
            c.PassiveCost(1, 4, 5);   // 忠誠心: 4 → 5コスト
            // 荒燎砂塵: ダメージ量増加を最大4に、2 → 4コスト
            c.Do("荒燎砂塵のダメージ量増加を最大4に", () =>
            {
                Patch("Lyra_Udjat.PassiveAbility_Lyra_Burning_Sand", "BeforeRollDice", transpiler: nameof(BurningSandMax4));
            });
            c.PassiveDesc(2, "自身の保護の値だけダメージ量が増加", "自身の保護の値だけダメージ量が増加(最大4)");
            c.PassiveCost(2, 2, 4);
            c.NoInherit(11);   // 旋風砂鷹: 継承不可
            c.CardScript(2, "SSSSSSand_Crrrrack", "AtB_SandCrack5");   // 砂裂: 脆弱は最大5
            c.Dice(17, 0, 8, 10, 6, 10);   // 風鷹砂: 6-10 / 5-8
            c.Dice(17, 1, 7, 10, 5, 8);
            c.Dice(19, 0, 9, 14, 5, 11);   // 選別: 5-11(威力増加は最大4) / 2-8
            c.DiceScript(19, 0, "Udjat3_card1", "AtB_Udjat3_card1Max4");
            c.Dice(19, 1, 3, 9, 2, 8);
            c.Dice(23, 0, 5, 9, 5, 8);     // 後発: 5-8 / 2-7 / 2-6
            c.Dice(23, 1, 4, 8, 2, 7);
            c.Dice(23, 2, 3, 8, 2, 6);

            // ===== ハナ =====
            // 玄乾掌: ダイス追加を幕ごとに1回(感情レベル4以上なら2回)に
            c.Do("玄乾掌の回数制限", () =>
            {
                MethodInfo check = AccessTools.Method(TypeOf("Lyra_Initilizer.UdjatLyraInitilizer"), "CheckCondition", new Type[] { typeof(BattleDiceCardModel), typeof(string) });
                if (check == null)
                {
                    throw new Exception("キーワード判定(CheckCondition)が見つからない");
                }
                hasKeyword = (Func<BattleDiceCardModel, string, bool>)Delegate.CreateDelegate(typeof(Func<BattleDiceCardModel, string, bool>), check);
                Patch("Lyra_Hanaki.PassiveAbility_Hanaki_passive2", "OnUseCard", prefix: nameof(HanakiPalmLimit));
            });
            c.PassiveDesc(4, "を追加", "を追加(幕ごとに1回・感情レベルが4以上なら2回)");
            // 流断: 2ダイス目を3-7にして再使用回数-1、1ダイス目を削除(先に2ダイス目を変えてから消す)
            c.Dice(5, 1, 2, 5, 3, 7);
            c.DiceScript(5, 1, "Hanaki_dice3", "AtB_Hanaki_dice3");
            c.RemoveDice(5, 3, 0);
            c.DiceScript(6, 1, "Hanaki_dice1", "");   // 卦雲貫: 反撃ダイスの効果を削除
            c.CardScript(7, "Hanaki_page3", "AtB_Hanaki_page3");   // 呼吸: 光回復で数える武装解除ページから自分自身を除く

            // ===== W社 =====
            c.Dice(13, 1, 3, 9, 3, 6);    // 次元裂き: 2ダイス目 3-6
            c.Dice(15, 0, 5, 9, 5, 8);    // 過電突破: 両方 5-8、効果を「4まで消耗して威力+1、4消耗なら追加で+1」に
            c.Dice(15, 1, 5, 9, 5, 8);
            c.CardScript(15, "WarpCrew4_Card7", "AtB_WarpCrew4_Card7");
            c.Dice(10, 0, 9, 11, 7, 9);   // CCLオーバードライブ: 7-9 / 5-11
            c.Dice(10, 1, 5, 14, 5, 11);
            c.Dice(14, 1, 3, 8, 3, 5);    // 整理準備: 2ダイス目 3-5

            // ===== リウ =====
            c.PassiveCost(33, 4, 6);      // 仲間と共にある炎: 4 → 6コスト
            c.CardScript(50, "Emeria_card1", "AtB_Emeria_card1");   // 躍進する火焰: ランダムな味方3名にパワー1
            c.CardCost(52, 2, 1);         // 一点穿削: 2 → 1コスト
            c.Dice(46, 0, 5, 6, 5, 8);    // 火焔切: 5-8 / 4-9 / 3-8
            c.Dice(46, 1, 5, 8, 4, 9);
            c.Dice(46, 2, 7, 10, 3, 8);

            // ===== エテルナ =====
            c.OnlyPage(59, "Etelna_Only", 10000015);   // 一閃: エテルナ専用
            c.RemoveDice(58, 4, 2);   // 死間際: 3ダイス目(斬撃 3-9)を削除

            // ===== カトリナ =====
            // デスペラード: 追撃させるページをコスト1以下に
            c.Do("デスペラードの追撃ページをコスト1以下に", () =>
            {
                Patch("Lyra_Thumb.PassiveAbility_Katrina_passive1", "OnEndBattle", transpiler: nameof(DesperadoCost1));
            });
            c.PassiveDesc(46, "デッキ内に遠距離ページが存在する", "デッキ内にコスト1以下の遠距離ページが存在する");
            c.CardScript(74, "Katrina_page5", "AtB_Katrina_page5");   // 規律に従い: 弾丸を1枚ずつ
            c.CardScript(71, "Katrina_page2", "AtB_Katrina_page2");   // 礼砲: 指名手配の判定を戦闘開始時に
            AtBPatches.AddEffectText("AtB_ThumbOnly", "親指専用バトルページ", "親指のコアページ(レヴィウス・カトリナ・ソルダート)にのみ装着可能");
            c.OnlyPage(72, "AtB_ThumbOnly", 10000016, 10000017, 10000018);   // 速射装填: 親指専用

            // ===== レヴィウス =====
            // 白虎跳躍: 混乱抵抗値の回復は最大3、脆弱付与は幕ごとに2回(=幕ごとに脆弱4まで)
            c.Do("白虎跳躍", () =>
            {
                Patch("Lyra_Thumb.PassiveAbility_Levius_passive2", "OnWinParrying", prefix: nameof(LeviusLeap));
            });
            c.PassiveDesc(44, "回復(最小1)", "回復(最小1・最大3)");
            c.PassiveDesc(44, "次の幕に脆弱2付与", "次の幕に脆弱2付与(幕ごとに2回)");

            // ===== シオン(キリム・フェイも同じパッシブ・バフを使うので一緒に変わる) =====
            // 解禁: 光の回復を無くして、どの段階でも忍耐と保護を1ずつ
            c.Do("解禁の光回復を忍耐・保護に", () =>
            {
                Patch("Lyra_Shion.BattleUnitBuf_IndexBuf_Release", "OnRoundStart", transpiler: nameof(ReleaseNoLight));
            });
            c.EffectDesc("IndexBuf_Release1", "光が最大値でないなら光を1回復", "忍耐と保護を1ずつ得る");
            c.EffectDesc("IndexBuf_Release2", "光が最大値でないなら光を1回復。最大値なら忍耐と保護を1ずつ得る", "忍耐と保護を1ずつ得る");
            c.EffectDesc("IndexBuf_Release3", "光が最大値でないなら光を1回復。最大値なら忍耐と保護を1ずつ得る", "忍耐と保護を1ずつ得る");
            // 地伏星刀:解禁: 「弱点」扱い → 「普通」扱い、免疫には効かない
            c.Do("地伏星刀:解禁 を「普通」扱いに", () =>
            {
                Patch("Lyra_Shion.BattleUnitBuf_IndexBuf_Shion_ThiHukuSeiTou2", "BeforeRollDice", prefix: nameof(ThiHukuNormal));
            });
            c.EffectDesc("IndexBuf_Shion_ThiHukuSeiTou2", "どちらとも「弱点」として扱う(「弱点」よりも弱い耐性を除く)", "どちらとも「普通」として扱う(「普通」よりも弱い耐性と「免疫」を除く)");
            // 指令:解禁: 遂行時の光回復・失敗時の光減少を2 → 1
            c.Do("指令の光の増減を1に", () =>
            {
                Patch("Lyra_Shion.PassiveAbility_index1_Release", "OnRoundStart", transpiler: nameof(PrescriptLight1));
            });
            c.PassiveDesc(15, "光を2回復", "光を1回復");
            c.PassiveDesc(15, "光を2失う", "光を1失う");
            c.CardScript(24, "Index_self1", "AtB_Index_self1");   // 都市に沈む意思: 解禁状態の追加回復を削除
            c.CardScript(25, "Index_self2", "AtB_Index_self2");   // 処罰執行: コスト減少削除、威力低下は唯一なら-1

            // ===== キリム =====
            c.Do("不安定なシン(心)-神託のダメージ増加を1に", () =>
            {
                Patch("Lyra_Babel.BattleUnitBuf_Kirimu_Shin", "BeforeRollDice", prefix: nameof(KirimShinDmg1));
            });
            c.EffectDesc("KirimuBuf_Shin", "失った体力10%につき攻撃で与えるダメージ+1(最大3)", "攻撃で与えるダメージ+1");
            c.Do("神託代行者の最大を3に", () =>
            {
                Patch("Lyra_Babel.PassiveAbility_Kirimu_passive2", "OnUseCard", transpiler: nameof(OracleMax3UseCard));
                Patch("Lyra_Babel.PassiveAbility_Kirimu_passive2", "OnRoundEnd", transpiler: nameof(OracleMax3RoundEnd));
            });
            c.PassiveDesc(22, "(最大5)", "(最大3)");
            c.Do("固有広域(Suivre l'oracle)から腐食を削除", () =>
            {
                Type type = TypeOf("Lyra_Babel.DiceCardSelfAbility_Kirimu_page2");
                FieldInfo field = AccessTools.Field(type, "BufList");
                if (field == null || field.FieldType != typeof(KeywordBuf[]))
                {
                    throw new Exception("BufListが見つからない");
                }
                KeywordBuf[] before = (KeywordBuf[])field.GetValue(Activator.CreateInstance(type));
                AtBChanger.Expect(before != null && Array.IndexOf(before, KeywordBuf.Decay) >= 0, "表に腐食が無い");
                kirimPage2Bufs = field;
                new Harmony("AlltheBookLib.HiddenStars.KirimPage2").Patch(AccessTools.DeclaredConstructor(type, Type.EmptyTypes),
                    postfix: new HarmonyMethod(typeof(HiddenStarsChange), nameof(KirimPage2NoDecay)));
                KeywordBuf[] after = (KeywordBuf[])field.GetValue(Activator.CreateInstance(type));
                AtBChanger.Expect(after != null && after.Length == before.Length - 1 && Array.IndexOf(after, KeywordBuf.Decay) < 0, "腐食を消せなかった");
            });
            c.AbilityDesc("Kirimu_page2", "出血・火傷・脆弱・腐食", "出血・火傷・脆弱");
            // 神託背理(司書側): コスト減少は数値15ごとにレアリティ1つ(同じレアリティは重ならない=1枚につき最大-1)
            c.Do("神託背理のコスト減少を15ごと・重複不可に", () =>
            {
                Patch("Lyra_Babel.BattleUnitBuf_Kirimu_Oracle_Hiding", "OnRoundStart", postfix: nameof(OracleHidingPick));
                Patch("Lyra_Babel.BattleUnitBuf_Kirimu_Oracle_Hiding", "GetCardCostAdder", prefix: nameof(OracleHidingCost));
            });
            c.EffectDesc("KirimuBuf_Oracle_Hiding", "数値10につきランダムなレアリティのページのコストを1減少させる",
                "数値15につきランダムなレアリティ1つのページのコストを1減少させる(同じレアリティは重複しない)");
            // EGO(Accomplir l'oracle): ランダムな効果を1つだけ、クールタイム9 → 7
            c.Do("EGOのランダム効果を1つに", () =>
            {
                Patch("Kirimu_Hard.DiceCardSelfAbility_Kirim_Hard_Reward_page", "OnSucceedAreaAttack", transpiler: nameof(KirimEgoOnce));
            });
            c.AbilityDesc("Kirim_Hard_Reward_page", "ランダムな効果3つを1ずつ付与", "ランダムな効果1つを1付与");
            c.Do("EGOのクールタイムを7に", () =>
            {
                DiceCardXmlInfo ego = c.Card(91);
                AtBChanger.Expect(ego.EgoMaxCooltimeValue == 9, "クールタイムが" + ego.EgoMaxCooltimeValue);
                ego.EgoMaxCooltimeValue = 7;
            });

            // ===== カグラ =====
            c.Do("天微星刀のクイック獲得を幕ごとに3回に", () =>
            {
                Patch("Lyra_Babel.PassiveAbility_Kagura_passive2", "OnRoundStart", transpiler: nameof(KaguraQuick3));
            });
            c.PassiveDesc(24, "(幕ごとに5回まで)", "(幕ごとに3回まで)");
            // ===== アーサー =====
            // 本体(アーサーのページ): 下2つのパッシブ(振焼刃・呼吸法)を削除
            // (依頼では「カグラ」の欄にあったが書き間違いで、アーサーのことだった)
            c.RemovePassive(10000022, c.Id(72));
            c.RemovePassive(10000022, c.Id(73));
            c.Do("切磋の最小値増加を削除", () =>
            {
                Patch("Lyra_Babel.PassiveAbility_Arthur_passive3", "BeforeRollDice", transpiler: nameof(SessaNoMin));
            });
            c.PassiveDesc(71, "\nすべてが満たされているなら全ダイスの最小値+1", "");
            c.Do("約束された未来の火傷値増加を+1に", () =>
            {
                Patch("Lyra_Babel.PassiveAbility_Arthur_passive2", "OnGiveKeywordBufByCard", postfix: nameof(PromiseBurnPlus1));
            });
            c.Do("約束された未来の的中時効果", () =>
            {
                Patch("Lyra_Babel.PassiveAbility_Arthur_passive2", "OnSucceedAttack", prefix: nameof(PromiseOnSucceedAttack));
            });
            c.PassiveDesc(70, "バトルページで付与する火傷値+2", "バトルページで付与する火傷値+1");
            c.PassiveDesc(70, "本来のダイス値が\n・最大値なら相手へ火傷値だけ火傷ダメージ(最大10)\n・最小値なら火傷2付与", "本来のダイス値が最大値なら相手へ火傷値だけ火傷ダメージ(最大5)");
            c.Do("エクスカリバーの耐性変化を低い2つだけに", () =>
            {
                Patch("Lyra_Babel.BattleUnitBuf_Arthur_Excalibur_Af", "OnAddBuf", prefix: nameof(ExcaliburTwoResists));
            });
            c.EffectDesc("Arthur_Excalibur_Af_Buf", "すべての耐性が「抵抗」になる", "斬撃・貫通・打撃の耐性のうち低い2つが「抵抗」になる");

            c.Finish();
        }

        // ---------- 共通 ----------
        static Type TypeOf(string fullName)
        {
            Type type = AccessTools.TypeByName(fullName);
            if (type == null)
            {
                throw new Exception("元modのクラス" + fullName + "が見つからない");
            }
            return type;
        }

        static void Patch(string typeName, string methodName, string prefix = null, string postfix = null, string transpiler = null)
        {
            Type type = TypeOf(typeName);
            MethodInfo method = AccessTools.DeclaredMethod(type, methodName);
            if (method == null)
            {
                throw new Exception(type.Name + "." + methodName + "が見つからない");
            }
            new Harmony("AlltheBookLib.HiddenStars." + type.Name + "." + methodName).Patch(method,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(HiddenStarsChange), prefix),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(HiddenStarsChange), postfix),
                transpiler: transpiler == null ? null : new HarmonyMethod(typeof(HiddenStarsChange), transpiler));
        }

        static bool IsCall(CodeInstruction ci, string name)
        {
            return (ci.opcode == OpCodes.Callvirt || ci.opcode == OpCodes.Call) && ci.operand is MethodInfo m && m.Name == name;
        }

        static bool IsStfld(CodeInstruction ci, string name)
        {
            return ci.opcode == OpCodes.Stfld && ci.operand is FieldInfo f && f.Name == name;
        }

        static void SetConst(CodeInstruction ci, int value)
        {
            ci.opcode = OpCodes.Ldc_I4;
            ci.operand = value;
        }

        // 数字 from を to に置き換える。数が想定通りの時だけ
        static IEnumerable<CodeInstruction> ReplaceConst(IEnumerable<CodeInstruction> instructions, int from, int to, int expected, string what)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            List<CodeInstruction> hits = list.FindAll(ci => ci.LoadsConstant(from));
            if (hits.Count != expected)
            {
                throw new Exception(what + "の" + from + "が" + hits.Count + "か所(想定は" + expected + "か所。元modが変わった?)");
            }
            foreach (CodeInstruction ci in hits)
            {
                SetConst(ci, to);
            }
            return list;
        }

        // 幕ごとの回数(パッシブ1つごと)
        class RoundCount
        {
            public int round = -1;
            public int count;
        }

        static readonly ConditionalWeakTable<object, RoundCount> roundCounts = new ConditionalWeakTable<object, RoundCount>();

        static RoundCount CountThisRound(object key)
        {
            RoundCount rc = roundCounts.GetOrCreateValue(key);
            int round = Singleton<StageController>.Instance.RoundTurn;
            if (rc.round != round)
            {
                rc.round = round;
                rc.count = 0;
            }
            return rc;
        }

        public static bool HasBufType(BattleUnitModel unit, string typeName)
        {
            if (unit == null)
            {
                return false;
            }
            return unit.bufListDetail.GetActivatedBufList().Exists(x => x.GetType().Name == typeName && !x.IsDestroyed());
        }

        // ---------- ウアジェト ----------
        // ダメージ量(dmg)に入れる直前に Math.Min(値, 4) を挟む。2か所(通常と砂の城)
        public static IEnumerable<CodeInstruction> BurningSandMax4(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo min = AccessTools.Method(typeof(Math), "Min", new Type[] { typeof(int), typeof(int) });
            List<CodeInstruction> result = new List<CodeInstruction>();
            int found = 0;
            foreach (CodeInstruction ci in instructions)
            {
                if (IsStfld(ci, "dmg"))
                {
                    result.Add(new CodeInstruction(OpCodes.Ldc_I4_4));
                    result.Add(new CodeInstruction(OpCodes.Call, min));
                    found++;
                }
                result.Add(ci);
            }
            if (found != 2)
            {
                throw new Exception("ダメージ量増加の場所が" + found + "か所(元modが変わった?)");
            }
            return result;
        }

        // ---------- ハナ ----------
        static Func<BattleDiceCardModel, string, bool> hasKeyword;

        // 「武装解除」キーワードを持つか(元modの判定を使う。見つからない時はページのキーワードだけ見る)
        public static bool IsDisarmPage(BattleDiceCardModel card)
        {
            if (card == null)
            {
                return false;
            }
            if (hasKeyword != null)
            {
                return hasKeyword(card, "Disarm_Keyword");
            }
            return card.XmlData != null && card.XmlData.Keywords != null && card.XmlData.Keywords.Contains("Disarm_Keyword");
        }

        public static bool HanakiPalmLimit(PassiveAbilityBase __instance, BattlePlayingCardDataInUnitModel curCard)
        {
            if (curCard == null || hasKeyword == null || !hasKeyword(curCard.card, "Disarm_Keyword"))
            {
                return true;   // 元の処理でも何も起きない
            }
            int limit = (__instance.Owner != null && __instance.Owner.emotionDetail.EmotionLevel >= 4) ? 2 : 1;
            RoundCount rc = CountThisRound(__instance);
            if (rc.count >= limit)
            {
                return false;
            }
            rc.count++;
            return true;
        }

        // ---------- カトリナ ----------
        // 味方の候補とページの候補を「コスト1以下の遠距離ページ(弾丸以外)」に絞る
        public static IEnumerable<CodeInstruction> DesperadoCost1(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo allies = AccessTools.Method(typeof(HiddenStarsChange), nameof(DesperadoAllies));
            MethodInfo cards = AccessTools.Method(typeof(HiddenStarsChange), nameof(DesperadoCards));
            List<CodeInstruction> result = new List<CodeInstruction>();
            int a = 0, b = 0;
            foreach (CodeInstruction ci in instructions)
            {
                result.Add(ci);
                if (IsCall(ci, "FindAll") && ci.operand is MethodInfo m)
                {
                    if (m.DeclaringType == typeof(List<BattleUnitModel>))
                    {
                        result.Add(new CodeInstruction(OpCodes.Call, allies));
                        a++;
                    }
                    else if (m.DeclaringType == typeof(List<BattleDiceCardModel>))
                    {
                        result.Add(new CodeInstruction(OpCodes.Call, cards));
                        b++;
                    }
                }
            }
            if (a != 1 || b != 1)
            {
                throw new Exception("候補選びの場所が想定と違う(" + a + "/" + b + ")");
            }
            return result;
        }

        static bool IsCheapRanged(BattleDiceCardModel x)
        {
            return x != null && x.GetSpec().Ranged == CardRange.Far && !ThumbBulletClass.IsBulletId(x.GetID()) && x.GetOriginCost() <= 1;
        }

        public static List<BattleUnitModel> DesperadoAllies(List<BattleUnitModel> list)
        {
            return list?.FindAll(u => u.allyCardDetail.GetAllDeck().Exists(IsCheapRanged));
        }

        public static List<BattleDiceCardModel> DesperadoCards(List<BattleDiceCardModel> list)
        {
            return list?.FindAll(IsCheapRanged);
        }

        // ---------- レヴィウス ----------
        public static bool LeviusLeap(PassiveAbilityBase __instance, BattleDiceBehavior behavior)
        {
            if (behavior?.card == null || behavior.TargetDice?.card == null || __instance.Owner == null)
            {
                return false;
            }
            int mine = behavior.card.speedDiceResultValue;
            int theirs = behavior.TargetDice.card.speedDiceResultValue;
            if (mine > theirs)
            {
                __instance.Owner.breakDetail.RecoverBreak(Math.Min(3, Math.Max(1, (mine - theirs) / 3)));
                if (mine - theirs >= 5 && behavior.card.target != null)
                {
                    RoundCount rc = CountThisRound(__instance);
                    if (rc.count < 2)
                    {
                        rc.count++;
                        behavior.card.target.bufListDetail.AddKeywordBufByEtc(KeywordBuf.Vulnerable, 2, null);
                    }
                }
            }
            return false;
        }

        // ---------- シオン ----------
        // 「光が最大値でないなら」の比較を常に「最大値」側にして、さらに「解禁2以上なら」を「1以上なら」に
        public static IEnumerable<CodeInstruction> ReleaseNoLight(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            int maxAt = list.FindIndex(ci => IsCall(ci, "GetMaxPlayPoint"));
            if (maxAt < 0 || list.FindLastIndex(ci => IsCall(ci, "GetMaxPlayPoint")) != maxAt)
            {
                throw new Exception("光の最大値の確認が1か所でない(元modが変わった?)");
            }
            int twoAt = -1;
            for (int i = maxAt + 1; i < list.Count; i++)
            {
                if (list[i].LoadsConstant(2))
                {
                    twoAt = i;
                    break;
                }
            }
            if (twoAt < 1 || !(list[twoAt - 1].opcode == OpCodes.Ldfld && list[twoAt - 1].operand is FieldInfo f && f.Name == "stack"))
            {
                throw new Exception("「解禁2以上」の確認が見つからない(元modが変わった?)");
            }
            SetConst(list[twoAt], 1);
            // GetMaxPlayPoint() を「捨てて int.MinValue を積む」に。現在の光 < int.MinValue は常に成り立たない
            list[maxAt].opcode = OpCodes.Pop;
            list[maxAt].operand = null;
            list.Insert(maxAt + 1, new CodeInstruction(OpCodes.Ldc_I4, int.MinValue));
            return list;
        }

        public static bool ThiHukuNormal(BattleDiceBehavior behavior)
        {
            BattleUnitModel owner = behavior?.card?.owner;
            BattleUnitModel target = behavior?.card?.target;
            if (owner == null || target == null || (!owner.allyCardDetail.IsHighlander() && owner.allyCardDetail.GetHand().Count < 5))
            {
                return false;
            }
            if (behavior.Detail != BehaviourDetail.Slash)
            {
                return false;
            }
            behavior.ApplyDiceStatBonus(new DiceStatBonus
            {
                dmgRate = AsNormal(target.GetResistHP(BehaviourDetail.Slash)),
                breakRate = AsNormal(target.GetResistBP(BehaviourDetail.Slash))
            });
            return false;
        }

        // 「普通」(×1)として扱うための倍率。「抵抗」×0.5 → +100%、「耐性」×0.25 → +300%。普通以下と免疫はそのまま
        static int AsNormal(AtkResist resist)
        {
            switch (resist)
            {
                case AtkResist.Endure:
                    return 100;
                case AtkResist.Resist:
                    return 300;
                default:
                    return 0;
            }
        }

        // 遂行時の RecoverPlayPoint(2) と失敗時の LoseWhenStartRound(2) を 1 に
        public static IEnumerable<CodeInstruction> PrescriptLight1(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            int recover = 0, lose = 0;
            List<CodeInstruction> targets = new List<CodeInstruction>();
            for (int i = 1; i < list.Count; i++)
            {
                bool isRecover = IsCall(list[i], "RecoverPlayPoint");
                bool isLose = IsCall(list[i], "LoseWhenStartRound");
                if (!isRecover && !isLose)
                {
                    continue;
                }
                if (isRecover)
                {
                    recover++;
                }
                else
                {
                    lose++;
                }
                if (!list[i - 1].LoadsConstant(2))
                {
                    throw new Exception("光の増減が2でない(元modが変わった?)");
                }
                targets.Add(list[i - 1]);
            }
            if (recover != 1 || lose != 1)
            {
                throw new Exception("光の増減の場所が想定と違う(" + recover + "/" + lose + ")");
            }
            foreach (CodeInstruction ci in targets)
            {
                SetConst(ci, 1);
            }
            return list;
        }

        // ---------- キリム ----------
        public static bool KirimShinDmg1(BattleDiceBehavior behavior)
        {
            behavior?.ApplyDiceStatBonus(new DiceStatBonus
            {
                max = 1,
                dmg = 1
            });
            return false;
        }

        public static IEnumerable<CodeInstruction> OracleMax3UseCard(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceConst(instructions, 5, 3, 4, "神託代行者(ページ使用時)");
        }

        public static IEnumerable<CodeInstruction> OracleMax3RoundEnd(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceConst(instructions, 5, 3, 1, "神託代行者(幕終了時)");
        }

        // 神託背理: 幕開始時に選んだレアリティ(バフごと)
        static readonly ConditionalWeakTable<BattleUnitBuf, List<Rarity>> oracleRarities = new ConditionalWeakTable<BattleUnitBuf, List<Rarity>>();

        public static void OracleHidingPick(BattleUnitBuf __instance, BattleUnitModel ____owner)
        {
            List<Rarity> picked = new List<Rarity>();
            int count = __instance.stack / 15;
            if (____owner != null && count > 0)
            {
                // 元の選び方と同じく、デッキからランダムに1枚選んでそのレアリティにする(選び済みのレアリティは除く)
                List<BattleDiceCardModel> deck = new List<BattleDiceCardModel>(____owner.allyCardDetail.GetAllDeck());
                while (picked.Count < count && deck.Count > 0)
                {
                    Rarity r = RandomUtil.SelectOne(deck).GetRarity();
                    picked.Add(r);
                    deck.RemoveAll(x => x.GetRarity() == r);
                }
            }
            oracleRarities.Remove(__instance);
            oracleRarities.Add(__instance, picked);
        }

        public static bool OracleHidingCost(BattleUnitBuf __instance, BattleDiceCardModel card, ref int __result)
        {
            __result = 0;
            if (card != null && oracleRarities.TryGetValue(__instance, out List<Rarity> picked) && picked.Contains(card.GetRarity()))
            {
                __result = -1;
            }
            return false;
        }

        static FieldInfo kirimPage2Bufs;

        public static void KirimPage2NoDecay(object __instance)
        {
            if (__instance == null || kirimPage2Bufs == null)
            {
                return;
            }
            KeywordBuf[] list = kirimPage2Bufs.GetValue(__instance) as KeywordBuf[];
            if (list == null || Array.IndexOf(list, KeywordBuf.Decay) < 0)
            {
                return;
            }
            kirimPage2Bufs.SetValue(__instance, Array.FindAll(list, x => x != KeywordBuf.Decay));
        }

        public static IEnumerable<CodeInstruction> KirimEgoOnce(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceConst(instructions, 3, 1, 1, "EGOの付与回数");
        }

        // ---------- カグラ ----------
        // num2 = 5(クイック獲得の残り回数)を 3 に。もう1つの5(天微星刀5以上)はそのまま
        public static IEnumerable<CodeInstruction> KaguraQuick3(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            List<CodeInstruction> targets = new List<CodeInstruction>();
            for (int i = 1; i < list.Count; i++)
            {
                if (IsStfld(list[i], "num2") && list[i - 1].LoadsConstant(5))
                {
                    targets.Add(list[i - 1]);
                }
            }
            if (targets.Count != 1)
            {
                throw new Exception("クイック獲得回数の場所が" + targets.Count + "か所(元modが変わった?)");
            }
            SetConst(targets[0], 3);
            return list;
        }

        // ---------- アーサー ----------
        // 最小値の Math.Max(0, 条件数-3) を常に0に
        public static IEnumerable<CodeInstruction> SessaNoMin(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            List<CodeInstruction> hits = list.FindAll(ci => ci.opcode == OpCodes.Call && ci.operand is MethodInfo m && m.DeclaringType == typeof(Math) && m.Name == "Max");
            if (hits.Count != 1)
            {
                throw new Exception("最小値増加の場所が" + hits.Count + "か所(元modが変わった?)");
            }
            hits[0].operand = AccessTools.Method(typeof(HiddenStarsChange), nameof(Zero));
            return list;
        }

        public static int Zero(int a, int b)
        {
            return 0;
        }

        public static void PromiseBurnPlus1(ref int __result)
        {
            if (__result == 2)
            {
                __result = 1;
            }
        }

        // 的中時: 本来のダイス値が最大値なら火傷値だけダメージ(最大5)。最小値時の火傷付与は無し
        public static bool PromiseOnSucceedAttack(BattleDiceBehavior behavior)
        {
            BattleUnitModel target = behavior?.card?.target;
            if (target == null)
            {
                return false;
            }
            if (behavior.DiceVanillaValue == behavior.GetDiceMax())
            {
                BattleUnitBuf burn = target.bufListDetail.GetActivatedBuf(KeywordBuf.Burn);
                if (burn != null && !burn.IsDestroyed())
                {
                    target.TakeDamage(Math.Min(5, burn.stack), (DamageType)0, null, KeywordBuf.None);
                }
            }
            return false;
        }

        // 元のコアページの斬撃・貫通・打撃の耐性のうち低い2つ(同じなら斬撃→貫通→打撃の順)を、「抵抗」より低ければ「抵抗」に。
        // 元の耐性で選ぶので、何度呼ばれても同じ2つになる
        public static bool ExcaliburTwoResists(BattleUnitBuf __instance, BattleUnitModel ____owner)
        {
            BookModel book = ____owner?.Book;
            BookEquipEffect eq = book?.ClassInfo?.EquipEffect;
            if (eq != null)
            {
                BehaviourDetail[] kinds = { BehaviourDetail.Slash, BehaviourDetail.Penetrate, BehaviourDetail.Hit };
                AtkResist[] orig = { eq.SResist, eq.PResist, eq.HResist };
                List<int> order = new List<int> { 0, 1, 2 };
                order.Sort((x, y) => orig[x] != orig[y] ? orig[x].CompareTo(orig[y]) : x.CompareTo(y));
                for (int i = 0; i < 2; i++)
                {
                    BehaviourDetail kind = kinds[order[i]];
                    if (book.GetResistHP(kind) < AtkResist.Endure)
                    {
                        book.SetResistHP(kind, AtkResist.Endure);
                    }
                }
            }
            if (__instance.stack > 10)
            {
                __instance.stack = 10;
            }
            if (__instance.stack < 1)
            {
                __instance.stack = 0;
            }
            return false;
        }
    }

    // 砂裂: 自身の保護の値だけこの幕に脆弱(最大5)
    public class DiceCardSelfAbility_AtB_SandCrack5 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] 自身の保護の値だけ脆弱を付与(最大5)";

        public override void OnUseCard()
        {
            if (card.target == null)
            {
                return;
            }
            BattleUnitBuf protection = owner.bufListDetail.GetActivatedBuf(KeywordBuf.Protection);
            if (protection != null)
            {
                card.target.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Vulnerable, Math.Min(5, protection.stack), owner);
            }
        }
    }

    // 選別の1ダイス目: 保護の値だけ威力増加(最大4)
    public class DiceCardAbility_AtB_Udjat3_card1Max4 : DiceCardAbilityBase
    {
        public static string Desc = "保護値だけ威力が増加(最大4)";

        public override void BeforeRollDice()
        {
            base.BeforeRollDice();
            BattleUnitBuf protection = owner.bufListDetail.GetActivatedBuf(KeywordBuf.Protection);
            if (protection != null)
            {
                behavior.ApplyDiceStatBonus(new DiceStatBonus
                {
                    power = Math.Min(4, protection.stack)
                });
            }
        }
    }

    // 流断の2ダイス目: 再使用回数を元より1回少なく(最大2)。的中時の効果は元と同じ
    public class DiceCardAbility_AtB_Hanaki_dice3 : DiceCardAbilityBase
    {
        public static string Desc = "このダイスは(相手の武装解除/2-1)回使用する(最大2)\n[的中] この幕に武装解除1付与。相手の武装解除の数値が5以上なら次の幕に付与";

        private int _repeatCountMax;
        private int _repeatCount;

        public override void AfterAction()
        {
            base.AfterAction();
            BattleUnitBuf disarm = behavior.card.target?.bufListDetail.GetActivatedBuf(KeywordBuf.Disarm);
            if (disarm != null)
            {
                _repeatCountMax = Math.Max(0, Math.Min(3, disarm.stack / 2) - 1);
            }
            if (_repeatCount < _repeatCountMax)
            {
                _repeatCount++;
                ActivateBonusAttackDice();
            }
        }

        public override void OnSucceedAttack(BattleUnitModel target)
        {
            base.OnSucceedAttack(target);
            if (target == null)
            {
                return;
            }
            BattleUnitBuf disarm = target.bufListDetail.GetActivatedBuf(KeywordBuf.Disarm);
            // 元modと同じく3以上で次の幕に(説明文の「5以上」は元modのまま)
            if (disarm != null && disarm.stack >= 3)
            {
                target.bufListDetail.AddKeywordBufByCard(KeywordBuf.Disarm, 1, null);
            }
            else
            {
                target.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Disarm, 1, null);
            }
        }
    }

    // 過電突破: 充電を4まで消耗して威力+1、4消耗したなら追加で+1
    public class DiceCardSelfAbility_AtB_WarpCrew4_Card7 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] 充電を4まで消耗し、このページのダイスの威力+1\n充電を4消耗したなら追加で威力+1";

        public override void OnUseCard()
        {
            BattleUnitBuf_warpCharge charge = owner.bufListDetail.GetActivatedBuf(KeywordBuf.WarpCharge) as BattleUnitBuf_warpCharge;
            if (charge == null)
            {
                return;
            }
            int used = Math.Min(4, charge.stack);
            if (used <= 0)
            {
                return;
            }
            charge.UseStack(used, true);
            card.ApplyDiceStatBonus(DiceMatch.AllDice, new DiceStatBonus
            {
                power = used >= 4 ? 2 : 1
            });
        }
    }

    // 躍進する火焰: ランダムな味方3名にパワー1
    public class DiceCardSelfAbility_AtB_Emeria_card1 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] ランダムな味方3名にパワー1付与";

        public override void OnStartBattle()
        {
            base.OnStartBattle();
            foreach (BattleUnitModel unit in AtBBattle.RandomAllies(owner.faction, 3))
            {
                unit.bufListDetail.AddKeywordBufThisRoundByCard(KeywordBuf.Strength, 1, owner);
            }
        }
    }

    // 規律に従い: 弾丸を1枚ずつ
    public class DiceCardSelfAbility_AtB_Katrina_page5 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] 自分と「弾丸補給」パッシブを持つランダムな味方2名の手元にランダムな弾丸を1枚追加";

        public override void OnStartBattle()
        {
            base.OnStartBattle();
            owner.allyCardDetail.AddNewCard(ThumbBulletClass.GetRandomBulletId(), false);
            List<BattleUnitModel> list = BattleObjectManager.instance.GetAliveList(false).FindAll(x => x.faction == owner.faction && x.passiveDetail.HasPassive<PassiveAbility_250005>() && x != owner);
            for (int i = 0; i < 2 && list.Count > 0; i++)
            {
                BattleUnitModel unit = RandomUtil.SelectOne(list);
                unit.allyCardDetail.AddNewCard(ThumbBulletClass.GetRandomBulletId(), false);
                list.Remove(unit);
            }
        }
    }

    // 礼砲: 使用時の効果を戦闘開始時に移す
    public class DiceCardSelfAbility_AtB_Katrina_page2 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[戦闘開始] 自分を除くランダムな味方2名へダメージ量増加2付与。相手が「指名手配」状態なら次の幕に全ての味方へパワー1付与";

        public override void OnStartBattle()
        {
            base.OnStartBattle();
            List<BattleUnitModel> list = BattleObjectManager.instance.GetAliveList(false).FindAll(x => x.faction == owner.faction && x != owner);
            for (int i = 0; i < 2 && list.Count > 0; i++)
            {
                BattleUnitModel unit = RandomUtil.SelectOne(list);
                unit.bufListDetail.AddKeywordBufThisRoundByEtc(KeywordBuf.DmgUp, 2, owner);
                list.Remove(unit);
            }
            if (card.target != null && HiddenStarsChange.HasBufType(card.target, "BattleUnitBuf_Katrina_target"))
            {
                foreach (BattleUnitModel unit in BattleObjectManager.instance.GetAliveList(false).FindAll(x => x.faction == owner.faction))
                {
                    unit.bufListDetail.AddKeywordBufByCard(KeywordBuf.Strength, 1, null);
                }
            }
        }
    }

    // 都市に沈む意思: 「解禁」状態の追加回復を削除
    public class DiceCardSelfAbility_AtB_Index_self1 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] ページを1枚引く。「唯一」状態なら光を2回復";

        public override void OnUseCard()
        {
            owner.allyCardDetail.DrawCards(1);
            if (owner.allyCardDetail.IsHighlander())
            {
                owner.cardSlotDetail.RecoverPlayPoint(2);
            }
        }
    }

    // 処罰執行: コスト減少を削除、威力低下は「唯一」状態なら-1
    public class DiceCardSelfAbility_AtB_Index_self2 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[マッチ時] 「唯一」状態なら相手のダイスの威力-1";

        public override void BeforeRollDice(BattleDiceBehavior behavior)
        {
            if (owner.allyCardDetail.IsHighlander() && behavior.TargetDice != null)
            {
                behavior.TargetDice.ApplyDiceStatBonus(new DiceStatBonus
                {
                    power = -1
                });
            }
        }
    }

    // 呼吸: 光の回復で数える「武装解除」ページから自分自身を除く(それ以外は元と同じ)
    public class DiceCardSelfAbility_AtB_Hanaki_page3 : DiceCardSelfAbilityBase
    {
        public static string Desc = "[使用時] ページを1枚引き、この幕にて使用するこのページ以外の「武装解除」キーワードを持つページの枚数だけ光を回復(最大3)";

        public override void OnUseCard()
        {
            owner.allyCardDetail.DrawCards(1);
            int num = 0;
            List<BattlePlayingCardDataInUnitModel> slots = owner.cardSlotDetail.cardAry;
            for (int i = 0; i < slots.Count; i++)
            {
                BattlePlayingCardDataInUnitModel val = slots[i];
                if (val != null && val != card && !val.isDestroyed && val.GetDiceBehaviorList().Count > 0 && HiddenStarsChange.IsDisarmPage(val.card))
                {
                    num++;
                }
            }
            owner.cardSlotDetail.RecoverPlayPoint(Math.Min(3, num));
        }
    }
}
