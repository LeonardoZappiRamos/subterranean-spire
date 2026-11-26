using SubterraneanSpire.Api;
using SubterraneanSpire.Shared;
using Xunit;

public class ScoreRulesTests
{
    static readonly ScoreCaps Caps = new(MaxPointsPerFloor: 5000, MinSecondsPerFloor: 5);

    static ScoreEntry Valid() => new()
    {
        runId = Guid.NewGuid().ToString(),
        playerName = "Leo_99",
        score = 12000,
        floor = 3,
        maxCombo = 2.4f,
        runTimeSeconds = 90,
    };

    [Fact]
    public void Accepts_plausible_run() => Assert.Null(ScoreRules.Validate(Valid(), Caps));

    [Theory]
    [InlineData("runId")]
    [InlineData("name")]
    [InlineData("floor")]
    [InlineData("negative")]
    [InlineData("combo")]
    [InlineData("scoreCap")]
    [InlineData("tooFast")]
    public void Rejects_implausible_run(string broken)
    {
        var e = Valid();
        switch (broken)
        {
            case "runId": e.runId = "not-a-guid"; break;
            case "name": e.playerName = "<script>alert(1)</script>"; break;
            case "floor": e.floor = 0; break;
            case "negative": e.score = -1; break;
            case "combo": e.maxCombo = 9f; break;
            case "scoreCap": e.score = 15001; break;
            case "tooFast": e.runTimeSeconds = 14; break;
        }
        Assert.NotNull(ScoreRules.Validate(e, Caps));
    }
}
