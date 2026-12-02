using System.Numerics;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Landscape.Tests;

// Beds, the steps that cut a river or lay a road along a path across the ground by a width, a bank
// and a floor worked out from the ground under the path.
public class BedTests
{
    // A field of 129 by 129 points a meter apart, whose heights are a function of the meters about
    // its middle, so a slope is exact and a floor can be read against it.
    private static Heightfield Ground(Func<float, float, float> height)
    {
        var field = new Heightfield(129, 129, 1f);
        for (var row = 0; row < 129; row++)
        {
            for (var column = 0; column < 129; column++) field.Heights[row * 129 + column] = height(column - 64f, row - 64f);
        }

        return field;
    }

    private static Vector2[] Straight(float fromX, float toX, float z, int points) =>
        [.. Enumerable.Range(0, points).Select(i => new Vector2(fromX + (toX - fromX) * i / (points - 1), z))];

    [Fact]
    public void The_Weight_Is_One_Across_The_Floor_And_Falls_By_The_Smooth_Step_To_Nothing_Over_The_Bank()
    {
        var river = new River([new(0f, 0f)], 4f, 1f, 2f);

        Assert.Equal(1f, river.Weight(0f));
        Assert.Equal(1f, river.Weight(2f));
        Assert.Equal(0.5f, river.Weight(3f));
        Assert.Equal(0f, river.Weight(4f));
        Assert.Equal(0f, river.Weight(9f));
        Assert.Equal(1f, new River([new(0f, 0f)], 4f, 1f, 0f).Weight(2f));
        Assert.Equal(0f, new River([new(0f, 0f)], 4f, 1f, 0f).Weight(2.01f));
    }

    [Fact]
    public void A_River_Floor_Never_Rises_Along_The_Path_Over_Rough_Ground()
    {
        var path = Straight(-50f, 50f, 0f, 51);
        var river = new River(path, 4f, 1.5f, 3f);
        var field = new Recipe(129, 129, 1f, [new Noise(9, 24f, 5, 6f)]).Build();

        var floor = river.Profile(field);

        Assert.True(floor.Zip(floor.Skip(1), (before, after) => after <= before).All(fell => fell));
        Assert.Equal(floor[0], field.Height(path[0]) - 1.5f);
        Assert.All(floor, level => Assert.True(level <= field.Height(path[0]) - 1.5f));

        var built = new Recipe(129, 129, 1f, [new Noise(9, 24f, 5, 6f), river]).Build();
        var along = Enumerable.Range(14, 101).Select(column => built[column, 64]).ToArray();
        Assert.True(along.Zip(along.Skip(1), (before, after) => after <= before + 1e-5f).All(fell => fell));
    }

    [Fact]
    public void A_River_Over_Ground_That_Climbs_Holds_Its_Floor_And_Deepens_Into_The_Rise()
    {
        var field = Ground((x, _) => 0.1f * x);
        new River(Straight(-20f, 20f, 0f, 41), 4f, 1f, 2f).Apply(field);

        // The floor is the first point's, minus a meter under it, all the way along.
        Assert.Equal(-3f, field[44, 64], 1e-4f);
        Assert.Equal(-3f, field[64, 64], 1e-4f);
        Assert.Equal(-3f, field[84, 64], 1e-4f);
        // Across the width it is level, and the bank rises to the ground's own height by the smooth
        // step, which a cell at the bank's middle holds half of the way.
        Assert.Equal(-3f, field[64, 62], 1e-4f);
        Assert.Equal(-3f, field[64, 66], 1e-4f);
        Assert.Equal(0f + (-3f - 0f) * 0.5f, field[64, 67], 1e-4f);
        Assert.Equal(0f, field[64, 68]);
        Assert.Equal(0f, field[64, 100]);
    }

    [Fact]
    public void A_River_Over_Ground_That_Falls_Follows_It_At_Its_Depth()
    {
        var field = Ground((x, _) => -0.1f * x);
        new River(Straight(-20f, 20f, 0f, 41), 4f, 1f, 2f).Apply(field);

        Assert.Equal(1f, field[44, 64], 1e-4f);
        Assert.Equal(-1f, field[64, 64], 1e-4f);
        Assert.Equal(-3f, field[84, 64], 1e-4f);
        // A depth of nothing leaves the floor at the ground under the path.
        var flush = Ground((x, _) => -0.1f * x);
        new River(Straight(-20f, 20f, 0f, 41), 4f, 0f, 2f).Apply(flush);
        Assert.Equal(-1.5f, flush[79, 64], 1e-4f);
    }

    [Fact]
    public void A_Road_Across_A_Slope_Is_Level_Over_Its_Width_Cut_Above_And_Filled_Below_With_Shoulders_That_Grade_Back()
    {
        var plane = (float x, float z) => 0.2f * z;
        var field = Ground(plane);
        new Road(Straight(-30f, 30f, 0f, 61), 6f, 4f, 0.05f).Apply(field);

        Assert.Equal(0f, field[64, 64], 1e-4f);
        for (var row = 61; row <= 67; row++) Assert.Equal(0f, field[64, row], 1e-4f);
        // Uphill the ground is cut down to the road, and downhill it is built up to it.
        Assert.True(field[64, 70] < plane(0f, 6f));
        Assert.True(field[64, 58] > plane(0f, -6f));
        // The shoulders grade monotonically from the road to the ground, and past them it is the
        // ground's own.
        for (var row = 68; row < 71; row++) Assert.True(field[64, row] <= field[64, row + 1]);
        for (var row = 61; row > 58; row--) Assert.True(field[64, row] >= field[64, row - 1]);
        Assert.Equal(plane(0f, 8f), field[64, 72]);
        Assert.Equal(plane(0f, -8f), field[64, 56]);
        Assert.Equal(plane(0f, 40f), field[64, 104]);
        // The ends beyond the path's, past its round caps and shoulders, are untouched.
        Assert.Equal(plane(40f, 0f), field[104, 64]);
    }

    [Fact]
    public void A_Road_Keeps_Within_Its_Grade_Where_The_Ground_Climbs_Steeper()
    {
        var path = Straight(-30f, 30f, 0f, 31);
        var road = new Road(path, 4f, 2f, 0.1f);
        var field = Ground((x, _) => 0.5f * x);

        var floor = road.Profile(field);

        Assert.Equal(-15f, floor[0]);
        for (var i = 1; i < floor.Count; i++) Assert.True(MathF.Abs(floor[i] - floor[i - 1]) <= 0.1f * 2f + 1e-5f);
        Assert.Equal(-15f + 0.2f * 30f, floor[^1], 1e-4f);
        // Where the ground is within the grade the road lies on it.
        Assert.Equal(1f, new Road(path, 4f, 2f, 0.6f).Profile(field)[^1] - new Road(path, 4f, 2f, 0.6f).Profile(field)[^2], 1e-4f);
    }

    [Fact]
    public void A_Path_That_Doubles_Back_Or_Crosses_Itself_Touches_A_Point_Once_And_An_Empty_Reach_Changes_Nothing()
    {
        var there = new Vector2[] { new(-20f, 0f), new(20f, 0f) };
        var once = Ground((x, z) => 0.05f * x + 0.1f * z);
        var twice = Ground((x, z) => 0.05f * x + 0.1f * z);
        new River(there, 3f, 1f, 2f).Apply(once);
        new River([new(-20f, 0f), new(20f, 0f), new(20f, 0.001f), new(-20f, 0.001f)], 3f, 1f, 2f).Apply(twice);

        Assert.All(Enumerable.Range(0, 129), column => Assert.True(twice[column, 64] <= once[column, 64] + 1e-5f));

        var far = Ground((x, z) => 0.05f * x + 0.1f * z);
        new Road([new(900f, 900f), new(950f, 900f)], 3f, 2f, 0.1f).Apply(far);
        Assert.Equal(Ground((x, z) => 0.05f * x + 0.1f * z).Heights, far.Heights);
    }

    // A recipe of a river and a road over noise, the numbers ones no float reads back from a short
    // text and the two crossing each other.
    private static Recipe Every() => new(129, 97, 0.75f,
    [
        new Noise(9, 40f, 5, 7f),
        new River([new(-40f, -20f), new(-12.3f, -4.1f), new(10.7f, 3.9f), new(40f, 20f)], 3.1f, 1.7f, 2.3f),
        new Road([new(-30f, 10f), new(0f, 2.5f), new(25.5f, -12f)], 4.3f, 3.1f, 0.13f),
    ]);

    private static string Text(Recipe recipe)
    {
        using var stream = new MemoryStream();
        recipe.Write(stream);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static Recipe Read(string text) => Recipe.Read(new MemoryStream(Encoding.UTF8.GetBytes(text)));

    // The hash of the recipe's heights, read on Linux at the commit that wrote these tests and held
    // on Windows and macOS by the build workflow.
    private const ulong PinnedEvery = 8190973814105538584ul;

    [Fact]
    public void A_Recipe_Of_Beds_Read_Back_Equals_The_One_Written_And_Builds_The_Same_Bits()
    {
        var read = Read(Text(Every()));

        Assert.Equal(Every(), read);
        Assert.Equal(Every().GetHashCode(), read.GetHashCode());
        Assert.Equal(Every().Build().Heights, read.Build().Heights);
        Assert.Equal(PinnedEvery, Fields.Hash(read.Build()));
    }

    [Fact]
    public void A_Bed_Is_Written_By_Its_Kind_With_Its_Path_As_Points_And_Its_Numbers_In_Camel_Case()
    {
        var text = Text(new Recipe(3, 3, 1f, [new Road([new(0.5f, -1f)], 2f, 1f, 0.25f)]));

        Assert.Contains("\"kind\": \"road\"", text);
        Assert.Contains("\"grade\": 0.25", text);
        Assert.Contains("\"width\": 2", text);
        Assert.Contains("\"bank\": 1", text);
        Assert.Contains("\"depth\"", Text(new Recipe(3, 3, 1f, [new River([new(0f, 0f)], 2f, 1f, 1f)])));
    }

    [Fact]
    public void Beds_Of_The_Same_Numbers_And_Path_Are_Equal_And_The_Others_Are_Not()
    {
        var path = new Vector2[] { new(0f, 0f), new(5f, 1f) };
        var river = new River(path, 3f, 1f, 2f);

        Assert.Equal(river, new River([.. path], 3f, 1f, 2f));
        Assert.NotEqual(river, river with { Depth = 2f });
        Assert.NotEqual(river, river with { Path = [new(0f, 0f), new(5f, 2f)] });
        Assert.NotEqual(river, river with { Bank = 0f });
        Assert.NotEqual<LandscapeStep>(new Road(path, 3f, 2f, 0.1f), river);
        Assert.Equal(new Road(path, 3f, 2f, 0.1f), new Road([.. path], 3f, 2f, 0.1f));
        Assert.NotEqual(new Road(path, 3f, 2f, 0.1f), new Road(path, 3f, 2f, 0.2f));
    }

    [Fact]
    public void A_Bed_The_Module_Cannot_Cut_Is_Refused_By_Name()
    {
        Assert.Throws<ArgumentOutOfRangeException>("Path", () => new River([], 2f, 1f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Path", () => new Road([new(float.NaN, 0f)], 2f, 1f, 0.1f));
        Assert.Throws<ArgumentNullException>("Path", () => new River(null!, 2f, 1f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Width", () => new River([new(0f, 0f)], 0f, 1f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Depth", () => new River([new(0f, 0f)], 2f, -1f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Bank", () => new Road([new(0f, 0f)], 2f, -1f, 0.1f));
        Assert.Throws<ArgumentOutOfRangeException>("Bank", () => new River([new(0f, 0f)], 2f, 1f, float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>("Grade", () => new Road([new(0f, 0f)], 2f, 1f, 0f));
        Assert.Throws<ArgumentNullException>("field", () => new River([new(0f, 0f)], 2f, 1f, 1f).Profile(null!));
    }

    [Theory]
    [InlineData("river", "\"path\": [], \"width\": 2, \"depth\": 1, \"bank\": 1", "Path")]
    [InlineData("river", "\"path\": [[0, 0]], \"width\": 0, \"depth\": 1, \"bank\": 1", "Width")]
    [InlineData("river", "\"path\": [[0, 0]], \"width\": 2, \"depth\": -1, \"bank\": 1", "Depth")]
    [InlineData("road", "\"path\": [[0, 0]], \"width\": 2, \"bank\": 1, \"grade\": 0", "Grade")]
    [InlineData("road", "\"path\": [[0, 0]], \"width\": 2, \"bank\": -1, \"grade\": 0.1", "Bank")]
    public void A_Bed_File_With_A_Number_It_Refuses_Is_Refused_By_Name(string kind, string numbers, string named)
    {
        var text = $$"""{"format": 1, "columns": 3, "rows": 3, "spacing": 1, "steps": [{"kind": "{{kind}}", {{numbers}}}]}""";

        var refused = Assert.ThrowsAny<JsonException>(() => Read(text));

        Assert.Contains(named, refused.Message + refused.InnerException?.Message, StringComparison.Ordinal);
    }
}
