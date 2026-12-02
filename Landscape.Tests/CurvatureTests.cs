using System.Numerics;
using Xunit;

namespace Landscape.Tests;

public class CurvatureTests
{
    // A bowl of 0.01 m for each square meter from its middle, 33 by 33 points a meter apart, whose
    // second difference along each axis is 0.02 and whose curvature is 0.04 everywhere inside.
    private static Heightfield Bowl(float sign = 1f)
    {
        var field = new Heightfield(33, 33, 1f);
        for (var row = 0; row < 33; row++)
        {
            for (var column = 0; column < 33; column++)
            {
                var (x, z) = (column - 16f, row - 16f);
                field[column, row] = sign * 0.01f * (x * x + z * z);
            }
        }

        return field;
    }

    [Fact]
    public void A_Hollow_Reads_Above_Nothing_A_Ridge_Below_And_A_Ramp_Nothing()
    {
        Assert.Equal(0.04f, Bowl().Curvature(16, 16), 4);
        Assert.Equal(-0.04f, Bowl(-1f).Curvature(10, 20), 4);

        var ramp = new Heightfield(9, 9, 2f);
        for (var row = 0; row < 9; row++)
        {
            for (var column = 0; column < 9; column++) ramp[column, row] = 3f * column + 2f * row;
        }

        Assert.Equal(0f, ramp.Curvature(4, 4), 4);
    }

    [Fact]
    public void The_Edge_Counts_The_Axis_It_Lies_On_As_Nothing()
    {
        var field = Bowl();

        Assert.Equal(0.02f, field.Curvature(0, 16), 4);
        Assert.Equal(0f, field.Curvature(0, 0), 4);
    }

    [Fact]
    public void A_Place_Reads_Bilinear_Between_Points_And_Takes_The_Edge_Past_It()
    {
        var field = Bowl();
        var middle = field.Place(16, 16);

        Assert.Equal(field.Curvature(16, 16), field.Curvature(middle), 5);
        Assert.Equal(field.Curvature(0, 0), field.Curvature(new Vector2(-900f, -900f)), 5);
        Assert.Equal(0.04f, field.Curvature(middle + new Vector2(0.4f, 0.7f)), 4);
    }

    [Fact]
    public void A_Rule_Of_Curvature_Weighs_The_Hollows_And_Gives_Way_Over_Its_Blend()
    {
        var sand = new SplatRule("sand", leastCurve: 0.01f, curveBlend: 0.02f);

        Assert.Equal(1f, sand.Weight(0f, 0f, 0.05f, 0f));
        Assert.Equal(0f, sand.Weight(0f, 0f, -0.02f, 0f));
        Assert.Equal(0.5f, sand.Weight(0f, 0f, 0f, 0f), 4);
        Assert.Equal(sand.Weight(3f, 0.2f, 0f, 0f), sand.Weight(3f, 0.2f));
    }

    [Fact]
    public void A_Rule_That_Names_No_Curvature_Or_Flow_Weighs_As_It_Did()
    {
        var plain = new SplatRule("a", 2f, 9f, 1f, 0.1f, 0.6f, 0.1f);

        Assert.False(plain.UsesFlow);
        Assert.Equal(plain.Weight(1.5f, 0.3f), plain.Weight(1.5f, 0.3f, -3f, 40f));
    }

    [Fact]
    public void A_Map_Gives_Sand_To_The_Hollows_And_Rock_To_The_Ridges()
    {
        // A bowl on the left of the middle column and a dome on its right, joined at a step.
        var (bowl, dome) = (Bowl(), Bowl(-1f));
        var field = new Heightfield(33, 33, 1f);
        for (var row = 0; row < 33; row++)
        {
            for (var column = 0; column < 33; column++) field[column, row] = column <= 16 ? bowl[column, row] : dome[column, row];
        }

        var map = SplatMap.Of(field, [new SplatRule("ground", leastCurve: -0.03f, mostCurve: 0.03f), new SplatRule("sand", leastCurve: 0.03f), new SplatRule("rock", mostCurve: -0.01f)]);

        Assert.True(map.Weight(1, 10, 10) > 0.99f, "The hollow was not sand.");
        Assert.True(map.Weight(2, 10, 10) < 0.01f, "The hollow was rock.");
        Assert.True(map.Weight(2, 22, 10) > 0.99f, "The ridge was not rock.");
        Assert.True(map.Weight(1, 22, 10) < 0.01f, "The ridge was sand.");
    }

    [Fact]
    public void A_Rule_Of_Curvature_Keeps_Plants_Off_The_Ridges()
    {
        var ground = Bowl();
        var places = Enumerable.Range(0, 900).Select(i => (new Vector3(-14f + (i % 30), 0f, -14f + (i / 30)), (uint)i * 2654435761u)).ToArray();
        var bowl = Placement.Keep(ground, places, new PlacementRule(leastCurve: 0f));
        var ridge = Placement.Keep(Bowl(-1f), places, new PlacementRule(leastCurve: 0f));

        Assert.Equal(places.Length, bowl.Count);
        Assert.Empty(ridge);
    }

    [Fact]
    public void A_Rule_Of_Curvature_Or_Flow_Throws_For_A_Range_Run_Downward()
    {
        Assert.Throws<ArgumentOutOfRangeException>("mostCurve", () => new SplatRule("a", leastCurve: 1f, mostCurve: 0f));
        Assert.Throws<ArgumentOutOfRangeException>("curveBlend", () => new SplatRule("a", curveBlend: -1f));
        Assert.Throws<ArgumentOutOfRangeException>("leastFlow", () => new SplatRule("a", leastFlow: -1f));
        Assert.Throws<ArgumentOutOfRangeException>("mostFlow", () => new SplatRule("a", leastFlow: 2f, mostFlow: 1f));
        Assert.Throws<ArgumentOutOfRangeException>("flowBlend", () => new SplatRule("a", flowBlend: float.NaN));
    }
}
