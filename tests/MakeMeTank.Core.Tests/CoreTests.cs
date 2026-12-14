using System;
using System.IO;
using MakeMeTank.Core;
using Xunit;

public class CoreTests
{
    [Theory]
    [InlineData("100", 100)]
    [InlineData(" 5000 ", 5000)]
    [InlineData("5001", 5000)]
    [InlineData("99999999999999999999", 5000)]
    [InlineData("0", 1)]
    [InlineData("-20", 1)]
    public void Parse_clamps(string text, int expected)
    {
        Assert.True(HealthLimits.TryParse(text, out int v));
        Assert.Equal(expected, v);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12.5")]
    [InlineData(null)]
    public void Parse_rejects_non_numbers(string text) => Assert.False(HealthLimits.TryParse(text, out _));

    [Fact]
    public void Vanilla_values_and_reset()
    {
        var v = new HealthValues();
        Assert.True(v.IsVanilla());
        Assert.Equal(35, v[BodyPart.Head]);
        Assert.Equal(85, v[BodyPart.Chest]);
        v[BodyPart.Head] = 9000;
        Assert.Equal(5000, v[BodyPart.Head]);
        Assert.False(v.IsVanilla());
        v.ResetToVanilla();
        Assert.True(v.IsVanilla());
    }

    [Fact]
    public void File_round_trip_and_damage()
    {
        string dir = Path.Combine(Path.GetTempPath(), "mmt_" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(dir, "health.txt");
        try
        {
            Assert.Null(HealthValuesFile.Load(path, out string e0));
            Assert.Null(e0);
            var v = new HealthValues { [BodyPart.LeftLeg] = 400 };
            HealthValuesFile.Save(path, v);
            HealthValuesFile.Save(path, v); // overwrite path
            var back = HealthValuesFile.Load(path, out string e1);
            Assert.Null(e1);
            Assert.Equal(400, back[BodyPart.LeftLeg]);
            File.WriteAllText(path, "Head=oops");
            Assert.Null(HealthValuesFile.Load(path, out string e2));
            Assert.NotNull(e2);
            Assert.Equal("Head=oops", File.ReadAllText(path)); // not overwritten
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
