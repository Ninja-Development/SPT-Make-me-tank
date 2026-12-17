using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MakeMeTank.Core;
using Xunit;

public class ArmorTests
{
    [Fact]
    public void New_ids_are_valid_and_unique()
    {
        var ids = new List<string> { BossArmor.VestId, BossArmor.OfferId };
        ids.AddRange(BossArmor.InsertIds.Values);
        ids.AddRange(Enumerable.Range(0, 13).Select(BossArmor.ChildOfferId));
        Assert.All(ids, id => Assert.Matches(new Regex("^[0-9a-f]{24}$"), id));
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Empty(ids.Intersect(BossArmor.InsertIds.Keys));
    }

    [Fact]
    public void Stats_and_price_match_the_request()
    {
        Assert.Equal(520, BossArmor.Boost(52));
        Assert.Equal(6, BossArmor.ArmorClass);
        Assert.Equal(1.0, BossArmor.TotalWeightKg);
        Assert.Equal(10000, BossArmor.PriceRoubles);
        Assert.Equal(1, BossArmor.LoyaltyLevel);
        Assert.Equal("IOTV Gen5 BOSS", BossArmor.Name);
    }
}
