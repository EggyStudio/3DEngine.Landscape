using System.Numerics;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Landscape.Tests;

// Strokes, the steps a hand's passes over the ground are kept as, which raise it, lower it, press
// it flat to a height or smooth it along a path, rebuilt with the rest of the recipe.
public class StrokeTests
{
    // A flat field of 129 by 129 points a meter apart, whose middle point is the place of nothing.
    private static Heightfield Built(params LandscapeStep[] steps) => new Recipe(129, 129, 1f, steps).Build();

    private static Stroke Along(StrokeEffect kind, float radius, float falloff, float strength, float height = 0f, params Vector2[] path) =>
        new(kind, path, radius, falloff, strength, height);

    [Fact]
    public void A_Raise_Lifts_The_Ground_By_Its_Strength_Under_Its_Path_And_Fades_To_Nothing_At_Its_Radius()
    {
        // A radius of four with half of it for the fall leaves two meters at full strength, and
        // Hermite's smooth step puts half of it three meters out.
        var field = Built(Along(StrokeEffect.Raise, 4f, 0.5f, 3f, path: [new(-10f, 0f), new(10f, 0f)]));

        Assert.Equal(3f, field[64, 64]);
        Assert.Equal(3f, field[64, 66]);
        Assert.Equal(1.5f, field[64, 67]);
        Assert.Equal(0f, field[64, 68]);
        // Past an end the path is a round cap, so a point two out is whole and one three out half.
        Assert.Equal(3f, field[76, 64]);
        Assert.Equal(1.5f, field[77, 64]);
        Assert.Equal(0f, field[78, 64]);
        Assert.Equal(0f, field[79, 64]);
        Assert.Equal(0f, field[64, 80]);
        // Along the path itself it is level, from end to end.
        for (var column = 54; column <= 74; column++) Assert.Equal(3f, field[column, 64]);
    }

    [Fact]
    public void A_Lower_Sinks_The_Ground_As_A_Raise_Lifts_It()
    {
        var raised = Built(Along(StrokeEffect.Raise, 4f, 0.5f, 3f, path: [new(0f, 0f)]));
        var lowered = Built(Along(StrokeEffect.Lower, 4f, 0.5f, 3f, path: [new(0f, 0f)]));

        Assert.Equal(raised.Heights.Select(height => -height), lowered.Heights);
        Assert.Equal(-3f, lowered[64, 64]);
        Assert.Equal(-1.5f, lowered[64, 67]);
    }

    [Fact]
    public void A_Falloff_Of_Nothing_Has_A_Hard_Edge_And_A_Falloff_Of_One_Fades_From_The_Path()
    {
        var hard = Built(Along(StrokeEffect.Raise, 4f, 0f, 2f, path: [new(0f, 0f)]));
        var soft = Built(Along(StrokeEffect.Raise, 4f, 1f, 2f, path: [new(0f, 0f)]));

        Assert.Equal(2f, hard[64, 67]);
        Assert.Equal(0f, hard[64, 68]);
        Assert.Equal(2f, soft[64, 64]);
        Assert.Equal(1f, soft[64, 66]);
        Assert.Equal(0.3125f, soft[64, 67], 1e-6f);
    }

    [Fact]
    public void A_Flatten_Draws_The_Ground_A_Share_Of_The_Way_To_Its_Height()
    {
        LandscapeStep hill = Along(StrokeEffect.Raise, 30f, 0f, 10f, path: [Vector2.Zero]);
        var whole = Built(hill, Along(StrokeEffect.Flatten, 5f, 0f, 1f, 4f, path: [Vector2.Zero]));
        var part = Built(hill, Along(StrokeEffect.Flatten, 5f, 0f, 0.25f, 4f, path: [Vector2.Zero]));

        Assert.Equal(4f, whole[64, 64]);
        Assert.Equal(4f, whole[68, 64]);
        Assert.Equal(10f, whole[69, 64]);
        Assert.Equal(8.5f, part[64, 64]);
        Assert.Equal(10f, part[69, 64]);
    }

    [Fact]
    public void A_Flatten_Whose_Strength_Passes_One_Reaches_Its_Height_Further_Out_And_Never_Passes_It()
    {
        var field = Built(Along(StrokeEffect.Flatten, 4f, 0.5f, 2f, 6f, path: [Vector2.Zero]));

        // The share is twice the weight, which is a half three meters out, so that point is whole.
        Assert.Equal(6f, field[64, 64]);
        Assert.Equal(6f, field[64, 67]);
        Assert.Equal(0f, field[64, 68]);
        Assert.Equal(6f, field.Heights.Max());
    }

    [Fact]
    public void A_Smooth_Spreads_A_Spike_Over_Its_Neighbors_And_Keeps_The_Ground_Whole()
    {
        // One point stands sixteen meters up, which a pass of one, two, one across and again down
        // gives four to itself, two to each of four and one to each of the four at its corners.
        var field = Built(
            Along(StrokeEffect.Raise, 0.5f, 0f, 16f, path: [Vector2.Zero]),
            Along(StrokeEffect.Smooth, 3f, 0f, 1f, path: [Vector2.Zero]));

        Assert.Equal(4f, field[64, 64]);
        Assert.Equal(2f, field[63, 64]);
        Assert.Equal(2f, field[65, 64]);
        Assert.Equal(2f, field[64, 63]);
        Assert.Equal(2f, field[64, 65]);
        Assert.Equal(1f, field[63, 63]);
        Assert.Equal(1f, field[65, 65]);
        Assert.Equal(0f, field[66, 64]);
        Assert.Equal(16f, field.Heights.Sum());
    }

    [Fact]
    public void A_Smooth_Of_Half_Strength_Takes_Half_Of_The_Way_And_Leaves_Its_Surroundings_As_They_Were()
    {
        var spike = Along(StrokeEffect.Raise, 0.5f, 0f, 16f, path: [Vector2.Zero]);
        var field = Built(spike, Along(StrokeEffect.Smooth, 2f, 0f, 0.5f, path: [Vector2.Zero]));

        Assert.Equal(10f, field[64, 64]);
        Assert.Equal(1f, field[63, 64]);
        Assert.Equal(0f, field[66, 64]);
    }

    [Fact]
    public void A_Stroke_Changes_Only_The_Points_Within_Its_Radius_Of_Its_Path()
    {
        var before = Built(new Noise(3, 20f, 4, 3f));
        var stroke = Along(StrokeEffect.Raise, 6f, 0.3f, 2f, path: [new(-20f, -10f), new(0f, 15f), new(25f, 5f)]);
        var after = Built(new Noise(3, 20f, 4, 3f), stroke);

        for (var row = 0; row < 129; row++)
        {
            for (var column = 0; column < 129; column++)
            {
                var place = after.Place(column, row);
                var near = Near(place, stroke.Path) < 6f;
                if (near) Assert.True(after[column, row] >= before[column, row], $"Point {column}, {row} lies under the path and sank.");
                else Assert.Equal(before[column, row], after[column, row]);
            }
        }
    }

    private static float Near(Vector2 place, IReadOnlyList<Vector2> path)
    {
        var least = float.PositiveInfinity;
        for (var i = 0; i < path.Count; i++)
        {
            var (a, b) = (path[i], path[Math.Min(i + 1, path.Count - 1)]);
            var along = b - a;
            var t = along == Vector2.Zero ? 0f : Math.Clamp(Vector2.Dot(place - a, along) / along.LengthSquared(), 0f, 1f);
            least = MathF.Min(least, Vector2.Distance(place, a + along * t));
        }

        return least;
    }

    [Fact]
    public void A_Stroke_Is_Applied_In_Its_Place_In_The_Recipe_After_The_Steps_Before_It()
    {
        var stroke = Along(StrokeEffect.Flatten, 8f, 0.5f, 1f, 2f, path: [new(0f, 0f), new(20f, 0f)]);
        var after = Built(new Noise(5, 30f, 4, 6f), stroke);
        var before = Built(stroke, new Noise(5, 30f, 4, 6f));

        Assert.NotEqual(after.Heights, before.Heights);
        Assert.Equal(2f, after[64, 64]);
        Assert.NotEqual(2f, before[64, 64]);
    }

    [Fact]
    public void A_Build_At_Eight_Threads_Gives_The_Bits_Of_One()
    {
        var recipe = Every();
        var one = recipe.Build(null, new BuildOptions(threads: 1));
        var eight = recipe.Build(null, new BuildOptions(threads: 8));

        Assert.Equal(one.Heights, eight.Heights);
    }

    [Fact]
    public void A_Builder_Rebuilds_From_A_Stroke_Added_Or_Changed_And_Reports_The_Points_It_Reached()
    {
        var steps = new LandscapeStep[] { new Noise(2, 30f, 4, 3f), new Stamp(StampShape.Dome, new(10f, 0f), 20f, 8f) };
        var builder = new LandscapeBuilder(new Recipe(129, 129, 1f, steps));
        var stroke = Along(StrokeEffect.Raise, 4f, 0f, 2f, path: [Vector2.Zero]);
        var change = builder.Rebuild(new Recipe(129, 129, 1f, [.. steps, stroke]));

        Assert.Equal((2, 1), (change.FirstStep, change.StepsApplied));
        Assert.Equal(new LandscapeArea(61, 61, 67, 67), change.Changed);

        change = builder.Rebuild(new Recipe(129, 129, 1f, [.. steps, stroke with { Strength = 3f }]));
        Assert.Equal((2, 1), (change.FirstStep, change.StepsApplied));
        Assert.Equal(new Recipe(129, 129, 1f, [.. steps, stroke with { Strength = 3f }]).Build().Heights, builder.Field.Heights);

        change = builder.Rebuild(new Recipe(129, 129, 1f, [.. steps, stroke with { Strength = 3f }]));
        Assert.Equal(0, change.StepsApplied);
    }

    [Fact]
    public void A_Stroke_Across_A_Tiles_Edge_Leaves_The_Tiles_Meeting_And_Moves_Their_Skirt_And_Error()
    {
        // The field's 129 points make two tiles of 64 cells along each side, meeting along the
        // column of point 64. A spike on that column, where it meets the other row's tiles too,
        // is a flat ground's one change, and a coarse tile misses it between two of its corners.
        var flat = Built();
        var spiked = Built(Along(StrokeEffect.Raise, 0.5f, 0f, 8f, path: [Vector2.Zero]));

        Assert.Equal(0f, LandscapeGeometry.SkirtDepth(flat, coarsest: 2));
        Assert.Equal(0f, LandscapeGeometry.StepError(flat, 0, 0, 2));
        Assert.Equal(8.001f, LandscapeGeometry.SkirtDepth(spiked, coarsest: 2), 1e-4f);
        Assert.Equal(4f, LandscapeGeometry.StepError(spiked, 0, 0, 2));
        Assert.Equal(4f, LandscapeGeometry.StepError(spiked, 1, 1, 2));

        // Each of the four tiles holds the spike at its own corner, the same height in each.
        var (left, right) = (LandscapeGeometry.Tile(spiked, 0, 0), LandscapeGeometry.Tile(spiked, 1, 0));
        for (var z = 0; z < 65; z++) Assert.Equal(left.Positions[z * 65 + 64].Y, right.Positions[z * 65].Y);
        Assert.Equal(8f, left.Positions[64 * 65 + 64].Y);
        Assert.Equal(8f, right.Positions[64 * 65].Y);
        Assert.Equal(8f, LandscapeGeometry.Tile(spiked, 0, 1).Positions[64].Y);
        Assert.Equal(8f, LandscapeGeometry.Tile(spiked, 1, 1).Positions[0].Y);
        Assert.Equal(spiked.Heights.Max(), left.Bounds.High.Y);
    }

    [Fact]
    public void A_Stroke_Across_A_Tiles_Edge_Meets_A_Coarser_Neighbor_With_No_Crack_Below_The_Skirt()
    {
        var field = Built(Along(StrokeEffect.Raise, 12f, 0.4f, 9f, path: [new(0f, -30f), new(0f, 30f)]));
        var skirt = LandscapeGeometry.SkirtDepth(field, coarsest: 8);
        var fine = LandscapeGeometry.Tile(field, 0, 0, step: 1, skirt: skirt);
        var coarse = LandscapeGeometry.Tile(field, 1, 0, step: 8, skirt: skirt);

        Assert.True(skirt > 0f);
        for (var z = 0; z <= 64; z++)
        {
            var fineHeight = fine.Positions[z * 65 + 64].Y;
            var (below, above) = (coarse.Positions[z / 8 * 9].Y, coarse.Positions[Math.Min(z / 8 + 1, 8) * 9].Y);
            var coarseHeight = below + (above - below) * (z % 8 / 8f);
            Assert.True(fineHeight - skirt <= coarseHeight && coarseHeight - skirt <= fineHeight, $"At {z} the edges stand {fineHeight} and {coarseHeight} with a skirt of {skirt}.");
        }
    }

    [Fact]
    public void A_Stroke_Is_Equal_To_One_Of_The_Same_Path_And_Numbers_And_Keeps_The_Path_It_Was_Given()
    {
        var points = new List<Vector2> { new(1f, 2f), new(3f, 4f) };
        var stroke = new Stroke(StrokeEffect.Smooth, points, 5f, 0.5f, 1f);
        points[0] = new(9f, 9f);

        Assert.Equal(new Stroke(StrokeEffect.Smooth, [new(1f, 2f), new(3f, 4f)], 5f, 0.5f, 1f), stroke);
        Assert.Equal(new Stroke(StrokeEffect.Smooth, [new(1f, 2f), new(3f, 4f)], 5f, 0.5f, 1f).GetHashCode(), stroke.GetHashCode());
        Assert.NotEqual(new Stroke(StrokeEffect.Smooth, [new(1f, 2f), new(3f, 4.5f)], 5f, 0.5f, 1f), stroke);
        Assert.NotEqual(new Stroke(StrokeEffect.Smooth, [new(1f, 2f)], 5f, 0.5f, 1f), stroke);
        Assert.NotEqual(new Stroke(StrokeEffect.Raise, [new(1f, 2f), new(3f, 4f)], 5f, 0.5f, 1f), stroke);
        Assert.Equal([new(1f, 2f), new(3f, 4f)], stroke.Path);
        Assert.Equal(Every(), Every());
        Assert.Equal(Every().GetHashCode(), Every().GetHashCode());
    }

    [Fact]
    public void A_Stroke_Refuses_What_It_Cannot_Apply()
    {
        Vector2[] path = [Vector2.Zero];
        Assert.Throws<ArgumentNullException>("Path", () => new Stroke(StrokeEffect.Raise, null!, 1f, 0f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Path", () => new Stroke(StrokeEffect.Raise, [], 1f, 0f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Path", () => new Stroke(StrokeEffect.Raise, [Vector2.Zero, new(float.NaN, 0f)], 1f, 0f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Path", () => new Stroke(StrokeEffect.Raise, [new(0f, float.PositiveInfinity)], 1f, 0f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Radius", () => new Stroke(StrokeEffect.Raise, path, 0f, 0f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Radius", () => new Stroke(StrokeEffect.Raise, path, float.NaN, 0f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Falloff", () => new Stroke(StrokeEffect.Raise, path, 1f, -0.1f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Falloff", () => new Stroke(StrokeEffect.Raise, path, 1f, 1.1f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Falloff", () => new Stroke(StrokeEffect.Raise, path, 1f, float.NaN, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Strength", () => new Stroke(StrokeEffect.Raise, path, 1f, 0f, 0f));
        Assert.Throws<ArgumentOutOfRangeException>("Strength", () => new Stroke(StrokeEffect.Raise, path, 1f, 0f, float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>("Height", () => new Stroke(StrokeEffect.Flatten, path, 1f, 0f, 1f, float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>("Effect", () => new Stroke((StrokeEffect)9, path, 1f, 0f, 1f));
        var stroke = new Stroke(StrokeEffect.Raise, path, 1f, 0f, 1f);
        Assert.Throws<ArgumentOutOfRangeException>("Radius", () => stroke with { Radius = -1f });
        Assert.Throws<ArgumentOutOfRangeException>("Path", () => stroke with { Path = [] });
    }

    // A recipe of one stroke of each kind over noise, the kinds' paths crossing each other, the
    // numbers ones no float reads back from a short text.
    private static Recipe Every() => new(129, 97, 0.75f,
    [
        new Noise(9, 40f, 5, 7f),
        Along(StrokeEffect.Raise, 6.1f, 0.35f, 2.3f, path: [new(-20f, -10f), new(0f, 5.5f), new(18.7f, -3.3f)]),
        Along(StrokeEffect.Lower, 4.2f, 0.6f, 1.7f, path: [new(-15f, 12f), new(12.5f, -9f)]),
        Along(StrokeEffect.Flatten, 5f, 0.5f, 0.8f, 3.1f, path: [new(-8f, -8f), new(8f, 8f), new(8f, -8f)]),
        Along(StrokeEffect.Smooth, 7f, 0.4f, 0.65f, path: [new(-30f, 0f), new(30f, 1f)]),
    ]);

    private static string Text(Recipe recipe)
    {
        using var stream = new MemoryStream();
        recipe.Write(stream);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static Recipe Read(string text) => Recipe.Read(new MemoryStream(Encoding.UTF8.GetBytes(text)));

    [Fact]
    public void A_Recipe_Of_Strokes_Read_Back_Equals_The_One_Written_And_Builds_The_Same_Bits()
    {
        var read = Read(Text(Every()));

        Assert.Equal(Every(), read);
        Assert.Equal(Every().Build().Heights, read.Build().Heights);
        Assert.Equal(PinnedEvery, Fields.Hash(read.Build()));
    }

    // The hash of the recipe of every kind of stroke's heights, read on Linux at the commit that
    // wrote these tests and held on Windows and macOS by the build workflow.
    private const ulong PinnedEvery = 11682726082175435499ul;

    [Fact]
    public void A_Stroke_Is_Written_By_Its_Kind_With_Its_Path_As_Points_And_Its_Numbers_In_Camel_Case()
    {
        var text = Text(new Recipe(3, 3, 1f, [Along(StrokeEffect.Flatten, 2f, 0.5f, 0.75f, 1.5f, path: [new(0.5f, -1f), new(2f, 0f)])]));

        Assert.Equal("""
            {
              "format": 1,
              "columns": 3,
              "rows": 3,
              "spacing": 1,
              "steps": [
                {
                  "kind": "stroke",
                  "effect": "Flatten",
                  "path": [
                    [
                      0.5,
                      -1
                    ],
                    [
                      2,
                      0
                    ]
                  ],
                  "radius": 2,
                  "falloff": 0.5,
                  "strength": 0.75,
                  "height": 1.5
                }
              ]
            }
            """, text.ReplaceLineEndings("\n"));
    }

    [Theory]
    [InlineData("""{"effect": "Raise", "path": [], "radius": 1, "falloff": 0, "strength": 1, "height": 0}""", "Path")]
    [InlineData("""{"effect": "Raise", "path": [[0, 0]], "radius": 0, "falloff": 0, "strength": 1, "height": 0}""", "Radius")]
    [InlineData("""{"effect": "Raise", "path": [[0, 0]], "radius": 1, "falloff": 2, "strength": 1, "height": 0}""", "Falloff")]
    [InlineData("""{"effect": "Raise", "path": [[0, 0]], "radius": 1, "falloff": 0, "strength": -1, "height": 0}""", "Strength")]
    [InlineData("""{"effect": "Dig", "path": [[0, 0]], "radius": 1, "falloff": 0, "strength": 1, "height": 0}""", "effect")]
    [InlineData("""{"effect": "Raise", "path": [[0, 0, 1]], "radius": 1, "falloff": 0, "strength": 1, "height": 0}""", "vector")]
    [InlineData("""{"effect": "Raise", "path": [[0, 0]], "radius": 1, "falloff": 0, "strength": 1, "height": 0, "colour": 2}""", "colour")]
    public void A_Stroke_File_With_A_Number_Or_A_Name_It_Refuses_Is_Refused_By_Name(string step, string named)
    {
        var text = $$"""{"format": 1, "columns": 3, "rows": 3, "spacing": 1, "steps": [{"kind": "stroke", {{step[1..]}}]}""";

        var refused = Assert.ThrowsAny<JsonException>(() => Read(text));

        Assert.Contains(named, refused.Message + refused.InnerException?.Message, StringComparison.Ordinal);
    }
}
