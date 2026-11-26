using System;
using System.Collections;
using System.Collections.Generic;
using SubterraneanSpire.Shared;

namespace SubterraneanSpire.Leaderboard
{
    // Coroutine-based (not async/await) so it behaves the same on WebGL.
    public interface ILeaderboardService
    {
        // done(null) = request failed.
        IEnumerator GetTop(int count, Action<List<ScoreEntry>> done);

        // done(null) = transient failure (offline, timeout, 5xx, 429) -> worth retrying.
        IEnumerator Submit(ScoreEntry entry, Action<SubmitResult> done);
    }
}
