using System.Numerics;
using Xunit;

namespace Landscape.Tests;

public class ErosionTraceTests
{
    // The hydraulic erosion tests' cone, 129 by 129 points a meter apart, eroded by 20,000 drops.
    private static Recipe Cone() => new(129, 129, 1f,
    [
        new Noise(6, 32f, 4, 1f),
        new Stamp(StampShape.Cone, Vector2.Zero, 40f, 30f),
        new HydraulicErosion(3, 20_000),
    ]);

    private static readonly BuildOptions Keep = new(keepErosion: true);

    [Fact]
    public void A_Trace_Leaves_The_Eroded_Heights_As_They_Were_Without_One()
    {
        var plain = Cone().Build();
        var field = new Recipe(129, 129, 1f, [.. Cone().Steps.Take(2)]).Build();
        var trace = new HydraulicErosion(3, 20_000).Erode(field);

        Assert.Equal(plain.Heights, field.Heights);
        Assert.Equal(129, trace.Columns);
        Assert.Equal(129, trace.Rows);
    }

    [Fact]
    public void Flow_Is_One_On_Average_And_Deposit_Is_Laid_Only_Inside_The_Edge()
    {
        var field = new Recipe(129, 129, 1f, [.. Cone().Steps.Take(2)]).Build();
        var trace = new HydraulicErosion(3, 20_000).Erode(field);

        var (sum, deposit) = (0.0, 0.0);
        for (var row = 0; row < 129; row++)
        {
            for (var column = 0; column < 129; column++)
            {
                Assert.True(trace.Flow(column, row) >= 0f);
                sum += trace.Flow(column, row);
                deposit += trace.Deposit(column, row);
                if (column is 0 or 128 || row is 0 or 128) Assert.Equal(0f, trace.Deposit(column, row));
            }
        }

        Assert.Equal(1.0, sum / (129 * 129), 3);
        Assert.True(deposit > 0.0, "No droplet laid anything down.");
    }

    [Fact]
    public void The_Water_Gathers_In_The_Hollows_The_Droplets_Cut()
    {
        var field = new Recipe(129, 129, 1f, [.. Cone().Steps.Take(2)]).Build();
        var trace = new HydraulicErosion(3, 20_000).Erode(field);

        // The flank between 10 and 30 m from the middle, where the channels run.
        (double Hollow, double Ridge, int Hollows, int Ridges) = (0, 0, 0, 0);
        for (var row = 0; row < 129; row++)
        {
            for (var column = 0; column < 129; column++)
            {
                var distance = field.Place(column, row).Length();
                if (distance < 10f || distance >= 30f) continue;
                if (field.Curvature(column, row) > 0.02f) (Hollow, Hollows) = (Hollow + trace.Flow(column, row), Hollows + 1);
                if (field.Curvature(column, row) < -0.02f) (Ridge, Ridges) = (Ridge + trace.Flow(column, row), Ridges + 1);
            }
        }

        Assert.True(Hollows > 0 && Ridges > 0);
        Assert.True(Hollow / Hollows > Ridge / Ridges, "The hollows saw no more water than the ridges.");
    }

    [Fact]
    public void A_Place_Reads_Bilinear_Between_Points()
    {
        var field = new Recipe(129, 129, 1f, [.. Cone().Steps.Take(2)]).Build();
        var trace = new HydraulicErosion(3, 20_000).Erode(field);
        var (a, b) = (trace.Flow(60, 70), trace.Flow(61, 70));

        Assert.Equal(a, trace.Flow(field, field.Place(60, 70)), 5);
        Assert.Equal((a + b) / 2f, trace.Flow(field, field.Place(60, 70) + new Vector2(0.5f, 0f)), 5);
        Assert.Equal(trace.Deposit(60, 70), trace.Deposit(field, field.Place(60, 70)), 5);
        Assert.Throws<ArgumentException>("field", () => trace.Flow(new Heightfield(9, 9, 1f), Vector2.Zero));
    }

    [Fact]
    public void A_Builder_Keeps_The_Trace_Only_Where_The_Options_Ask_And_Across_A_Later_Change()
    {
        Assert.Null(new LandscapeBuilder(Cone()).Erosion);

        var builder = new LandscapeBuilder(Cone(), null, Keep);
        var trace = builder.Erosion;
        Assert.NotNull(trace);
        Assert.Equal(Cone().Build().Heights, builder.Field.Heights);

        var later = new Recipe(129, 129, 1f, [.. Cone().Steps, new Smoothing(1)]);
        builder.Rebuild(later);
        Assert.Same(trace, builder.Erosion);

        var again = new Recipe(129, 129, 1f, [Cone().Steps[0], Cone().Steps[1], new HydraulicErosion(4, 20_000), new Smoothing(1)]);
        builder.Rebuild(again);
        Assert.NotSame(trace, builder.Erosion);

        var none = new Recipe(129, 129, 1f, [Cone().Steps[0]]);
        builder.Rebuild(none);
        Assert.Null(builder.Erosion);
    }

    [Fact]
    public void A_Rule_Of_Flow_Needs_A_Trace_Of_The_Fields_Size()
    {
        var builder = new LandscapeBuilder(Cone(), null, Keep);
        var channel = new SplatRule("channel", leastFlow: 1.8f, flowBlend: 0.5f);

        Assert.Throws<ArgumentException>("trace", () => SplatMap.Of(builder.Field, [new SplatRule("ground"), channel]));
        Assert.Throws<ArgumentException>("trace", () => SplatMap.Of(builder.Field, [new SplatRule("ground"), channel], new LandscapeBuilder(new Recipe(65, 65, 1f, [new HydraulicErosion(1, 100)]), null, Keep).Erosion));
        Assert.Throws<ArgumentException>("trace", () => Placement.Keep(builder.Field, [(Vector3.Zero, 1u)], new PlacementRule(leastFlow: 1.8f)));
    }

    [Fact]
    public void The_Floors_Of_Channels_Take_The_Channel_Material()
    {
        var builder = new LandscapeBuilder(Cone(), null, Keep);
        var (field, trace) = (builder.Field, builder.Erosion!);
        var map = SplatMap.Of(field,
            [new SplatRule("ground", mostFlow: 1.4f), new SplatRule("channel", leastFlow: 1.4f)], trace);

        var (wet, dry) = (0, 0);
        for (var row = 0; row < 129; row++)
        {
            for (var column = 0; column < 129; column++)
            {
                var flow = trace.Flow(column, row);
                if (flow > 1.4f) { wet++; Assert.True(map.Weight(1, column, row) > 0.99f); }
                if (flow <= 1.4f) { dry++; Assert.True(map.Weight(0, column, row) > 0.99f); }
            }
        }

        Assert.True(wet > 50 && dry > 50, $"Wet {wet} and dry {dry} points.");
    }

    [Fact]
    public void A_Rule_Of_Flow_Keeps_Places_Where_The_Water_Ran()
    {
        var builder = new LandscapeBuilder(Cone(), null, Keep);
        var (field, trace) = (builder.Field, builder.Erosion!);
        var places = Enumerable.Range(0, 128 * 128).Select(i => (new Vector3(-63.5f + i % 128, 0f, -63.5f + i / 128), (uint)i * 2654435761u)).ToArray();
        var kept = Placement.Keep(field, places, new PlacementRule(leastFlow: 1.8f), null, trace);

        Assert.NotEmpty(kept);
        Assert.All(kept, planted => Assert.True(trace.Flow(field, new Vector2(planted.Place.X, planted.Place.Z)) >= 1.8f));
    }
}
