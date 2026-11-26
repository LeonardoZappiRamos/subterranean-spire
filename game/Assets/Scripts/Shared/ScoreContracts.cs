// Shared between the Unity game and the API (api/ links this file into its build).
// Keep it C# 9 compatible (Unity), no file-scoped namespaces/records.
// Public camelCase fields on purpose: Unity's JsonUtility only serializes fields,
// and the field names are the JSON property names on both sides.
#nullable disable
using System;
using System.Collections.Generic;

namespace SubterraneanSpire.Shared
{
    [Serializable]
    public class ScoreEntry
    {
        public string runId;          // client-generated GUID, dedups offline re-sends
        public string playerName;
        public int score;
        public int floor;
        public float maxCombo;
        public float runTimeSeconds;
    }

    // JsonUtility can't parse a top-level JSON array, so lists are wrapped.
    [Serializable]
    public class ScoreList
    {
        public List<ScoreEntry> items = new List<ScoreEntry>();
    }

    [Serializable]
    public class SubmitResult
    {
        public int rank;              // 1-based position; 0 = rejected by the server (invalid score)
    }
}
