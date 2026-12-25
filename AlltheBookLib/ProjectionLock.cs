using HarmonyLib;
using Mod;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace AlltheBookLib
{
    // 隠れた星の射影戦闘の報酬ページは、AtBが調整している全modの本を全部手に入れるまで装着・帰属できない
    // ・「手に入れた本」はAtB独自の記録(一度でも持っていればOK。燃やしても消えない)
    // ・必要な本 = 招待できる接待に出てくる敵が落とす本(確率0や、AtBが消した接待の本は除く)
    // ・何か失敗した時はロックしない(装着できる側に倒す)
    public static class ProjectionLock
    {
        // 報酬の核心ページ(巡行した神託代行者/微かな天を仰ぐ星/銃声、葡萄の香り x2)
        static readonly int[] lockedPages = { 10000020, 10000021, 10000031, 10000032 };
        const string lockedPid = "UdjatLyra";
        const string message = "不完全なページ\n実体化させるには光が足りないようだ…";

        // AtBが調整しているmod。有効になっていないmodは数えない
        static string[] TargetPids()
        {
            return new string[]
            {
                AlltheBookLibInitializer.spectralofficeid, NagiStarChange.pid, Hana2Change.pid, LasuliChange.pid,
                EntenChange.pid, TonkitiChange.pid, HiddenStarsChange.pid,
            };
        }

        static HashSet<string> targets;
        static HashSet<string> required;          // "pid:id"
        static HashSet<string> obtained;          // 記録済みの本 "pid:id"
        static string recordPath;
        static int lastLoggedMissing = -1;

        public static void Apply()
        {
            HashSet<string> active = new HashSet<string>(Singleton<ModContentManager>.Instance.GetAllMods()
                .Where(m => m.activated).Select(m => m.invInfo.workshopInfo.uniqueId));
            targets = new HashSet<string>(TargetPids().Where(active.Contains));
            LoadRecord();

            Harmony h = new Harmony("AlltheBookLib.ProjectionLock");
            Hook(h, typeof(DropBookInventoryModel), "AddBook", new Type[] { typeof(LorId), typeof(int) }, postfix: nameof(AddBookPostfix));
            Hook(h, typeof(UnitDataModel), "EquipBookForUI", new Type[] { typeof(BookModel), typeof(bool), typeof(bool) }, prefix: nameof(EquipPrefix));
            Hook(h, typeof(BookModel), "EquipGivePassiveBook", new Type[] { typeof(BookModel) }, prefix: nameof(GivePassivePrefix));
            Required();   // 起動時に必要な本の数をログに出しておく
            required = null;   // 本番の判定は、全データが揃った後(最初に装着しようとした時)に数え直す
        }

        static void Hook(Harmony h, Type type, string name, Type[] args, string prefix = null, string postfix = null)
        {
            MethodInfo m = AccessTools.Method(type, name, args);
            if (m == null)
            {
                throw new Exception(type.Name + "." + name + "が見つからない");
            }
            h.Patch(m,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(ProjectionLock), prefix),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(ProjectionLock), postfix));
        }

        static string Key(LorId id)
        {
            return id.packageId + ":" + id.id;
        }

        // ===== 入手記録 =====
        static void LoadRecord()
        {
            obtained = new HashSet<string>();
            try
            {
                string dir = null;
                try
                {
                    dir = Type.GetType("UnityEngine.Application, UnityEngine.CoreModule")?.GetProperty("persistentDataPath")?.GetValue(null, null) as string;
                }
                catch
                {
                }
                if (string.IsNullOrEmpty(dir))
                {
                    dir = Path.GetDirectoryName(typeof(ProjectionLock).Assembly.Location);
                }
                recordPath = Path.Combine(dir, "AtB_obtainedBooks.txt");
                if (File.Exists(recordPath))
                {
                    foreach (string line in File.ReadAllLines(recordPath))
                    {
                        if (line.Trim().Length > 0)
                        {
                            obtained.Add(line.Trim());
                        }
                    }
                }
            }
            catch (Exception e)
            {
                AtBPatches.LogWarning("[AlltheBookLib] 本の入手記録の読み込みに失敗: " + e);
            }
        }

        static void Record(LorId id)
        {
            if (id == null || targets == null || !targets.Contains(id.packageId ?? ""))
            {
                return;
            }
            string key = Key(id);
            if (!obtained.Add(key))
            {
                return;
            }
            try
            {
                if (recordPath != null)
                {
                    File.AppendAllText(recordPath, key + Environment.NewLine);
                }
            }
            catch (Exception e)
            {
                AtBPatches.LogWarning("[AlltheBookLib] 本の入手記録の書き込みに失敗: " + e);
            }
        }

        public static void AddBookPostfix(LorId bookId)
        {
            try
            {
                Record(bookId);
            }
            catch
            {
            }
        }

        // ===== 必要な本 =====
        static HashSet<string> Required()
        {
            if (required != null)
            {
                return required;
            }
            HashSet<string> result = new HashSet<string>();
            StageClassInfoList stages = Singleton<StageClassInfoList>.Instance;
            List<StageClassInfo> invitable = new List<StageClassInfo>();
            List<StageClassInfo> recipe = Traverse.Create(stages).Field("_workshopRecipeList").GetValue<List<StageClassInfo>>();
            if (recipe != null)
            {
                invitable.AddRange(recipe);
            }
            Dictionary<int, List<StageClassInfo>> valueDict = Traverse.Create(stages).Field("_workshopValueDict").GetValue<Dictionary<int, List<StageClassInfo>>>();
            if (valueDict != null)
            {
                foreach (List<StageClassInfo> list in valueDict.Values)
                {
                    invitable.AddRange(list);
                }
            }
            foreach (StageClassInfo stage in invitable)
            {
                if (stage?.waveList == null)
                {
                    continue;
                }
                foreach (StageWaveInfo wave in stage.waveList)
                {
                    if (wave?.enemyUnitIdList == null)
                    {
                        continue;
                    }
                    foreach (LorId enemyId in wave.enemyUnitIdList)
                    {
                        EnemyUnitClassInfo enemy = Singleton<EnemyUnitClassInfoList>.Instance.GetData(enemyId);
                        if (enemy?.dropTableList == null || !targets.Contains(enemy.workshopID ?? ""))
                        {
                            continue;
                        }
                        foreach (EnemyDropItemTable table in enemy.dropTableList)
                        {
                            if (table?.dropItemList == null)
                            {
                                continue;
                            }
                            foreach (EnemyDropItem item in table.dropItemList)
                            {
                                if (item != null && item.prob > 0f)
                                {
                                    result.Add(enemy.workshopID + ":" + item.bookId);
                                }
                            }
                        }
                    }
                }
            }
            required = result;
            AtBPatches.LogWarning("[AlltheBookLib] 射影報酬ロック: 必要な本 " + result.Count + "冊 (" + string.Join(", ", Array.FindAll(TargetPids(), x => targets.Contains(x))) + ")");
            return required;
        }

        // 今持っている本も記録に足してから、足りない本を数える
        static List<string> Missing()
        {
            DropBookInventoryModel inv = Singleton<DropBookInventoryModel>.Instance;
            foreach (string key in Required())
            {
                if (obtained.Contains(key))
                {
                    continue;
                }
                int colon = key.LastIndexOf(':');
                LorId id = new LorId(key.Substring(0, colon), int.Parse(key.Substring(colon + 1)));
                if (inv.GetBook(id) != null)
                {
                    Record(id);
                }
            }
            List<string> missing = new List<string>();
            foreach (string key in Required())
            {
                if (!obtained.Contains(key))
                {
                    missing.Add(key);
                }
            }
            if (missing.Count != lastLoggedMissing)
            {
                lastLoggedMissing = missing.Count;
                AtBPatches.LogWarning("[AlltheBookLib] 射影報酬ロック: 入手済み " + (Required().Count - missing.Count) + "/" + Required().Count
                    + (missing.Count > 0 ? " 未入手: " + string.Join(", ", missing.ToArray()) : ""));
            }
            return missing;
        }

        static bool IsLockedPage(BookModel book)
        {
            LorId id = book?.ClassInfo?.id;
            return id != null && id.packageId == lockedPid && Array.IndexOf(lockedPages, id.id) >= 0;
        }

        // ロック中ならtrue。エラー時はfalse(ロックしない)
        static bool Blocked(BookModel book)
        {
            try
            {
                if (!IsLockedPage(book) || Missing().Count == 0)
                {
                    return false;
                }
                ShowPopup();
                return true;
            }
            catch (Exception e)
            {
                AtBPatches.LogWarning("[AlltheBookLib] 射影報酬ロックの判定に失敗(ロックせずに続行): " + e);
                return false;
            }
        }

        static void ShowPopup()
        {
            try
            {
                Type t = AccessTools.TypeByName("UIAlarmPopup");
                object popup = AccessTools.Property(t, "instance")?.GetValue(null, null);
                AccessTools.Method(t, "SetAlarmText", new Type[] { typeof(string) })?.Invoke(popup, new object[] { message });
            }
            catch (Exception e)
            {
                AtBPatches.LogWarning("[AlltheBookLib] ロックのポップアップ表示に失敗: " + e);
            }
        }

        // 装着(外す時はnullなので通す)
        public static bool EquipPrefix(BookModel newBook, ref bool __result)
        {
            if (newBook != null && Blocked(newBook))
            {
                __result = false;
                return false;
            }
            return true;
        }

        // 帰属(継承でbookのパッシブを他のページに渡す)
        public static bool GivePassivePrefix(BookModel book, ref bool __result)
        {
            if (Blocked(book))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
}
