using System;
using System.Collections;
using System.Collections.Generic;
using SubterraneanSpire.Shared;
using UnityEngine;

namespace SubterraneanSpire.Leaderboard
{
    // Local ranking in PlayerPrefs (IndexedDB on WebGL, survives reloads without manual FS sync).
    public class LocalFallbackLeaderboardService : ILeaderboardService
    {
        const string Key = "leaderboard.local";
        const int MaxEntries = 100;

        public IEnumerator GetTop(int count, Action<List<ScoreEntry>> done)
        {
            var items = Load(Key).items;
            done(items.GetRange(0, Math.Min(count, items.Count)));
            yield break;
        }

        public IEnumerator Submit(ScoreEntry entry, Action<SubmitResult> done)
        {
            var items = Load(Key).items;
            items.RemoveAll(e => e.runId == entry.runId);
            items.Add(entry);
            items.Sort((a, b) => b.score.CompareTo(a.score));
            if (items.Count > MaxEntries) items.RemoveRange(MaxEntries, items.Count - MaxEntries);
            Save(Key, new ScoreList { items = items });

            var index = items.FindIndex(e => e.runId == entry.runId);
            done(new SubmitResult { rank = index >= 0 ? index + 1 : MaxEntries + 1 });
            yield break;
        }

        internal static ScoreList Load(string key) =>
            JsonUtility.FromJson<ScoreList>(PlayerPrefs.GetString(key, "{}")) ?? new ScoreList();

        internal static void Save(string key, ScoreList list)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(list));
            PlayerPrefs.Save();
        }
    }
}
