using MakeMeTank.Core;
using Xunit;

public class HealTests
{
    private sealed class NoGame : IHealthApplier
    {
        public bool Apply(HealthValues values, out string error) { error = null; return true; }
    }

    [Fact]
    public void Meds_fill_the_limb_only_while_default_health_is_off()
    {
        var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.Guid.NewGuid() + ".txt");
        var panel = new HealthPanel(file, new NoGame(), null);
        try
        {
            Assert.Equal(4990, panel.HealAmount(10, 5000, 70));
            Assert.Equal(0, panel.HealAmount(5000, 5000, 70));
            panel.SetApplyDefault(true);
            Assert.Equal(70, panel.HealAmount(10, 85, 70));
        }
        finally { System.IO.File.Delete(file); }
    }
}
