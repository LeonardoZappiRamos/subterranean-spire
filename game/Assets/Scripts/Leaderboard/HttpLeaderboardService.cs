using System;
using System.Collections;
using System.Collections.Generic;
using SubterraneanSpire.Shared;
using UnityEngine;
using UnityEngine.Networking;

namespace SubterraneanSpire.Leaderboard
{
    public class HttpLeaderboardService : ILeaderboardService
    {
        readonly string baseUrl;
        readonly int timeoutSeconds;

        public HttpLeaderboardService(string baseUrl, int timeoutSeconds)
        {
            this.baseUrl = baseUrl.TrimEnd('/');
            this.timeoutSeconds = timeoutSeconds;
        }

        public IEnumerator HealthCheck(Action<bool> done)
        {
            using (var req = UnityWebRequest.Get(baseUrl + "/health"))
            {
                req.timeout = timeoutSeconds;
                yield return req.SendWebRequest();
                done(req.result == UnityWebRequest.Result.Success);
            }
        }

        public IEnumerator GetTop(int count, Action<List<ScoreEntry>> done)
        {
            using (var req = UnityWebRequest.Get(baseUrl + "/scores?top=" + count))
            {
                req.timeout = timeoutSeconds;
                yield return req.SendWebRequest();
                done(req.result == UnityWebRequest.Result.Success
                    ? JsonUtility.FromJson<ScoreList>(req.downloadHandler.text).items
                    : null);
            }
        }

        public IEnumerator Submit(ScoreEntry entry, Action<SubmitResult> done)
        {
            using (var req = UnityWebRequest.Post(baseUrl + "/scores", JsonUtility.ToJson(entry), "application/json"))
            {
                req.timeout = timeoutSeconds;
                yield return req.SendWebRequest();

                var code = req.responseCode;
                if (req.result == UnityWebRequest.Result.Success)
                    done(JsonUtility.FromJson<SubmitResult>(req.downloadHandler.text));
                else if (code >= 400 && code < 500 && code != 429)
                {
                    // Server will never accept this one; don't keep it in the retry queue.
                    Debug.LogWarning($"Score rejected ({code}): {req.downloadHandler.text}");
                    done(new SubmitResult { rank = 0 });
                }
                else
                    done(null);
            }
        }
    }
}
