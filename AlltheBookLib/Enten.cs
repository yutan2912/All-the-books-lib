using HarmonyLib;
using LOR_DiceSystem;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace AlltheBookLib
{
    // 「炎天事務所」(ScorchingSunOffice) の調整
    public static class EntenChange
    {
        public const string pid = "ScorchingSunOffice";

        static readonly LorId speed = new LorId(10001);   // 速度
        static readonly LorId speed3 = new LorId(10008);  // 速度3

        // 元modのクラス名(元modのdllは参照せず、名前で探す)
        const string outer = "ScorchingSunOffice.ScorchingSanOffice+";
        const string blazeSeverance = "BattleUnitBuf_Appleseed_BlazeSeverance"; // 「絶」状態

        public static void Apply()
        {
            AtBChanger c = new AtBChanger("炎天事務所", pid);

            // ===== 炎陽工房 =====
            // 吸熱能動機関: 火傷消費を消す。元modのコードは実際には火傷を消費していなかったので説明文だけ直す
            c.PassiveDesc(11, "火傷3を消費して", "");
            c.Dice(9, 0, 3, 7, 3, 8);   // 加熱開始: 守備 3-7 → 3-8
            // 熱転防御: 「火傷4を消費して」→「火傷が4以上なら」。これも元のコードは消費していなかったので説明文だけ
            c.AbilityDesc("Appleseed_Burn4usepw2up", "火傷4を消費して", "自身の火傷が4以上なら");

            // ===== 炎天事務所 =====
            c.Dice(1, 0, 3, 8, 3, 6);   // 熱気の盾
            c.Dice(1, 1, 4, 6, 3, 5);
            c.Dice(2, 0, 4, 8, 3, 7);   // 自然発火 1ダイス目
            c.Dice(3, 0, 4, 8, 3, 6);   // 炎の揺らめき(ノートの「炎の回避」) 回避
            c.Dice(5, 1, 4, 7, 3, 6);   // バックドラフト 2ダイス目
            // イグニッション・烈火攻勢: カーディナのページの専用ページに(どちらもカーディナの本からだけ出るページ)
            c.OnlyPage(6, "", 10000001);
            c.OnlyPage(8, "", 10000001);
            // 龍/絶関連のパッシブを継承不可: 龍火/炎絶, 猛火/熱壁, 炎陣形成, 炎心無退, 炎天煉園, 速度-Braze
            foreach (int passive in new int[] { 12, 13, 14, 15, 16, 18 })
            {
                c.NoInherit(passive);
            }

            // ===== 核心ページ =====
            c.ReplacePassive(10000005, speed3, speed);           // モブ(炎天事務所本部): 速度3 → 速度。光は元から4
            c.Resist(10000006, "HB", AtkResist.Endure, AtkResist.Normal);   // ピュリファ: 打撃混乱 抵抗 → 普通
            c.SpeedRange(10000007, 4, 6, 3, 6);                  // ベジャ: 速度 4-6 → 3-6
            c.Resist(10000007, "SB", AtkResist.Endure, AtkResist.Normal);   // ベジャ: 斬撃混乱 抵抗 → 普通
            c.ReplacePassive(10000008, c.Id(18), speed3);        // エンジツ: 速度-Braze → 速度3
            c.SpeedRange(10000008, 3, 7, 2, 7);                  // エンジツ: 速度 3-7 → 2-7
            c.Resist(10000008, "H", AtkResist.Resist, AtkResist.Endure);    // エンジツ: 打撃 耐性 → 抵抗

            // ===== 炎天煉園(司書用 16) =====
            c.PassiveDesc(16, "熱量40を付与", "熱量20を付与");
            c.PassiveDesc(16, "・幕の終了時全ての味方の体力と混乱抵抗値を最大値の3%(最大10)回復する\n", "");
            c.Do("炎天煉園の熱量配布を20に", () =>
            {
                new Harmony("AlltheBookLib.Enten.GardenHeat").Patch(Method("PassiveAbility_Appleseed_BlazingGarden", "OnWaveStart"),
                    transpiler: new HarmonyMethod(typeof(EntenChange), nameof(Heat40To20)));
            });
            c.Do("炎天煉園のリジェネ剥奪", () =>
            {
                new Harmony("AlltheBookLib.Enten.GardenRegen").Patch(Method("PassiveAbility_Appleseed_BlazingGarden", "OnRoundEnd"),
                    prefix: new HarmonyMethod(typeof(EntenChange), nameof(SkipOriginal)));
            });

            // ===== 火中突破・交戦開始・継熱・炎斬-地 =====
            c.Dice(14, 0, 2, 6, 2, 5);  // 火中突破: 回避 2-6 → 2-5
            c.DiceScript(14, 0, "Appleseed_Heat4pow1up", "");   // 上2つのダイス効果を剥奪
            c.DiceScript(14, 1, "Appleseed_Heat6pow1up", "");
            c.Dice(16, 0, 4, 8, 3, 7);  // 交戦開始
            c.Dice(16, 1, 3, 7, 2, 7);
            c.Dice(16, 2, 3, 6, 3, 5);
            c.Dice(17, 1, 4, 7, 4, 6);  // 継熱 2ダイス目
            c.Dice(21, 0, 5, 8, 4, 7);  // 炎斬-地 上2ダイス
            c.Dice(21, 1, 4, 8, 3, 7);

            // ===== 八気 =====
            // 保護2の付与を「絶」状態の時だけに。忍耐獲得(1ダイス目の効果)は消す
            c.DiceScript(19, 0, "endurance1pw", "");
            c.AbilityDesc("Appleseed_DragonSeveranceResource", "[戦闘開始]全ての味方に保護2を付与", "[戦闘開始][絶]全ての味方に保護2を付与");
            c.Do("八気の保護を絶の効果に", () =>
            {
                new Harmony("AlltheBookLib.Enten.Hakki").Patch(Method("DiceCardSelfAbility_Appleseed_DragonSeveranceResource", "OnStartBattle"),
                    prefix: new HarmonyMethod(typeof(EntenChange), nameof(HakkiOnlyBlaze)));
            });

            c.Finish();
        }

        static System.Reflection.MethodInfo Method(string className, string methodName)
        {
            Type type = AccessTools.TypeByName(outer + className);
            if (type == null)
            {
                throw new Exception("元modのクラス" + className + "が見つからない");
            }
            System.Reflection.MethodInfo method = AccessTools.DeclaredMethod(type, methodName);
            if (method == null)
            {
                throw new Exception(className + "." + methodName + "が見つからない");
            }
            return method;
        }

        // 元の処理を丸ごと飛ばす
        public static bool SkipOriginal()
        {
            return false;
        }

        // 熱量40の付与を20に。40が1か所だけなのを確認してから書き換える
        public static IEnumerable<CodeInstruction> Heat40To20(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            int found = 0;
            foreach (CodeInstruction ci in list)
            {
                if (ci.LoadsConstant(40))
                {
                    found++;
                }
            }
            if (found != 1)
            {
                throw new Exception("熱量40の場所が" + found + "か所(元modが変わった?)");
            }
            foreach (CodeInstruction ci in list)
            {
                if (ci.LoadsConstant(40))
                {
                    ci.opcode = OpCodes.Ldc_I4_S;
                    ci.operand = (sbyte)20;
                }
            }
            return list;
        }

        // 八気の[戦闘開始]の保護2は「絶」状態の時だけ
        public static bool HakkiOnlyBlaze(DiceCardSelfAbilityBase __instance)
        {
            if (__instance == null || __instance.owner == null)
            {
                return true;
            }
            return AtBPatches.HasBufNamed(__instance.owner, blazeSeverance);
        }
    }
}
