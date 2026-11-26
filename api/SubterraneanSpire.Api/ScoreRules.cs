using System.Text.RegularExpressions;
using SubterraneanSpire.Shared;

namespace SubterraneanSpire.Api;

public record ScoreCaps(int MaxPointsPerFloor, float MinSecondsPerFloor);

public static partial class ScoreRules
{
    [GeneratedRegex(@"^[\p{L}\p{N} _\-]{1,16}$")]
    private static partial Regex NamePattern();

    // Returns an error message, or null when the entry is plausible.
    // ponytail: linear caps per floor; replace with the real scoring formula once kill/room points are tuned.
    public static string? Validate(ScoreEntry e, ScoreCaps caps)
    {
        if (!Guid.TryParse(e.runId, out _)) return "runId must be a GUID";
        if (e.playerName is null || !NamePattern().IsMatch(e.playerName.Trim())) return "playerName must be 1-16 letters, digits, space, _ or -";
        if (e.floor < 1) return "floor must be >= 1";
        if (e.score < 0) return "score must be >= 0";
        if (e.maxCombo < 1f || e.maxCombo > 5f) return "maxCombo must be between 1.0 and 5.0";
        if (e.score > (long)e.floor * caps.MaxPointsPerFloor) return "score too high for floor reached";
        if (e.runTimeSeconds < e.floor * caps.MinSecondsPerFloor) return "run too fast for floor reached";
        return null;
    }
}
