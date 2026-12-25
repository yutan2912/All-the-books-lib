using HarmonyLib;
using LOR_DiceSystem;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace AlltheBookLib
{
    // 「Tonkiti(都市の星)」(TonkiTiStarofCity) の調整。神託代行者=オネットもこのmodの中にいる
    public static class TonkitiChange
    {
        public const string pid = "TonkiTiStarofCity";

        static readonly LorId speed3 = new LorId(10008);  // 速度3

        // 元modのクラス名(元modのdllは参照せず、名前で探す)
        const string ns = "Tonkiti_StarofCity.";
        const string onettNs = "Tonkiti_StarofCity.Index_Onett.";

        public static void Apply()
        {
            AtBChanger c = new AtBChanger("Tonkiti", pid);

            // ===== 光輝事務所 =====
            c.SpeedRange(10000008, 4, 6, 3, 6);   // ルミナール: 速度 4-6 → 3-6
            // 威光をこの手に: 使い捨て化 + 防御反撃 3-6 を追加(見た目は1ダイス目の防御を写す)
            c.AddOption(34, CardOption.ExhaustOnUse);
            c.AddDice(34, 2, 0, BehaviourType.Standby, BehaviourDetail.Guard, 3, 6);

            // ===== ハナ協会6課 =====
            // 眞-強撃: ハナ系の核心ページ(ウォーカー・ハナ協会6課・エルタ)の専用ページに
            AtBPatches.AddEffectText("AtB_Hana6Only", "ハナ協会6課専用ページ", "このページはウォーカー、ハナ協会6課、エルタのページにのみ装着可能。");
            c.OnlyPage(46, "AtB_Hana6Only", 10000001, 10000002, 10000013);

            // ===== 白い軌跡 =====
            c.Dice(26, 0, 7, 10, 5, 10);   // クリスタルアトリエ: 1ダイス目の回避 7-10 → 5-10
            // 白の乱舞(18と19): 「防御」扱いの攻撃ダイスを本当の攻撃ダイス(見た目どおり斬撃・貫通・打撃)に。
            // 防御扱いでなくなると忍耐が乗らなくなるので、忍耐は「軌跡/5」までだけ乗るようにする
            c.Do("白の乱舞: 軌跡を探す", () =>
            {
                locusType = TypeOf(ns + "White_Locus.BattleUnitBuf_White_Locus");
            });
            foreach (int id in new int[] { 18, 19 })
            {
                c.DiceDetail(id, 0, BehaviourDetail.Guard, BehaviourDetail.Slash);
                c.DiceDetail(id, 1, BehaviourDetail.Guard, BehaviourDetail.Penetrate);
                c.DiceDetail(id, 2, BehaviourDetail.Guard, BehaviourDetail.Hit);
                c.CardScript(id, "SyaronEgoUseDice", "AtB_SyaronEgoUseDice");
            }

            // ===== 2級フィクサー =====
            // 武装解除: [マッチ勝利] → [的中]
            c.DiceScript(10, 0, "Class2_disarmament", "AtB_Class2_disarmamentHit");
            // 斬り拓く: 2ダイス目の効果を削除、[使用時] 次の幕にパワー1(ゲーム本体の効果)
            c.DiceScript(13, 1, "ally2strength1atk", "");
            c.CardScript(13, "", "strength1");
            c.Dice(15, 0, 8, 17, 8, 15);   // 強固な守り: 1ダイス目 8-17 → 8-15
            c.Dice(15, 1, 3, 10, 3, 8);    // 2ダイス目 3-10 → 3-8

            // ===== 神託代行者(オネット) =====
            // 全体: ランダムデバフから腐食を削除
            // 元modの不具合: 指令より下賜された剣はデバフを選ぶ時にバフの表の長さを使っていて、たまにエラーで止まる。
            // 腐食を消すとデバフの表がさらに短くなってエラーが増えるので、この修正ができた時だけ腐食を消す
            c.Do("指令より下賜された剣: デバフ選択の不具合修正と腐食の削除", () =>
            {
                Type type = TypeOf(onettNs + "PassiveAbility_Index_Onett_Passive3");
                Harmony h = new Harmony("AlltheBookLib.Tonkiti.DebuffIndex");
                h.Patch(MethodOf(type, "OnSucceedAttack"), transpiler: new HarmonyMethod(typeof(TonkitiChange), nameof(FixDebuffIndex)));
                h.Patch(MethodOf(type, "OnWinParrying"), transpiler: new HarmonyMethod(typeof(TonkitiChange), nameof(FixDebuffIndex)));
                RemoveDecayFrom(onettNs + "PassiveAbility_Index_Onett_Passive3", "BUF_ARRAY2", nameof(RemoveDecayPassive3), "AlltheBookLib.Tonkiti.Decay1");
            });
            c.Do("ランダムデバフから腐食を削除(オネットのページ効果)", () =>
            {
                RemoveDecayFrom(ns + "DiceCardSelfAbility_Index_OnettSelfAbility1", "BUF_ARRAY", nameof(RemoveDecaySelfAbility1), "AlltheBookLib.Tonkiti.Decay2");
            });

            // 速度-解禁 → 速度3(司書の核心ページだけ)
            c.ReplacePassive(10000014, c.Id(24), speed3);

            // 解禁: 混乱抵抗値の回復量を「解禁」の数×3に(5/10/15 → 3/6/9)
            c.Do("解禁の混乱抵抗値回復", () =>
            {
                new Harmony("AlltheBookLib.Tonkiti.Unlock").Patch(MethodOf(TypeOf(onettNs + "BattleUnitBuf_Index_Onett_Unlock"), "OnRoundEnd"),
                    transpiler: new HarmonyMethod(typeof(TonkitiChange), nameof(UnlockBreakTimes3)));
            });
            c.EffectDesc("Index_Onett_Unlock", "混乱抵抗値を5回復", "混乱抵抗値を3回復");
            c.EffectDesc("Index_Onett_Unlock", "混乱抵抗値を10回復", "混乱抵抗値を6回復");
            c.EffectDesc("Index_Onett_Unlock", "混乱抵抗値を15回復", "混乱抵抗値を9回復");
            c.EffectDesc("Index_Onett_Unlock1", "混乱抵抗値を5回復", "混乱抵抗値を3回復");
            c.EffectDesc("Index_Onett_Unlock2", "混乱抵抗値を10回復", "混乱抵抗値を6回復");
            c.EffectDesc("Index_Onett_Unlock3", "混乱抵抗値を15回復", "混乱抵抗値を9回復");

            // 心-代行: 混乱抵抗値関連を削除(Replicant初使用時・混乱時の全快と、混乱の解除)。「心-代行」は今まで通り得る
            c.Do("心-代行の混乱抵抗値回復を削除", () =>
            {
                Type type = TypeOf(onettNs + "PassiveAbility_Index_Onett_Passive4");
                Harmony h = new Harmony("AlltheBookLib.Tonkiti.Sin");
                h.Patch(MethodOf(type, "OnUseCard"), transpiler: new HarmonyMethod(typeof(TonkitiChange), nameof(SinOnUseCard)));
                h.Patch(MethodOf(type, "OnRoundEndTheLast"), transpiler: new HarmonyMethod(typeof(TonkitiChange), nameof(SinOnRoundEnd)));
            });
            c.PassiveDesc(27, "混乱抵抗値を全快し、", "");
            // 心-代行のバフ: 速度+1・バフ付与量+1 をやめて、全ダイスの最大値+1・ダメージ量+1 に
            c.Do("心-代行のバフを最大値+1・ダメージ量+1に", () =>
            {
                sinType = TypeOf(onettNs + "BattleUnitBuf_Index_Onett_Sin");
                Harmony h = new Harmony("AlltheBookLib.Tonkiti.SinBuf");
                h.Patch(MethodOf(sinType, "GetSpeedDiceAdder"), prefix: new HarmonyMethod(typeof(TonkitiChange), nameof(SinNoSpeed)));
                h.Patch(MethodOf(TypeOf(onettNs + "PassiveAbility_Index_Onett_Passive4"), "OnGiveKeywordBufByCard"), prefix: new HarmonyMethod(typeof(TonkitiChange), nameof(SinNoBufAdd)));
                // シンのバフ自体はダイスの処理を持っていないので、バフ共通の処理に「シンの時だけ」足す
                MethodInfo baseRoll = AccessTools.DeclaredMethod(typeof(BattleUnitBuf), "BeforeRollDice", new Type[] { typeof(BattleDiceBehavior) });
                if (baseRoll == null)
                {
                    throw new Exception("BattleUnitBuf.BeforeRollDiceが見つからない");
                }
                h.Patch(baseRoll, postfix: new HarmonyMethod(typeof(TonkitiChange), nameof(SinMaxDmg)));
            });
            c.EffectDesc("Index_Onett_Sin", "速度が1増加。バトルページでバフを得るか付与する時、付与量+1(幕ごとに3回)", "全ダイスの最大値+1。攻撃で与えるダメージ量+1");

            // 心に刻まれた傷: ダイス効果を削除(1・3・4ダイス目。2ダイス目の回避は元から効果なし)
            c.DiceScript(55, 0, "Index_OnettDiceAbility6", "");
            c.DiceScript(55, 2, "Index_OnettDiceAbility7", "");
            c.DiceScript(55, 3, "Index_OnettDiceAbility8", "");

            // 淡々なる代行: 1ダイス目の「唯一なら威力+4」を+2に
            c.DiceScript(49, 0, "powerUpDice4highlander", "AtB_powerUpDice2highlander");
            c.Do("淡々なる代行の説明文", () =>
            {
                // 元の効果(ゲーム本体)の説明文の数字だけ変える。見つからなければ自前の説明文のまま
                List<string> cur = Singleton<BattleCardAbilityDescXmlList>.Instance.GetAbilityDesc("powerUpDice4highlander");
                string desc = cur == null ? "" : string.Join("\n", cur.ToArray());
                if (desc.Contains("+4"))
                {
                    AtBPatches.abilityDescOverride["AtB_powerUpDice2highlander"] = desc.Replace("+4", "+2");
                }
            });

            c.Dice(50, 0, 3, 7, 4, 7);   // 指令の思うままに: 1ダイス目の最低値+1(光回復は元から3)

            // 代行者の剣: ダイス効果を削除
            c.DiceScript(51, 0, "Index_OnettDiceAbility1", "");
            c.DiceScript(51, 1, "Index_OnettDiceAbility2", "");

            // 必然の収束: 1ダイス目 4-7 → 3-7、4ダイス目 2-3 → 3-4、3ダイス目を削除
            c.Dice(52, 0, 4, 7, 3, 7);
            c.Dice(52, 3, 2, 3, 3, 4);
            c.RemoveDice(52, 4, 2);

            // 抹殺: オネットの専用ページに。コスト減少を「バフの種類-1」に
            c.OnlyPage(54, "IndexOnetOnly", 10000014);
            c.Do("抹殺のコスト減少を種類-1に", () =>
            {
                Type buf = TypeOf(ns + "DiceCardSelfAbility_Index_OnettSelfAbility6+BattleDiceCardBuf_OnettcostDownCard");
                ConstructorInfo ctor = AccessTools.DeclaredConstructor(buf, new Type[] { typeof(int) });
                if (ctor == null)
                {
                    throw new Exception("コスト減少の作り方が見つからない");
                }
                new Harmony("AlltheBookLib.Tonkiti.CostDown").Patch(ctor, prefix: new HarmonyMethod(typeof(TonkitiChange), nameof(CostDownMinus1)));
            });
            c.AbilityDesc("Index_OnettSelfAbility6", "自分のバフの種類の数だけ", "自分のバフの種類の数-1だけ");

            // Replicant(EGO版56と通常版57): ページ効果を削除、ダイス効果を「次の幕に」バフを得るに
            c.CardScript(56, "Index_OnettSelfAbility8", "");
            c.DiceScript(56, 0, "Index_OnettDiceAbility9", "AtB_Onett_ReplicantNext");
            c.CardScript(57, "Index_OnettSelfAbility8", "");
            c.DiceScript(57, 0, "Index_OnettDiceAbility9", "AtB_Onett_ReplicantNext");

            c.Finish();
        }

        static Type TypeOf(string fullName)
        {
            Type type = AccessTools.TypeByName(fullName);
            if (type == null)
            {
                throw new Exception("元modのクラス" + fullName + "が見つからない");
            }
            return type;
        }

        // ---------- 白の乱舞 ----------
        public static Type locusType;

        public static int LocusStack(BattleUnitModel unit)
        {
            if (unit == null || locusType == null)
            {
                return 0;
            }
            BattleUnitBuf buf = unit.bufListDetail.GetActivatedBufList().Find(b => b != null && !b.IsDestroyed() && b.GetType() == locusType);
            return buf == null ? 0 : buf.stack;
        }

        // ---------- 心-代行のバフ ----------
        static Type sinType;

        public static bool SinNoSpeed(ref int __result)
        {
            __result = 0;
            return false;
        }

        public static bool SinNoBufAdd(ref int __result)
        {
            __result = 0;
            return false;
        }

        public static void SinMaxDmg(BattleUnitBuf __instance, BattleDiceBehavior behavior)
        {
            if (behavior != null && sinType != null && __instance.GetType() == sinType && !__instance.IsDestroyed())
            {
                behavior.ApplyDiceStatBonus(new DiceStatBonus
                {
                    max = 1,
                    dmg = 1
                });
            }
        }

        static MethodInfo MethodOf(Type type, string methodName)
        {
            MethodInfo method = AccessTools.DeclaredMethod(type, methodName);
            if (method == null)
            {
                throw new Exception(type.Name + "." + methodName + "が見つからない");
            }
            return method;
        }

        // ---------- 腐食の削除 ----------
        static FieldInfo passive3Debuffs;
        static FieldInfo selfAbility1Bufs;

        // 作った直後に表から腐食を抜く。作り直して確認もする
        static void RemoveDecayFrom(string typeName, string fieldName, string postfixName, string harmonyId)
        {
            Type type = TypeOf(typeName);
            FieldInfo field = AccessTools.Field(type, fieldName);
            if (field == null || field.FieldType != typeof(KeywordBuf[]))
            {
                throw new Exception(fieldName + "が見つからない");
            }
            KeywordBuf[] before = (KeywordBuf[])field.GetValue(Activator.CreateInstance(type));
            AtBChanger.Expect(before != null && Array.IndexOf(before, KeywordBuf.Decay) >= 0, "表に腐食が無い");
            if (postfixName == nameof(RemoveDecayPassive3))
            {
                passive3Debuffs = field;
            }
            else
            {
                selfAbility1Bufs = field;
            }
            ConstructorInfo ctor = AccessTools.DeclaredConstructor(type, Type.EmptyTypes);
            new Harmony(harmonyId).Patch(ctor, postfix: new HarmonyMethod(typeof(TonkitiChange), postfixName));
            KeywordBuf[] after = (KeywordBuf[])field.GetValue(Activator.CreateInstance(type));
            AtBChanger.Expect(after != null && after.Length == before.Length - 1 && Array.IndexOf(after, KeywordBuf.Decay) < 0, "腐食を消せなかった");
        }

        public static void RemoveDecayPassive3(object __instance)
        {
            RemoveDecay(__instance, passive3Debuffs);
        }

        public static void RemoveDecaySelfAbility1(object __instance)
        {
            RemoveDecay(__instance, selfAbility1Bufs);
        }

        static void RemoveDecay(object instance, FieldInfo field)
        {
            if (instance == null || field == null)
            {
                return;
            }
            KeywordBuf[] list = field.GetValue(instance) as KeywordBuf[];
            if (list == null || Array.IndexOf(list, KeywordBuf.Decay) < 0)
            {
                return;
            }
            field.SetValue(instance, Array.FindAll(list, x => x != KeywordBuf.Decay));
        }

        // デバフの表(BUF_ARRAY2)から選ぶ時に、バフの表(BUF_ARRAY)の長さを使っている所を直す。1か所だけのはず
        public static IEnumerable<CodeInstruction> FixDebuffIndex(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            int found = 0;
            FieldInfo debuffs = null;
            string last = null;
            foreach (CodeInstruction ci in list)
            {
                if (ci.opcode == OpCodes.Ldfld && ci.operand is FieldInfo f && (f.Name == "BUF_ARRAY" || f.Name == "BUF_ARRAY2"))
                {
                    if (f.Name == "BUF_ARRAY2")
                    {
                        debuffs = f;
                    }
                    if (f.Name == "BUF_ARRAY" && last == "BUF_ARRAY2")
                    {
                        found++;
                    }
                    last = f.Name;
                }
            }
            if (found != 1 || debuffs == null)
            {
                throw new Exception("デバフ選択の場所が" + found + "か所(元modが変わった?)");
            }
            last = null;
            foreach (CodeInstruction ci in list)
            {
                if (ci.opcode == OpCodes.Ldfld && ci.operand is FieldInfo f && (f.Name == "BUF_ARRAY" || f.Name == "BUF_ARRAY2"))
                {
                    if (f.Name == "BUF_ARRAY" && last == "BUF_ARRAY2")
                    {
                        ci.operand = debuffs;
                        last = null;
                        continue;
                    }
                    last = f.Name;
                }
            }
            return list;
        }

        // ---------- 解禁 ----------
        // RecoverBreak の直前の 5/10/15 を 3/6/9 に。3か所とも見つかった時だけ書き換える
        public static IEnumerable<CodeInstruction> UnlockBreakTimes3(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            int[] from = { 5, 10, 15 };
            int[] to = { 3, 6, 9 };
            bool[] seen = new bool[3];
            List<KeyValuePair<CodeInstruction, int>> targets = new List<KeyValuePair<CodeInstruction, int>>();
            for (int i = 1; i < list.Count; i++)
            {
                if (!IsCall(list[i], "RecoverBreak"))
                {
                    continue;
                }
                for (int k = 0; k < 3; k++)
                {
                    if (list[i - 1].LoadsConstant(from[k]))
                    {
                        if (seen[k])
                        {
                            throw new Exception("解禁の回復量" + from[k] + "が2か所(元modが変わった?)");
                        }
                        seen[k] = true;
                        targets.Add(new KeyValuePair<CodeInstruction, int>(list[i - 1], to[k]));
                    }
                }
            }
            if (!(seen[0] && seen[1] && seen[2]) || targets.Count != 3)
            {
                throw new Exception("解禁の回復量の場所が想定と違う(元modが変わった?)");
            }
            foreach (KeyValuePair<CodeInstruction, int> t in targets)
            {
                t.Key.opcode = OpCodes.Ldc_I4;
                t.Key.operand = t.Value;
            }
            return list;
        }

        // ---------- 心-代行 ----------
        public static IEnumerable<CodeInstruction> SinOnUseCard(IEnumerable<CodeInstruction> instructions)
        {
            return RemoveBreakRecovery(instructions, 2, 0, 0);
        }

        public static IEnumerable<CodeInstruction> SinOnRoundEnd(IEnumerable<CodeInstruction> instructions)
        {
            return RemoveBreakRecovery(instructions, 2, 1, 1);
        }

        // 混乱抵抗値の回復(RecoverBreak)、混乱からの復帰(RecoverBreakLife)、混乱解除(nextTurnBreak = false)を、
        // 積んだ値を捨てる命令(pop)に置き換えて何もしないようにする。数が想定通りの時だけ書き換える
        static IEnumerable<CodeInstruction> RemoveBreakRecovery(IEnumerable<CodeInstruction> instructions, int recoverBreak, int recoverBreakLife, int nextTurnBreak)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            int rb = 0, rbl = 0, ntb = 0;
            foreach (CodeInstruction ci in list)
            {
                if (IsCall(ci, "RecoverBreak"))
                {
                    rb++;
                }
                else if (IsCall(ci, "RecoverBreakLife"))
                {
                    rbl++;
                }
                else if (IsNextTurnBreakStore(ci))
                {
                    ntb++;
                }
            }
            if (rb != recoverBreak || rbl != recoverBreakLife || ntb != nextTurnBreak)
            {
                throw new Exception("心-代行の混乱抵抗値処理の数が想定と違う(" + rb + "/" + rbl + "/" + ntb + ")");
            }
            List<CodeInstruction> result = new List<CodeInstruction>();
            foreach (CodeInstruction ci in list)
            {
                int pops = 0;
                if (IsCall(ci, "RecoverBreak"))
                {
                    pops = 2;   // breakDetail, 回復量
                }
                else if (IsCall(ci, "RecoverBreakLife"))
                {
                    pops = 3;   // unit, 回復量, bool
                }
                else if (IsNextTurnBreakStore(ci))
                {
                    pops = 2;   // breakDetail, false
                }
                if (pops == 0)
                {
                    result.Add(ci);
                    continue;
                }
                // 飛び先の目印(ラベル)を消さないように、元の命令自体をpopに変える
                ci.opcode = OpCodes.Pop;
                ci.operand = null;
                result.Add(ci);
                for (int i = 1; i < pops; i++)
                {
                    result.Add(new CodeInstruction(OpCodes.Pop));
                }
            }
            return result;
        }

        static bool IsCall(CodeInstruction ci, string name)
        {
            return (ci.opcode == OpCodes.Callvirt || ci.opcode == OpCodes.Call) && ci.operand is MethodInfo m && m.Name == name;
        }

        static bool IsNextTurnBreakStore(CodeInstruction ci)
        {
            return ci.opcode == OpCodes.Stfld && ci.operand is FieldInfo f && f.Name == "nextTurnBreak";
        }

        // ---------- 抹殺 ----------
        public static void CostDownMinus1(ref int count)
        {
            count -= 1;
        }
    }

    // 武装解除: [的中] 次の幕に虚弱1、武装解除1を付与
    public class DiceCardAbility_AtB_Class2_disarmamentHit : DiceCardAbilityBase
    {
        public static string Desc = "[的中] 次の幕に虚弱1、武装解除1を付与";

        public override string[] Keywords => new string[] { "Weak_Keyword", "Disarm_Keyword" };

        public override void OnSucceedAttack(BattleUnitModel target)
        {
            if (target == null)
            {
                return;
            }
            target.bufListDetail.AddKeywordBufByCard(KeywordBuf.Weak, 1, owner);
            target.bufListDetail.AddKeywordBufByCard(KeywordBuf.Disarm, 1, owner);
        }
    }

    // 淡々なる代行: 「唯一」状態ならダイス威力+2(ゲーム本体の「唯一なら威力+4」の+2版)
    public class DiceCardAbility_AtB_powerUpDice2highlander : DiceCardAbilityBase
    {
        public static string Desc = "「唯一」状態ならダイス威力+2";

        public override string[] Keywords => new string[] { "OnlyOne_Keyword" };

        public override void BeforeRollDice()
        {
            if (owner.allyCardDetail.IsHighlander())
            {
                behavior.ApplyDiceStatBonus(new DiceStatBonus
                {
                    power = 2
                });
            }
        }
    }

    // Replicant: [的中] 「次の幕にランダムなバフを1得る」を9回行う
    public class DiceCardAbility_AtB_Onett_ReplicantNext : DiceCardAbilityBase
    {
        public static string Desc = "[的中] 「次の幕にランダムなバフを1得る」を9回行う";

        // 元のダイス効果と同じバフの表
        static readonly KeywordBuf[] bufs =
        {
            KeywordBuf.Strength, KeywordBuf.Quickness, KeywordBuf.Endurance, KeywordBuf.Protection, KeywordBuf.BreakProtection,
            KeywordBuf.DefensePowerUp, KeywordBuf.SlashPowerUp, KeywordBuf.PenetratePowerUp, KeywordBuf.HitPowerUp, KeywordBuf.DmgUp
        };

        public override void OnSucceedAttack(BattleUnitModel target)
        {
            for (int i = 0; i < 9; i++)
            {
                owner.bufListDetail.AddKeywordBufByCard(RandomUtil.SelectOne(bufs), 1, owner);
            }
        }
    }

    // 白の乱舞: ダイスは攻撃ダイスになった。最大値+1(軌跡10ごと)と束縛は元のまま、忍耐は「軌跡/5」までだけ威力に乗る
    public class DiceCardSelfAbility_AtB_SyaronEgoUseDice : DiceCardSelfAbilityBase
    {
        public static string Desc = "軌跡の値10ごとに、このページの全ダイスの最大値+1。このページの全ダイスの威力が自分の忍耐の値だけ増加(最大で軌跡の値/5)。攻撃的中時、次の幕に束縛1 を付与";

        public override string[] Keywords => new string[] { "AreaCard_Keyword", "AreaDiceAEach_Keyword", "Endurance_Keyword", "Binding_Keyword" };

        public override void OnUseCard()
        {
            int locus = TonkitiChange.LocusStack(owner);
            int endurance = owner.IsImmune(KeywordBuf.Endurance) ? 0 : owner.bufListDetail.GetKewordBufStack(KeywordBuf.Endurance);
            int power = Math.Min(endurance, locus / 5);
            if (card != null)
            {
                card.ApplyDiceStatBonus(DiceMatch.AllDice, new DiceStatBonus
                {
                    max = locus / 10,
                    power = Math.Max(0, power)
                });
            }
        }

        public override void OnSucceedAreaAttack(BattleUnitModel target)
        {
            if (target != null)
            {
                target.bufListDetail.AddKeywordBufByCard(KeywordBuf.Binding, 1, owner);
            }
        }
    }
}
