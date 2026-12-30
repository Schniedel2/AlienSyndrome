using System.Collections;
using System.Reflection;
using VoidRelay;
using Xunit;

namespace VoidRelay.Tests;

public sealed class MissionScoreTests
{
    [Fact]
    public void MutedMissionScoreDoesNotEvenLookUpATrack()
    {
        using var score = new MissionScore("Missing-Music-Test-Track");
        var cache = (IDictionary)typeof(MissionScore)
            .GetField("tracks", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(score)!;

        score.Update(ScoreCue.Boss, .02f, 0);
        Assert.Empty(cache);

        score.Update(ScoreCue.Boss, .02f, 1);
        Assert.True(cache.Contains(ScoreCue.Boss));
    }
}
