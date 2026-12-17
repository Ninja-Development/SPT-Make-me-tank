using System;
using System.IO;
using MakeMeTank.Core;
using Xunit;

public class PanelTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "mmt_" + Guid.NewGuid().ToString("N"));
    private string File_ => Path.Combine(_dir, "MakeMeTank", "health.txt");
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private sealed class FakeApplier : IHealthApplier
    {
        public bool Ready = true; public HealthValues Last; public int Calls;
        public bool Apply(HealthValues v, out string error)
        {
            Calls++; error = Ready ? null : "game not ready";
            if (Ready) Last = v; return Ready;
        }
    }

    [Fact]
    public void Save_applies_and_persists_and_corrects()
    {
        var a = new FakeApplier(); var logs = new System.Collections.Generic.List<string>();
        var p = new HealthPanel(File_, a, logs.Add); p.Load();
        p.SetInput(BodyPart.Head, "9999"); p.SetInput(BodyPart.Chest, " 120 "); p.SetInput(BodyPart.Stomach, "x");
        var r = p.Save();
        Assert.True(a.Last[BodyPart.Head] == 5000 && a.Last[BodyPart.Chest] == 120);
        Assert.Equal(70, a.Last[BodyPart.Stomach]);            // bad text keeps old value
        Assert.Equal(new[] { BodyPart.Stomach }, r.Invalid);
        Assert.Contains(BodyPart.Head, r.Corrected);
        Assert.Equal("5000", p.GetInput(BodyPart.Head));       // box shows the corrected number
        Assert.False(r.Ok);
        var p2 = new HealthPanel(File_, a, logs.Add); p2.Load();
        Assert.Equal(120, p2.Values[BodyPart.Chest]);          // survives a restart
    }

    [Fact]
    public void MakeDefault_restores_vanilla_and_applies()
    {
        var a = new FakeApplier(); var p = new HealthPanel(File_, a, _ => { }); p.Load();
        p.SetInput(BodyPart.Head, "500"); p.Save();
        var r = p.MakeDefault();
        Assert.True(r.Ok); Assert.True(a.Last.IsVanilla()); Assert.Equal("35", p.GetInput(BodyPart.Head));
    }

    [Fact]
    public void CheckBox_bypasses_custom_values_until_unticked()
    {
        var a = new FakeApplier(); var p = new HealthPanel(File_, a, _ => { }); p.Load();
        p.SetInput(BodyPart.Head, "500"); p.Save();
        Assert.True(p.SetApplyDefault(true).Ok);
        Assert.True(a.Last.IsVanilla());
        Assert.Equal(500, p.Values[BodyPart.Head]);      // custom value kept
        Assert.Equal("500", p.GetInput(BodyPart.Head));

        var p2 = new HealthPanel(File_, a, _ => { }); p2.Load();   // restart: still ticked
        Assert.True(p2.ApplyDefault);
        p2.Reapply(); Assert.True(a.Last.IsVanilla());

        p2.SetApplyDefault(false);
        Assert.Equal(500, a.Last[BodyPart.Head]);
    }

    [Fact]
    public void Save_while_ticked_stores_custom_but_applies_default()
    {
        var a = new FakeApplier(); var p = new HealthPanel(File_, a, _ => { }); p.Load();
        p.SetApplyDefault(true);
        p.SetInput(BodyPart.Chest, "900"); p.Save();
        Assert.True(a.Last.IsVanilla());
        p.SetApplyDefault(false);
        Assert.Equal(900, a.Last[BodyPart.Chest]);
    }

    [Fact]
    public void Unsaved_text_survives_ticking_the_box()
    {
        var p = new HealthPanel(File_, new FakeApplier(), _ => { }); p.Load();
        p.SetInput(BodyPart.Head, "77");
        p.SetApplyDefault(true);
        Assert.Equal("77", p.GetInput(BodyPart.Head));
        Assert.Equal(35, p.Values[BodyPart.Head]);
    }

    [Fact]
    public void File_without_checkbox_line_loads_with_box_off()
    {
        var old = HealthValuesFile.Serialize(new HealthValues()).Replace("ApplyDefault=false\n", "");
        Assert.True(HealthValuesFile.TryParse(old, out _, out bool box));
        Assert.False(box);
        Assert.False(HealthValuesFile.TryParse(old + "ApplyDefault=maybe\n", out _));
    }

    [Fact]
    public void Apply_failure_is_reported_and_logged_once()
    {
        var a = new FakeApplier { Ready = false }; var logs = new System.Collections.Generic.List<string>();
        var p = new HealthPanel(File_, a, logs.Add); p.Load();
        Assert.False(p.Save().Applied); p.Save();
        Assert.Single(logs);
        Assert.True(File.Exists(File_));                       // still saved to disk
    }

    [Fact]
    public void Damaged_file_is_not_overwritten_until_save_and_is_backed_up()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(File_)); File.WriteAllText(File_, "garbage");
        var p = new HealthPanel(File_, new FakeApplier(), _ => { }); p.Load();
        Assert.True(p.FileWasDamaged); Assert.True(p.Values.IsVanilla());
        Assert.Equal("garbage", File.ReadAllText(File_));
        p.Save();
        Assert.Equal("garbage", File.ReadAllText(File_ + ".bad"));
    }

    [Fact]
    public void PatchRunner_continues_after_failure()
    {
        int ran = 0; var errs = new System.Collections.Generic.List<string>();
        var failed = PatchRunner.EnableAll(new[] {
            new NamedPatch("a", () => throw new Exception("boom")),
            new NamedPatch("b", () => ran++) }, errs.Add);
        Assert.Equal(new[] { "a" }, failed); Assert.Equal(1, ran); Assert.Single(errs);
    }

    [Fact]
    public void Layout_has_an_anchor_for_every_part_inside_0_to_1()
    {
        foreach (BodyPart part in Enum.GetValues(typeof(BodyPart)))
        { var a = UiLayout.InputFor(part); Assert.InRange(a.X, 0f, 1f); Assert.InRange(a.Y, 0f, 1f); }
        Assert.EndsWith(Path.Combine("MakeMeTank", "health.txt"), ModPaths.DataFile("cfg"));
    }
}
