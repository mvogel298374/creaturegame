namespace creaturegame.Combat;

/// <summary>Lays a course out from left to right, one column per step (<c>ENCOUNTER_DESIGN.md</c> §10).</summary>
public static class CourseLayoutGenerator
{
    private const int ColumnSpacing = 4;
    private const int Rows = 5;
    private const int RowSpacing = 2;
    private const int Margin = 1;

    public static IslandLayout Generate(
        IReadOnlyList<IReadOnlyList<string>> steps,
        IRandomSource rng
    )
    {
        var positions = new Dictionary<string, GridPoint>();
        for (int column = 0; column < steps.Count; column++)
        {
            var rows = PickRows(steps[column].Count, rng);
            for (int i = 0; i < rows.Count; i++)
                positions[steps[column][i]] = new(
                    Margin + column * ColumnSpacing,
                    Margin + rows[i]
                );
        }

        var routes = new List<IslandRoute>();
        for (int column = 0; column + 1 < steps.Count; column++)
        {
            int road = Margin + column * ColumnSpacing + rng.Next(1, ColumnSpacing);
            foreach (string from in steps[column])
            foreach (string to in steps[column + 1])
                routes.Add(new(from, to, Path(positions[from], positions[to], road)));
        }

        int width = (steps.Count - 1) * ColumnSpacing + 1 + 2 * Margin;
        return new IslandLayout(width, Rows + 2 * Margin, positions, routes, UsedFallback: false);
    }

    private static IReadOnlyList<int> PickRows(int count, IRandomSource rng)
    {
        int slack = Rows - 1 - (count - 1) * RowSpacing;
        if (count < 1 || slack < 0)
            throw new ArgumentOutOfRangeException(nameof(count), count, "No room in a column.");
        var rows = new List<int>();
        int row = 0;
        for (int i = 0; i < count; i++)
        {
            int shift = rng.Next(slack + 1);
            slack -= shift;
            row += shift;
            rows.Add(row);
            row += RowSpacing;
        }
        return rows;
    }

    // Paths between the same two columns share one road, so they may overlap.
    private static IReadOnlyList<GridPoint> Path(GridPoint from, GridPoint to, int road)
    {
        var cells = new List<GridPoint>();
        for (int x = from.X; x <= road; x++)
            cells.Add(new(x, from.Y));
        for (int y = from.Y; y != to.Y; )
        {
            y += Math.Sign(to.Y - y);
            cells.Add(new(road, y));
        }
        for (int x = road + 1; x <= to.X; x++)
            cells.Add(new(x, to.Y));
        return cells;
    }
}
