using HarmonyLib;
using LOR_DiceSystem;
using LOR_XML;
using Mod;
using System;
using System.Collections.Generic;

namespace AlltheBookLib
{
    // modごとの改変で使う道具。1つの変更が失敗しても他の変更は続けて、失敗はまとめてMod画面のエラーに出す
    // 変更前の値も渡して、元modが更新されて値が変わっていたら変更せずに知らせる(元modの調整を勝手に上書きしないため)
    public class AtBChanger
    {
        public readonly string modName;
        public readonly string pid;
        private readonly List<string> errors = new List<string>();

        public AtBChanger(string modName, string pid)
        {
            this.modName = modName;
            this.pid = pid;
        }

        public LorId Id(int id)
        {
            return new LorId(pid, id);
        }

        // 1つの変更をtry/catchで包む
        public void Do(string label, Action change)
        {
            try
            {
                change();
            }
            catch (Exception e)
            {
                errors.Add(label + ": " + e.Message);
            }
        }

        public void Finish()
        {
            if (errors.Count > 0)
            {
                Singleton<ModContentManager>.Instance.AddErrorLog("[" + AlltheBookLibInitializer.packageId + "] " + modName + "の改変で" + errors.Count + "件失敗(他の変更は適用済み):\n" + string.Join("\n", errors.ToArray()));
            }
        }

        public static void Expect(bool ok, string what)
        {
            if (!ok)
            {
                throw new Exception("元modの値が想定と違うので変更しなかった(" + what + ")");
            }
        }

        // ---------- 取得 ----------
        public BookXmlInfo Book(int id)
        {
            BookXmlInfo book = Singleton<BookXmlList>.Instance.GetData(Id(id));
            if (book == null || book.isError)
            {
                throw new Exception("核心ページ" + id + "が無い");
            }
            return book;
        }

        public DiceCardXmlInfo Card(int id)
        {
            DiceCardXmlInfo card = ItemXmlDataList.instance.GetCardItem(Id(id), true);
            if (card == null)
            {
                throw new Exception("バトルページ" + id + "が無い");
            }
            return card;
        }

        public PassiveXmlInfo Passive(int id)
        {
            return PassiveOf(Id(id));
        }

        public static PassiveXmlInfo PassiveOf(LorId id)
        {
            PassiveXmlInfo passive = Singleton<PassiveXmlList>.Instance.GetData(id);
            if (passive == null || passive.isError)
            {
                throw new Exception("パッシブ" + id.packageId + ":" + id.id + "が無い");
            }
            return passive;
        }

        // ---------- パッシブ ----------
        public void PassiveCost(int id, int oldCost, int newCost)
        {
            Do("パッシブ" + id + "のコスト", () =>
            {
                PassiveXmlInfo p = Passive(id);
                Expect(p.cost == oldCost, "コストが" + p.cost);
                p.cost = newCost;
            });
        }

        // パッシブの差し替え(速度パッシブの変更もこれ)。IDで探す
        public void ReplacePassive(int bookId, LorId from, LorId to)
        {
            Do("核心ページ" + bookId + "のパッシブ" + from.id + "→" + to.id, () =>
            {
                AlltheBookLibInitializer.ReplacePassive(Book(bookId), from, to);
            });
        }

        public void RemovePassive(int bookId, LorId passive)
        {
            Do("核心ページ" + bookId + "のパッシブ" + passive.id + "削除", () =>
            {
                BookXmlInfo book = Book(bookId);
                int index = book.EquipEffect.PassiveList.FindIndex(id => id == passive);
                Expect(index >= 0, "パッシブ" + passive.id + "が無い");
                book.EquipEffect.PassiveList.RemoveAt(index);
            });
        }

        // 全ての核心ページ(敵のも含む)で、あるパッシブを別のパッシブに差し替える。見つからなければ失敗扱い
        public void ReplacePassiveEverywhere(LorId from, LorId to)
        {
            Do("パッシブ" + from.id + "→" + to.packageId + ":" + to.id + "(全核心ページ)", () =>
            {
                int count = 0;
                foreach (BookXmlInfo book in Singleton<BookXmlList>.Instance.GetList())
                {
                    List<LorId> list = book.EquipEffect.PassiveList;
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i] == from)
                        {
                            list[i] = to;
                            count++;
                        }
                    }
                }
                Expect(count > 0, "このパッシブを持つ核心ページが無い");
            });
        }

        // 自分のPassiveList.xmlに用意したパッシブに、元パッシブのコスト・レア度などを写す(説明文と名前は自分の物を使う)
        public static void CopyPassiveInfo(PassiveXmlInfo from, PassiveXmlInfo to)
        {
            to.cost = from.cost;
            to.rare = from.rare;
            to.InnerTypeId = from.InnerTypeId;
            to.CanGivePassive = from.CanGivePassive;
            to.CanReceivePassive = from.CanReceivePassive;
            to.isNegative = from.isNegative;
            to.isHide = from.isHide;
        }

        // ---------- 核心ページ ----------
        // 光は「初期光」と「最大光」の両方を変える
        public void Light(int bookId, int oldLight, int newLight)
        {
            Do("核心ページ" + bookId + "の光", () =>
            {
                BookEquipEffect e = Book(bookId).EquipEffect;
                Expect(e.StartPlayPoint == oldLight && e.MaxPlayPoint == oldLight, "光が" + e.StartPlayPoint + "/" + e.MaxPlayPoint);
                e.StartPlayPoint = newLight;
                e.MaxPlayPoint = newLight;
            });
        }

        public void HpBreak(int bookId, int oldHp, int oldBreak, int newHp, int newBreak)
        {
            Do("核心ページ" + bookId + "の体力/混乱抵抗値", () =>
            {
                BookEquipEffect e = Book(bookId).EquipEffect;
                Expect(e.Hp == oldHp && e.Break == oldBreak, "体力" + e.Hp + "/混乱" + e.Break);
                e.Hp = newHp;
                e.Break = newBreak;
            });
        }

        public void Break(int bookId, int oldBreak, int newBreak)
        {
            Do("核心ページ" + bookId + "の混乱抵抗値", () =>
            {
                BookEquipEffect e = Book(bookId).EquipEffect;
                Expect(e.Break == oldBreak, "混乱" + e.Break);
                e.Break = newBreak;
            });
        }

        public void SpeedRange(int bookId, int oldMin, int oldMax, int newMin, int newMax)
        {
            Do("核心ページ" + bookId + "の速度", () =>
            {
                BookEquipEffect e = Book(bookId).EquipEffect;
                Expect(e.SpeedMin == oldMin && e.Speed == oldMax, "速度" + e.SpeedMin + "-" + e.Speed);
                e.SpeedMin = newMin;
                e.Speed = newMax;
            });
        }

        public void StartDraw(int bookId, int oldDraw, int newDraw)
        {
            Do("核心ページ" + bookId + "の舞台開始時ドロー", () =>
            {
                BookEquipEffect e = Book(bookId).EquipEffect;
                Expect(e.AddedStartDraw == oldDraw, "ドロー" + e.AddedStartDraw);
                e.AddedStartDraw = newDraw;
            });
        }

        // ---------- バトルページ ----------
        public void CardCost(int cardId, int oldCost, int newCost)
        {
            Do("ページ" + cardId + "のコスト", () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                Expect(c.Spec.Cost == oldCost, "コストが" + c.Spec.Cost);
                c.Spec.Cost = newCost;
            });
        }

        // index は0から(1ダイス目=0)。最大値はDice
        public void Dice(int cardId, int index, int oldMin, int oldMax, int newMin, int newMax)
        {
            Do("ページ" + cardId + "の" + (index + 1) + "ダイス目", () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                Expect(index < c.DiceBehaviourList.Count, "ダイスが" + c.DiceBehaviourList.Count + "個");
                DiceBehaviour d = c.DiceBehaviourList[index];
                Expect(d.Min == oldMin && d.Dice == oldMax, (index + 1) + "ダイス目が" + d.Min + "-" + d.Dice);
                d.Min = newMin;
                d.Dice = newMax;
            });
        }

        // ダイスの種類(斬撃・貫通・打撃・防御・回避)を変える
        public void DiceDetail(int cardId, int index, BehaviourDetail oldDetail, BehaviourDetail newDetail)
        {
            Do("ページ" + cardId + "の" + (index + 1) + "ダイス目の種類", () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                Expect(index < c.DiceBehaviourList.Count, "ダイスが" + c.DiceBehaviourList.Count + "個");
                DiceBehaviour d = c.DiceBehaviourList[index];
                Expect(d.Detail == oldDetail, (index + 1) + "ダイス目が" + d.Detail);
                d.Detail = newDetail;
            });
        }

        // ダイスの削除。ずれないように大きい番号から消す。数を確認してから消す
        public void RemoveDice(int cardId, int oldCount, params int[] indexes)
        {
            Do("ページ" + cardId + "のダイス削除", () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                Expect(c.DiceBehaviourList.Count == oldCount, "ダイスが" + c.DiceBehaviourList.Count + "個");
                List<int> sorted = new List<int>(indexes);
                sorted.Sort();
                sorted.Reverse();
                foreach (int i in sorted)
                {
                    c.DiceBehaviourList.RemoveAt(i);
                }
            });
        }

        // ダイスの効果を変える。newScriptが""なら効果を消す(説明文も消える)
        public void DiceScript(int cardId, int index, string oldScript, string newScript)
        {
            Do("ページ" + cardId + "の" + (index + 1) + "ダイス目の効果", () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                Expect(index < c.DiceBehaviourList.Count, "ダイスが" + c.DiceBehaviourList.Count + "個");
                DiceBehaviour d = c.DiceBehaviourList[index];
                Expect((d.Script ?? "") == oldScript, "効果が" + d.Script);
                d.Script = newScript;
                d.Desc = "";
            });
        }

        public void CardScript(int cardId, string oldScript, string newScript)
        {
            Do("ページ" + cardId + "の効果", () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                Expect((c.Script ?? "") == oldScript, "効果が" + c.Script);
                c.Script = newScript;
            });
        }

        // ダイスの追加。copyFromのダイスの見た目(モーション・エフェクト)を写して、種類と値と効果を変えて最後に足す
        public void AddDice(int cardId, int oldCount, int copyFrom, BehaviourType type, BehaviourDetail detail, int min, int max, string script = "")
        {
            Do("ページ" + cardId + "のダイス追加", () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                Expect(c.DiceBehaviourList.Count == oldCount, "ダイスが" + c.DiceBehaviourList.Count + "個");
                DiceBehaviour d = c.DiceBehaviourList[copyFrom].Copy();
                d.Type = type;
                d.Detail = detail;
                d.Min = min;
                d.Dice = max;
                d.Script = script;
                d.Desc = "";
                c.DiceBehaviourList.Add(d);
            });
        }

        // 使い捨てなどのオプションを付ける
        public void AddOption(int cardId, CardOption option)
        {
            Do("ページ" + cardId + "のオプション" + option, () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                Expect(!c.optionList.Contains(option), "既に" + option);
                c.optionList.Add(option);
            });
        }

        // 重複不可(デッキに1枚まで)
        public void LimitOne(int cardId)
        {
            Do("ページ" + cardId + "の重複不可", () =>
            {
                Card(cardId);
                AtBPatches.limitOneCards.Add(Id(cardId));
            });
        }

        // 専用ページ化
        public void OnlyPage(int cardId, string keyword, params int[] bookIds)
        {
            Do("ページ" + cardId + "の専用ページ化", () =>
            {
                DiceCardXmlInfo c = Card(cardId);
                foreach (int bookId in bookIds)
                {
                    Book(bookId);
                    AlltheBookLibInitializer.AddOnlyCard(Id(bookId), Id(cardId));
                }
                if (!c.optionList.Contains(CardOption.OnlyPage))
                {
                    c.optionList.Add(CardOption.OnlyPage);
                }
                if (!string.IsNullOrEmpty(keyword) && !c.Keywords.Contains(keyword))
                {
                    c.Keywords.Add(keyword);
                }
            });
        }

        // ---------- 耐性 ----------
        // kind: "S"斬撃 "P"貫通 "H"打撃 / "SB""PB""HB"は混乱耐性。 Normal普通 Endure抵抗 Resist耐性
        public void Resist(int bookId, string kind, AtkResist oldResist, AtkResist newResist)
        {
            Do("核心ページ" + bookId + "の耐性" + kind, () =>
            {
                BookEquipEffect e = Book(bookId).EquipEffect;
                AtkResist cur;
                switch (kind)
                {
                    case "S": cur = e.SResist; break;
                    case "P": cur = e.PResist; break;
                    case "H": cur = e.HResist; break;
                    case "SB": cur = e.SBResist; break;
                    case "PB": cur = e.PBResist; break;
                    case "HB": cur = e.HBResist; break;
                    default: throw new Exception("耐性の種類が不明: " + kind);
                }
                Expect(cur == oldResist, kind + "が" + cur);
                switch (kind)
                {
                    case "S": e.SResist = newResist; break;
                    case "P": e.PResist = newResist; break;
                    case "H": e.HResist = newResist; break;
                    case "SB": e.SBResist = newResist; break;
                    case "PB": e.PBResist = newResist; break;
                    case "HB": e.HBResist = newResist; break;
                }
            });
        }

        // ---------- 説明文・継承 ----------
        // パッシブの説明文の一部を置き換える(modのパッシブはPassiveList.xmlの説明文がそのまま使われる)
        public void PassiveDesc(int id, string oldPart, string newPart)
        {
            Do("パッシブ" + id + "の説明文", () =>
            {
                PassiveXmlInfo p = Passive(id);
                string desc = (p.desc ?? "").Replace("\r\n", "\n");
                Expect(desc.Contains(oldPart), "説明文に「" + oldPart + "」が無い");
                p.desc = desc.Replace(oldPart, newPart);
                // BaseModがあると表示は言語ファイル(PassiveDescXmlList)から取られるので、そちらにも同じ置き換えを掛ける
                AtBPatches.AddPassiveDescEdit(Id(id), oldPart, newPart);
            });
        }

        // 継承不可
        public void NoInherit(int id)
        {
            Do("パッシブ" + id + "の継承不可", () =>
            {
                Passive(id).CanGivePassive = false;
            });
        }

        // ページ効果の説明文の一部を置き換える。scriptはページの効果のスクリプト名
        public void AbilityDesc(string script, string oldPart, string newPart)
        {
            Do("効果" + script + "の説明文", () =>
            {
                List<string> cur = Singleton<BattleCardAbilityDescXmlList>.Instance.GetAbilityDesc(script);
                string desc = string.Join("\n", cur.ToArray()).Replace("\r\n", "\n");
                Expect(desc.Contains(oldPart), "説明文に「" + oldPart + "」が無い");
                AtBPatches.abilityDescOverride[script] = desc.Replace(oldPart, newPart);
            });
        }

        // キーワード・バフの説明文(EffectTexts)の一部を置き換える。
        // 説明文は言語の切り替えなどで読み直されることがあるので、表示する時に毎回置き換える
        public void EffectDesc(string id, string oldPart, string newPart)
        {
            Do("キーワード" + id + "の説明文", () =>
            {
                // 説明文がまだ読み込まれていない時は確認できないので、登録だけする(表示時に含まれていれば置き換わる)
                string desc = null;
                try
                {
                    desc = Singleton<BattleEffectTextsXmlList>.Instance.GetEffectTextDesc(id);
                }
                catch (Exception)
                {
                }
                if (!string.IsNullOrEmpty(desc))
                {
                    desc = desc.Replace("\r\n", "\n");
                    Expect(desc.Contains(oldPart), "説明文に「" + oldPart + "」が無い");
                }
                if (!AtBPatches.effectDescEdits.TryGetValue(id, out List<string[]> edits))
                {
                    edits = new List<string[]>();
                    AtBPatches.effectDescEdits[id] = edits;
                }
                edits.Add(new string[] { oldPart, newPart });
            });
        }

        // ---------- 接待 ----------
        // 招待状の候補から外す。接待のデータ自体は残す(既に持っている本などが壊れないように)
        public void RemoveStages(params int[] stageIds)
        {
            Do("接待" + string.Join(",", Array.ConvertAll(stageIds, x => x.ToString())) + "の削除", () =>
            {
                HashSet<LorId> targets = new HashSet<LorId>();
                foreach (int id in stageIds)
                {
                    targets.Add(Id(id));
                }
                StageClassInfoList stages = Singleton<StageClassInfoList>.Instance;
                int removed = 0;
                List<StageClassInfo> recipe = Traverse.Create(stages).Field("_workshopRecipeList").GetValue<List<StageClassInfo>>();
                if (recipe != null)
                {
                    removed += recipe.RemoveAll(s => targets.Contains(s.id));
                }
                Dictionary<int, List<StageClassInfo>> valueDict = Traverse.Create(stages).Field("_workshopValueDict").GetValue<Dictionary<int, List<StageClassInfo>>>();
                if (valueDict != null)
                {
                    foreach (List<StageClassInfo> list in valueDict.Values)
                    {
                        removed += list.RemoveAll(s => targets.Contains(s.id));
                    }
                }
                Expect(removed > 0, "招待状の候補に見つからない");
            });
        }
    }

    // 戦闘中の共通処理
    public static class AtBBattle
    {
        // 生存している味方からランダムにcount人
        public static List<BattleUnitModel> RandomAllies(Faction faction, int count, BattleUnitModel exclude = null)
        {
            List<BattleUnitModel> candidates = BattleObjectManager.instance.GetAliveList(faction);
            if (exclude != null)
            {
                candidates.Remove(exclude);
            }
            List<BattleUnitModel> result = new List<BattleUnitModel>();
            while (candidates.Count > 0 && result.Count < count)
            {
                BattleUnitModel unit = RandomUtil.SelectOne(candidates);
                candidates.Remove(unit);
                result.Add(unit);
            }
            return result;
        }

        public static int PositiveBufCount(BattleUnitModel unit)
        {
            return unit.bufListDetail.GetActivatedBufList().FindAll(x => x.positiveType == BufPositiveType.Positive && !x.IsDestroyed() && !x.Hide).Count;
        }

        public static int WarpChargeStack(BattleUnitModel unit)
        {
            BattleUnitBuf buf = unit.bufListDetail.GetActivatedBuf(KeywordBuf.WarpCharge);
            return buf == null ? 0 : buf.stack;
        }

        // エモーションコインのUI表示(UnityEngineを参照しないようにリフレクションで呼ぶ)
        public static void ShowEmotionCoin(BattleUnitModel unit, EmotionCoinType type, int count)
        {
            try
            {
                Type singleton = AccessTools.TypeByName("SingletonBehavior`1").MakeGenericType(AccessTools.TypeByName("BattleManagerUI"));
                object ui = AccessTools.Property(singleton, "Instance").GetValue(null, null);
                object coinUI = Traverse.Create(ui).Field("ui_battleEmotionCoinUI").GetValue();
                AccessTools.Method(coinUI.GetType(), "OnAcquireCoin").Invoke(coinUI, new object[] { unit, type, count });
            }
            catch
            {
                // 表示だけなので失敗しても無視
            }
        }
    }

    // デッキに入れた時に自動で手札に来る(元modの「自動抽出」と同じ)。元modの仕組みは使えないので自前で用意
    public interface IAtBWaveStartInDeck
    {
        // デッキにあるカードの能力は、まだ使われていないので card が空。カード本体は self で渡す
        void OnWaveStart_inDeck(BattleUnitModel unit, BattleDiceCardModel self);
    }

    public static class AtBPatches
    {
        public static HashSet<LorId> limitOneCards = new HashSet<LorId>();
        // ページ効果の説明文の差し替え(キーは効果のスクリプト名)
        public static Dictionary<string, string> abilityDescOverride = new Dictionary<string, string>();

        // キーワード・バフの説明文の置き換え(キーはEffectTextsのID、値は{元, 新}の並び)
        public static Dictionary<string, List<string[]>> effectDescEdits = new Dictionary<string, List<string[]>>();
        // こちらで足すキーワード説明(専用ページの説明など)
        public static Dictionary<string, BattleEffectText> effectTextAdd = new Dictionary<string, BattleEffectText>();

        public static void AddEffectText(string id, string name, string desc)
        {
            effectTextAdd[id] = new BattleEffectText { ID = id, Name = name, Desc = desc };
        }

        public static string EditEffectDesc(string id, string desc)
        {
            if (id == null || desc == null || !effectDescEdits.TryGetValue(id, out List<string[]> edits))
            {
                return desc;
            }
            return ApplyEdits(edits, desc);
        }

        // {元, 新}の置き換えを順に掛ける。新しい文に元の文が含まれる置き換えは、2回掛からないようにする
        public static string ApplyEdits(List<string[]> edits, string desc)
        {
            foreach (string[] e in edits)
            {
                if (e[1].Contains(e[0]) && desc.Contains(e[1]))
                {
                    continue;
                }
                if (desc.Contains(e[0]))
                {
                    desc = desc.Replace(e[0], e[1]);
                }
            }
            return desc;
        }

        // パッシブの説明文の置き換え(キーはパッシブのID、値は{元, 新}の並び)
        public static Dictionary<LorId, List<string[]>> passiveDescEdits = new Dictionary<LorId, List<string[]>>();
        private static readonly HashSet<string> warnedPassiveDesc = new HashSet<string>();

        public static void AddPassiveDescEdit(LorId id, string oldPart, string newPart)
        {
            if (!passiveDescEdits.TryGetValue(id, out List<string[]> edits))
            {
                edits = new List<string[]>();
                passiveDescEdits[id] = edits;
            }
            edits.Add(new string[] { oldPart, newPart });
        }

        // Player.logに警告を出す(UnityEngineを参照していないのでリフレクションで呼ぶ)
        public static void LogWarning(string msg)
        {
            try
            {
                Type.GetType("UnityEngine.Debug, UnityEngine.CoreModule")?.GetMethod("LogWarning", new Type[] { typeof(object) })?.Invoke(null, new object[] { msg });
            }
            catch
            {
            }
        }

        public static string EditPassiveDesc(LorId id, string desc)
        {
            if (id == null || string.IsNullOrEmpty(desc) || !passiveDescEdits.TryGetValue(id, out List<string[]> edits))
            {
                return desc;
            }
            desc = desc.Replace("\r\n", "\n");
            foreach (string[] e in edits)
            {
                // 言語ファイルの文がPassiveList.xmlと違って置き換えられないときは、ログに1回だけ出す
                if (!desc.Contains(e[0]) && !desc.Contains(e[1]) && warnedPassiveDesc.Add(id + e[0]))
                {
                    LogWarning("[AlltheBookLib] パッシブ" + id + "の言語ファイルの説明文に「" + e[0] + "」が無い");
                }
            }
            return ApplyEdits(edits, desc);
        }

        // 足したキーワードが無ければ辞書に入れ、置き換え対象の説明文は辞書の中身を直す
        public static void FixEffectText(string id, Dictionary<string, BattleEffectText> dict)
        {
            if (id == null || dict == null)
            {
                return;
            }
            if (effectTextAdd.TryGetValue(id, out BattleEffectText add) && !dict.ContainsKey(id))
            {
                dict[id] = add;
            }
            if (effectDescEdits.ContainsKey(id) && dict.TryGetValue(id, out BattleEffectText text) && text != null && text.Desc != null)
            {
                string edited = EditEffectDesc(id, text.Desc);
                if (edited != text.Desc)
                {
                    text.Desc = edited;
                }
            }
        }

        // 指定した名前のバフ(他modのバフも)が付いているか
        public static bool HasBufNamed(BattleUnitModel unit, string typeName)
        {
            if (unit == null)
            {
                return false;
            }
            return unit.bufListDetail.GetActivatedBufList().Exists(x => x.GetType().Name == typeName && x.stack > 0 && !x.IsDestroyed());
        }
    }

    // パッシブの説明文: BaseModはmodのパッシブの説明もここから取るので、ここで置き換える
    [HarmonyPatch(typeof(PassiveDescXmlList), "GetDesc", new Type[] { typeof(LorId) })]
    public class PassiveDescXmlList_GetDesc
    {
        public static void Postfix(LorId id, ref string __result)
        {
            __result = AtBPatches.EditPassiveDesc(id, __result);
        }
    }

    [HarmonyPatch(typeof(BattleCardAbilityDescXmlList), "GetAbilityDesc", new Type[] { typeof(string) })]
    public class BattleCardAbilityDescXmlList_GetAbilityDesc
    {
        public static void Postfix(string id, ref List<string> __result)
        {
            if (id != null && AtBPatches.abilityDescOverride.TryGetValue(id, out string text))
            {
                __result = new List<string> { text };
            }
        }
    }

    // キーワード・バフの説明文: 足したキーワードの登録と、説明文の置き換え
    [HarmonyPatch(typeof(BattleEffectTextsXmlList), "GetEffectText", new Type[] { typeof(string) })]
    public class BattleEffectTextsXmlList_GetEffectText
    {
        public static void Prefix(string id, Dictionary<string, BattleEffectText> ____dictionary)
        {
            AtBPatches.FixEffectText(id, ____dictionary);
        }

        public static void Postfix(string id, BattleEffectText __result)
        {
            if (__result != null && __result.Desc != null && AtBPatches.effectDescEdits.ContainsKey(id ?? ""))
            {
                __result.Desc = AtBPatches.EditEffectDesc(id, __result.Desc);
            }
        }
    }

    [HarmonyPatch(typeof(BattleEffectTextsXmlList), "GetEffectTextName", new Type[] { typeof(string) })]
    public class BattleEffectTextsXmlList_GetEffectTextName
    {
        public static void Prefix(string id, Dictionary<string, BattleEffectText> ____dictionary)
        {
            AtBPatches.FixEffectText(id, ____dictionary);
        }
    }

    [HarmonyPatch(typeof(BattleEffectTextsXmlList), "GetEffectTextDesc", new Type[] { typeof(string), typeof(int) })]
    public class BattleEffectTextsXmlList_GetEffectTextDesc_Stack
    {
        public static void Prefix(string id, Dictionary<string, BattleEffectText> ____dictionary)
        {
            AtBPatches.FixEffectText(id, ____dictionary);
        }

        public static void Postfix(string id, ref string __result)
        {
            __result = AtBPatches.EditEffectDesc(id, __result);
        }
    }

    [HarmonyPatch(typeof(BattleEffectTextsXmlList), "GetEffectTextDesc", new Type[] { typeof(string), typeof(object[]) })]
    public class BattleEffectTextsXmlList_GetEffectTextDesc_Args
    {
        public static void Prefix(string id, Dictionary<string, BattleEffectText> ____dictionary)
        {
            AtBPatches.FixEffectText(id, ____dictionary);
        }

        public static void Postfix(string id, ref string __result)
        {
            __result = AtBPatches.EditEffectDesc(id, __result);
        }
    }

    [HarmonyPatch(typeof(BattleEffectTextsXmlList), "GetEffectTextDesc", new Type[] { typeof(string) })]
    public class BattleEffectTextsXmlList_GetEffectTextDesc
    {
        public static void Prefix(string id, Dictionary<string, BattleEffectText> ____dictionary)
        {
            AtBPatches.FixEffectText(id, ____dictionary);
        }

        public static void Postfix(string id, ref string __result)
        {
            __result = AtBPatches.EditEffectDesc(id, __result);
        }
    }

    [HarmonyPatch(typeof(DiceCardXmlInfo), "get_Limit")]
    public class DiceCardXmlInfo_get_Limit
    {
        public static void Postfix(DiceCardXmlInfo __instance, ref int __result)
        {
            if (__result > 1 && AtBPatches.limitOneCards.Contains(__instance.id))
            {
                __result = 1;
            }
        }
    }

    [HarmonyPatch(typeof(DiceCardItemModel), "GetLimit")]
    public class DiceCardItemModel_GetLimit
    {
        public static void Postfix(DiceCardItemModel __instance, ref int __result)
        {
            if (__result > 1 && __instance.ClassInfo != null && AtBPatches.limitOneCards.Contains(__instance.ClassInfo.id))
            {
                __result = 1;
            }
        }
    }

    [HarmonyPatch(typeof(BattleUnitModel), "OnWaveStart")]
    public class BattleUnitModel_OnWaveStart
    {
        // _script は非公開なので直接読むと実行時にエラーになる(戦闘が始まらなくなる)。リフレクションで読む
        private static readonly System.Reflection.FieldInfo scriptField = AccessTools.Field(typeof(BattleDiceCardModel), "_script");

        public static void Prefix(BattleUnitModel __instance)
        {
            List<BattleDiceCardModel> deck;
            try
            {
                deck = __instance.allyCardDetail.GetAllDeck();
            }
            catch (Exception)
            {
                return;
            }
            foreach (BattleDiceCardModel card in deck)
            {
                try
                {
                    if (scriptField?.GetValue(card) is IAtBWaveStartInDeck auto)
                    {
                        auto.OnWaveStart_inDeck(__instance, card);
                    }
                }
                catch (Exception)
                {
                }
            }
        }
    }
}
