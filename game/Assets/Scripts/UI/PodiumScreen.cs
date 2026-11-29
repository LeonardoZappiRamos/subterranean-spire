using System.Collections;
using System.Collections.Generic;
using SubterraneanSpire.Leaderboard;
using SubterraneanSpire.Shared;
using TMPro;
using UnityEngine;

namespace SubterraneanSpire.UI
{
    // Leaderboard: top 3 on podium blocks, 4th-10th as a list, the player's own run highlighted.
    public class PodiumScreen : MonoBehaviour
    {
        const int Count = 10;

        [SerializeField] LeaderboardManager leaderboard;
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text[] podium = new TMP_Text[3];  // 1st, 2nd, 3rd
        [SerializeField] TMP_Text list;
        [SerializeField] TMP_Text status;
        [SerializeField] Color highlight = new Color32(255, 230, 90, 255);

        public bool IsOpen => panel.activeSelf;

        void Awake() => panel.SetActive(false);

        // myRunId/myRank: the run just submitted (null/0 when opened from the menu).
        public void Show(string myRunId, int myRank)
        {
            panel.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(Load(myRunId, myRank));
        }

        public void Hide() => panel.SetActive(false);

        IEnumerator Load(string myRunId, int myRank)
        {
            foreach (var text in podium) text.text = "";
            list.text = "";
            status.text = "Loading...";

            List<ScoreEntry> entries = null;
            yield return leaderboard.GetTop(Count, r => entries = r);

            for (var i = 0; i < podium.Length; i++)
                podium[i].text = i < entries.Count ? Mark(entries[i], myRunId, $"{entries[i].playerName}\n{entries[i].score:N0}") : "-";

            var lines = new List<string>();
            for (var i = podium.Length; i < entries.Count; i++)
                lines.Add(Mark(entries[i], myRunId, $"{i + 1,2}. {entries[i].playerName,-16} {entries[i].score,8:N0}  F{entries[i].floor}"));
            list.text = "<mspace=0.6em>" + string.Join("\n", lines);  // monospace so the columns line up

            status.text = (myRank > 0 ? $"You placed #{myRank}" : entries.Count == 0 ? "No scores yet" : "")
                + (leaderboard.IsOnline ? "" : "\n<size=70%>offline: local scores, yours will sync later</size>");
        }

        string Mark(ScoreEntry entry, string myRunId, string text) =>
            myRunId != null && entry.runId == myRunId ? $"<color=#{ColorUtility.ToHtmlStringRGB(highlight)}>{text}</color>" : text;
    }
}
