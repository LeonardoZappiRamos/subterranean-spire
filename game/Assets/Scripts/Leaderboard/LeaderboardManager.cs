using System;
using System.Collections;
using System.Collections.Generic;
using SubterraneanSpire.Shared;
using UnityEngine;

namespace SubterraneanSpire.Leaderboard
{
    // What the rest of the game talks to.
    // Health check picks HTTP or local; scores that fail to reach the API are queued
    // and re-sent on the next health check that succeeds (boot, game over, leaderboard open).
    public class LeaderboardManager : MonoBehaviour
    {
        const string PendingKey = "leaderboard.pending";

        [SerializeField] string baseUrl = "http://localhost:8080";
        [SerializeField] int timeoutSeconds = 5;

        HttpLeaderboardService http;
        readonly LocalFallbackLeaderboardService local = new LocalFallbackLeaderboardService();

        public ILeaderboardService Current { get; private set; }
        public bool IsOnline => Current == http;

        void Awake()
        {
            http = new HttpLeaderboardService(baseUrl, timeoutSeconds);
            Current = local;
            StartCoroutine(Refresh());
        }

        public IEnumerator GetTop(int count, Action<List<ScoreEntry>> done)
        {
            yield return Refresh();
            List<ScoreEntry> result = null;
            if (IsOnline) yield return http.GetTop(count, r => result = r);
            if (result == null) yield return local.GetTop(count, r => result = r);
            done(result);
        }

        // Always keeps the local record; sends to the API or queues it for later.
        public IEnumerator SubmitRun(ScoreEntry entry, Action<SubmitResult> done)
        {
            if (string.IsNullOrEmpty(entry.runId)) entry.runId = Guid.NewGuid().ToString();

            SubmitResult localResult = null, remoteResult = null;
            yield return local.Submit(entry, r => localResult = r);
            yield return Refresh();
            if (IsOnline) yield return http.Submit(entry, r => remoteResult = r);
            if (remoteResult == null) Enqueue(entry);

            done(remoteResult != null && remoteResult.rank > 0 ? remoteResult : localResult);
        }

        IEnumerator Refresh()
        {
            var online = false;
            yield return http.HealthCheck(ok => online = ok);
            Current = online ? (ILeaderboardService)http : local;
            if (online) yield return FlushPending();
        }

        IEnumerator FlushPending()
        {
            var queue = LocalFallbackLeaderboardService.Load(PendingKey);
            while (queue.items.Count > 0)
            {
                SubmitResult result = null;
                yield return http.Submit(queue.items[0], r => result = r);
                if (result == null) yield break; // went offline again, retry next Refresh

                // Sent or permanently rejected: either way it leaves the queue.
                queue.items.RemoveAt(0);
                LocalFallbackLeaderboardService.Save(PendingKey, queue);
            }
        }

        static void Enqueue(ScoreEntry entry)
        {
            var queue = LocalFallbackLeaderboardService.Load(PendingKey);
            queue.items.RemoveAll(e => e.runId == entry.runId);
            queue.items.Add(entry);
            LocalFallbackLeaderboardService.Save(PendingKey, queue);
        }
    }
}
