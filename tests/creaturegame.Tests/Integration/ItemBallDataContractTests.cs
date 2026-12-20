using creaturegame.DB;
using creaturegame.Items;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.Integration;

/// <summary>Pins which ball always catches in the live <c>items.db</c> (DATA_IMPORT.md §4.5).</summary>
public class ItemBallDataContractTests
{
    [Fact]
    public void OnlyTheStoredMasterBallCatchesAlways()
    {
        using var ctx = new ItemsDbContext();
        var item = ctx.Items.AsNoTracking().Single(i => i.CatchesAlways);

        Assert.Equal(("master-ball", ItemCategory.Ball), (item.Name, item.Category));
    }
}
