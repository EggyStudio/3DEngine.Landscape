using System.Numerics;
using Xunit;

namespace Landscape.Tests;

// A recipe built as windows of the field it describes, which a host streams a tile at a time.
public class TileTests
{
    private sealed class Pictures : ILandscapePictures
    {
        public HeightPicture? Heights(string name) => name == "ramp" ? new HeightPicture(3, 2, [0f, 0.5f, 1f, 0f, 0.5f, 1f]) : null;
    }

    // One of each step that a window can be built of, reaching across the borders a tile has, a
    // stroke that smooths along a seam among them, and a mask by a picture over a quarter.
    private static LandscapeStep[] Steps(float size) =>
    [
        new Noise(7, size * 0.08f, 5, size * 0.04f),
        new Stamp(StampShape.Dome, new(-size * 0.1f, size * 0.05f), size * 0.3f, size * 0.1f),
        new Stamp(StampShape.Crater, new(size * 0.3f, -size * 0.2f), size * 0.15f, size * 0.05f, StampBlend.Replace),
        new PictureStamp("ramp", new(size * 0.1f, size * 0.1f), new(size * 0.3f, size * 0.2f), size * 0.03f, edge: size * 0.02f),
        new Stroke(StrokeEffect.Smooth, [new(-size * 0.4f, -size * 0.25f), new(size * 0.4f, -size * 0.25f), new(size * 0.4f, size * 0.25f)], size * 0.06f, 0.4f, 0.8f),
        new Stroke(StrokeEffect.Raise, [new(0f, -size * 0.4f), new(0f, size * 0.4f)], size * 0.05f, 0.5f, size * 0.01f),
        new Masked(new Smoothing(3), "ramp", new(-size * 0.2f, size * 0.2f), new(size * 0.3f, size * 0.3f)),
        new Terrace(size * 0.01f, 0.3f),
        new Smoothing(2),
        new ThermalErosion(0.5f, 3),
        new RidgeErosion(size * 0.03f, size * 0.004f, 3, 5),
        new Hole(new(size * 0.15f, -size * 0.1f), size * 0.03f),
    ];

    // Whether a tile's points are the whole's from a column and a row on, to the bit.
    private static bool Agrees(Heightfield whole, LandscapeTile tile)
    {
        var field = tile.Field;
        for (var row = 0; row < field.Rows; row++)
        {
            for (var column = 0; column < field.Columns; column++)
            {
                var (a, b) = (field[column, row], whole[tile.FirstColumn + column, tile.FirstRow + row]);
                if (BitConverter.SingleToInt32Bits(a) != BitConverter.SingleToInt32Bits(b)) return false;
            }
        }

        for (var row = 0; row < field.Rows - 1; row++)
        {
            for (var column = 0; column < field.Columns - 1; column++)
            {
                if (field.IsHole(column, row) != whole.IsHole(tile.FirstColumn + column, tile.FirstRow + row)) return false;
            }
        }

        return true;
    }

    [Fact]
    public void A_4097_Field_Built_Whole_And_As_Sixteen_Tiles_Agrees_At_Every_Height()
    {
        var recipe = new Recipe(4097, 4097, 1f, Steps(4096f));
        var pictures = new Pictures();
        var whole = recipe.Build(pictures);
        var checkedPoints = 0L;

        for (var tileRow = 0; tileRow < 4; tileRow++)
        {
            for (var tileColumn = 0; tileColumn < 4; tileColumn++)
            {
                var tile = recipe.BuildTile(tileColumn, tileRow, 1024, pictures);
                Assert.Equal((1025, 1025), (tile.Field.Columns, tile.Field.Rows));
                Assert.Equal((tileColumn * 1024, tileRow * 1024), (tile.FirstColumn, tile.FirstRow));
                Assert.True(Agrees(whole, tile), $"Tile {tileColumn}, {tileRow} differs from the whole.");
                checkedPoints += (long)tile.Field.Heights.Length;
            }
        }

        // Sixteen tiles of 1,025 points a side, the shared rows and columns counted twice.
        Assert.Equal(16L * 1025 * 1025, checkedPoints);
        Assert.NotNull(whole.Holes);
    }

    [Theory]
    [InlineData(0, 0, 40, 33)]
    [InlineData(37, 52, 41, 17)]
    [InlineData(120, 100, 41, 29)]
    [InlineData(61, 0, 2, 129)]
    [InlineData(0, 127, 129, 2)]
    [InlineData(64, 64, 2, 2)]
    public void A_Window_Anywhere_On_A_Field_Agrees_With_The_Whole_Where_It_Lies(int firstColumn, int firstRow, int columns, int rows)
    {
        var recipe = new Recipe(161, 129, 0.75f, Steps(120f));
        var pictures = new Pictures();
        var tile = recipe.BuildWindow(firstColumn, firstRow, columns, rows, pictures);

        Assert.True(Agrees(recipe.Build(pictures), tile));
        Assert.Equal((columns, rows), (tile.Field.Columns, tile.Field.Rows));
    }

    [Fact]
    public void Neighboring_Tiles_Hold_The_Row_Between_Them_Alike_And_Say_Where_They_Lie()
    {
        var recipe = new Recipe(129, 129, 2f, Steps(240f));
        var pictures = new Pictures();
        var (left, right) = (recipe.BuildTile(0, 1, 64, pictures), recipe.BuildTile(1, 1, 64, pictures));
        var (above, below) = (recipe.BuildTile(1, 0, 64, pictures), recipe.BuildTile(1, 1, 64, pictures));

        for (var row = 0; row < 65; row++) Assert.Equal(left.Field[64, row], right.Field[0, row]);
        for (var column = 0; column < 65; column++) Assert.Equal(above.Field[column, 64], below.Field[column, 0]);

        // The field's middle is at its point 64, 64, a tile's middle half its width from its edge.
        Assert.Equal(new Vector2(-64f, 64f), left.Center);
        Assert.Equal(new Vector2(64f, 64f), right.Center);
        Assert.Equal(new Vector2(64f, -64f), above.Center);
        Assert.Equal(recipe.Build(pictures).Place(96, 96), right.Field.Place(32, 32) + right.Center);
    }

    [Fact]
    public void A_Window_Is_Built_With_The_Steps_It_Reports_And_Cancels_Between_Them()
    {
        var recipe = new Recipe(65, 65, 1f, Steps(60f));
        var reports = new Reports();
        var options = new BuildOptions(progress: reports);

        recipe.BuildTile(0, 0, 32, new Pictures(), options);
        Assert.Equal(recipe.Steps.Count, reports.Seen.Count);
        Assert.Equal(new BuildProgress(recipe.Steps.Count, recipe.Steps.Count), reports.Seen[^1]);

        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        reports.Seen.Clear();
        Assert.Throws<OperationCanceledException>(() => recipe.BuildTile(0, 0, 32, new Pictures(), options, cancelled.Token));
        Assert.Empty(reports.Seen);
    }

    // A progress that keeps every report as it comes, on the thread that reports it.
    private sealed class Reports : IProgress<BuildProgress>
    {
        public List<BuildProgress> Seen { get; } = [];

        public void Report(BuildProgress value) => Seen.Add(value);
    }

    [Fact]
    public void A_Recipe_With_A_Step_That_Reaches_The_Whole_Field_Builds_No_Window_And_Says_Which()
    {
        var path = new Vector2[] { new(-20f, 0f), new(20f, 0f) };
        var erosion = new HydraulicErosion(1, 20);
        var tiled = new Recipe(65, 65, 1f, Steps(60f));
        Assert.True(tiled.CanTile);

        foreach (var (step, name) in new (LandscapeStep, string)[] { (erosion, "HydraulicErosion"), (new River(path, 4f, 1f, 2f), "River"), (new Road(path, 4f, 2f, 0.1f), "Road"), (new Masked(erosion, "ramp", Vector2.Zero, new(10f, 10f)), "Masked") })
        {
            var recipe = new Recipe(65, 65, 1f, [.. tiled.Steps, step]);
            var thrown = Assert.Throws<InvalidOperationException>(() => recipe.BuildTile(0, 0, 32, new Pictures()));
            Assert.False(recipe.CanTile);
            Assert.Contains(name, thrown.Message);
        }
    }

    [Theory]
    [InlineData(-1, 0, 8, 8)]
    [InlineData(0, -1, 8, 8)]
    [InlineData(0, 0, 1, 8)]
    [InlineData(0, 0, 8, 1)]
    [InlineData(60, 0, 8, 8)]
    [InlineData(0, 60, 8, 8)]
    public void A_Window_Outside_The_Field_Or_Of_Less_Than_Two_Points_A_Side_Is_Refused(int firstColumn, int firstRow, int columns, int rows)
    {
        var recipe = new Recipe(65, 65, 1f, [new Noise(1, 5f, 2, 1f)]);
        Assert.Throws<ArgumentOutOfRangeException>(() => recipe.BuildWindow(firstColumn, firstRow, columns, rows));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(-1, 0, 16)]
    [InlineData(0, -1, 16)]
    [InlineData(4, 0, 16)]
    [InlineData(0, 4, 16)]
    [InlineData(0, 0, 65)]
    public void A_Tile_Outside_The_Field_Or_Of_No_Cells_Is_Refused(int tileColumn, int tileRow, int cells)
    {
        var recipe = new Recipe(65, 65, 1f, [new Noise(1, 5f, 2, 1f)]);
        Assert.Throws<ArgumentOutOfRangeException>(() => recipe.BuildTile(tileColumn, tileRow, cells));
    }
}
