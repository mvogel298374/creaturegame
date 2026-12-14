using creaturegame.DB;
using creaturegame.Items;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.Integration;

/// <summary>Pins the Gen 1 revive amounts in the live <c>items.db</c> (DATA_IMPORT.md §4.5).</summary>
public class ItemReviveDataContractTests
{
    [Theory]
    [InlineData("revive", 50)]
    [InlineData("max-revive", 100)]
    public void StoredRevive_RestoresPokeredsShareOfMaxHp(string slug, int percent)
    {
        using var ctx = new ItemsDbContext();
        var item = ctx.Items.AsNoTracking().Single(i => i.Name == slug);

        Assert.Equal(ItemCategory.Revive, item.Category);
        Assert.Equal(percent, item.RevivePercent);
    }
}
