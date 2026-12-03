using System.Numerics;
using System.Text.Json;
using Xunit;

namespace Landscape.Tests;

// The ridge erosion ported from runevision's shader, its polynomials against the system's sine and
// cosine, its hash, and what it does to ground.
public class RidgeErosionTests
{
    // A slope of a half rising along X over a field of 129 by 129 points a meter apart.
    private static Heightfield Ramp(float rise = 0.5f)
    {
        var field = new Heightfield(129, 129, 1f);
        for (var row = 0; row < 129; row++)
        {
            for (var column = 0; column < 129; column++) field[column, row] = column * rise;
        }

        return field;
    }

    // The largest difference of the polynomials from the system's sine and cosine over the turns
    // from minus a reach to a reach, taken at every step of a thousandth of a turn.
    private static (double Sine, double Cosine) Error(int reach)
    {
        var (sine, cosine) = (0.0, 0.0);
        for (var i = -reach * 1000; i <= reach * 1000; i++)
        {
            var turns = i * 0.001f;
            sine = Math.Max(sine, Math.Abs(RidgeErosion.SinTurns(turns) - Math.Sin(2.0 * Math.PI * turns)));
            cosine = Math.Max(cosine, Math.Abs(RidgeErosion.CosTurns(turns) - Math.Cos(2.0 * Math.PI * turns)));
        }

        return (sine, cosine);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(100)]
    public void The_Sine_And_Cosine_Of_A_Turn_Keep_To_Two_Ten_Millionths_Of_The_Systems(int reach)
    {
        // The polynomials are within 6.7e-9 and 2.2e-10 of the sine and the cosine on the quarter
        // turn they are fitted to, and the rest is the float's own step, which the test measured
        // at 1.4e-7 at most up to a hundred turns.
        var (sine, cosine) = Error(reach);
        Assert.True(sine <= 2e-7 && cosine <= 2e-7, $"Within {reach} turns the sine is off by {sine} and the cosine by {cosine}.");
    }

    [Fact]
    public void The_Sine_And_Cosine_Hit_Their_Quarter_Turns_And_Are_Odd_And_Even()
    {
        Assert.Equal(0f, RidgeErosion.SinTurns(0f));
        Assert.Equal(1f, RidgeErosion.SinTurns(0.25f), 6);
        Assert.Equal(-1f, RidgeErosion.SinTurns(-0.25f), 6);
        Assert.Equal(0f, RidgeErosion.SinTurns(0.5f), 6);
        Assert.Equal(1f, RidgeErosion.CosTurns(0f), 6);
        Assert.Equal(-1f, RidgeErosion.CosTurns(0.5f), 6);
        for (var turns = 0.01f; turns < 3f; turns += 0.137f)
        {
            Assert.Equal(-RidgeErosion.SinTurns(turns), RidgeErosion.SinTurns(-turns));
            Assert.Equal(RidgeErosion.CosTurns(turns), RidgeErosion.CosTurns(-turns), 6);
        }
    }

    [Fact]
    public void The_Hash_Gives_The_Same_Point_For_A_Cell_And_Seed_And_Fills_The_Unit_Square()
    {
        Assert.Equal(RidgeErosion.Hash(3, -7, 0u), RidgeErosion.Hash(3, -7, 0u));
        Assert.NotEqual(RidgeErosion.Hash(3, -7, 0u), RidgeErosion.Hash(3, -7, 1u));
        Assert.NotEqual(RidgeErosion.Hash(3, -7, 0u), RidgeErosion.Hash(-7, 3, 0u));

        var (low, high, sumX, sumZ, count) = (1f, 0f, 0.0, 0.0, 0);
        for (var z = -50; z < 50; z++)
        {
            for (var x = -50; x < 50; x++)
            {
                var (hx, hz) = RidgeErosion.Hash(x, z, 0u);
                low = MathF.Min(low, MathF.Min(hx, hz));
                high = MathF.Max(high, MathF.Max(hx, hz));
                (sumX, sumZ, count) = (sumX + hx, sumZ + hz, count + 1);
            }
        }

        Assert.InRange(low, 0f, 0.01f);
        Assert.InRange(high, 0.99f, 1f);
        Assert.InRange(sumX / count, 0.48, 0.52);
        Assert.InRange(sumZ / count, 0.48, 0.52);

        // The values the shader's integers give, found apart from this code by the same steps in
        // Python's unbounded integers masked to 32 bits and rounded to a float at the end.
        Assert.Equal((0.313224732875824f, 0.03603918105363846f), RidgeErosion.Hash(1, 2, 0u));
        Assert.Equal((0.30168616771698f, 0.13958674669265747f), RidgeErosion.Hash(-3, 7, 5u));
    }

    [Fact]
    public void Flat_Ground_Is_Raised_By_About_A_Strength_And_Steep_Ground_By_Less()
    {
        var (flat, steep) = (new Heightfield(129, 129, 1f), Ramp(2f));
        var step = new RidgeErosion(16f, 1f, 1);
        step.Apply(flat);
        step.Apply(steep);

        // The sum of the nine weights over a flat cell is the integral of the square of one less
        // the squared distance over a disc of one, pi over three, a little over one.
        var meanFlat = flat.Heights.Average();
        Assert.InRange(meanFlat, 0.95f, 1.15f);
        var meanSteep = 0.0;
        for (var row = 0; row < 129; row++)
        {
            for (var column = 0; column < 129; column++) meanSteep += steep[column, row] - column * 2f;
        }

        meanSteep /= 129 * 129;
        Assert.True(meanSteep < meanFlat * 0.7, $"Steep ground rose {meanSteep} against flat's {meanFlat}.");
    }

    [Fact]
    public void The_Ridges_Run_Down_The_Slope_Changing_Across_It()
    {
        var field = Ramp();
        var before = field.Copy();
        new RidgeErosion(16f, 1f, 1, stripes: 3f).Apply(field);

        // What the step added, which changes by more from row to row, across the slope, than from
        // column to column, along it, where the stripes run.
        float Added(int column, int row) => field[column, row] - before[column, row];
        var (along, across) = (0.0, 0.0);
        for (var row = 1; row < 128; row++)
        {
            for (var column = 1; column < 128; column++)
            {
                along += Math.Abs(Added(column + 1, row) - Added(column, row));
                across += Math.Abs(Added(column, row + 1) - Added(column, row));
            }
        }

        Assert.True(across > along * 2.0, $"Across the slope {across} against along it {along}.");
    }

    [Fact]
    public void A_Finer_Octave_Turns_The_Slope_The_Coarser_One_Left_And_Adds_Its_Own_Detail()
    {
        var one = Ramp();
        var three = Ramp();
        new RidgeErosion(16f, 1f, 1).Apply(one);
        new RidgeErosion(16f, 1f, 3).Apply(three);

        Assert.NotEqual(one.Heights, three.Heights);
        Assert.True(Roughness(three) > Roughness(one) * 1.2f, "Three octaves are no rougher than one.");
    }

    // The mean change between neighbors across a row, after the slope's own change is taken out.
    private static float Roughness(Heightfield field)
    {
        var sum = 0f;
        for (var row = 0; row < field.Rows; row++)
        {
            for (var column = 0; column < field.Columns - 2; column++)
            {
                sum += MathF.Abs(field[column + 2, row] - 2f * field[column + 1, row] + field[column, row]);
            }
        }

        return sum / (field.Rows * (field.Columns - 2));
    }

    [Fact]
    public void The_Seed_Gives_Other_Ridges_And_The_Same_Seed_The_Same_Heights()
    {
        Heightfield Build(int seed)
        {
            var field = Ramp();
            new RidgeErosion(12f, 0.8f, 3, seed).Apply(field);
            return field;
        }

        Assert.Equal(Build(4).Heights, Build(4).Heights);
        Assert.NotEqual(Build(4).Heights, Build(5).Heights);
    }

    [Fact]
    public void The_Rows_Run_On_Any_Number_Of_Threads_With_The_Bits_Of_One()
    {
        var ground = new Recipe(257, 193, 1f, [new Noise(7, 50f, 6, 5f), new Stamp(StampShape.Cone, Vector2.Zero, 40f, 50f)]).Build();
        var (one, eight) = (ground.Copy(), ground.Copy());
        var options = new BuildOptions(threads: 8);
        var step = new RidgeErosion(9f, 0.6f, 4, 3);
        step.Apply(one, BuildContext.Alone);
        step.Apply(eight, new BuildContext(null, options));

        Assert.True(options.SharedRows > 0, "The ridge erosion handed no rows to the threads.");
        Assert.Equal(one.Heights, eight.Heights);
    }

    [Fact]
    public void A_Recipe_With_It_Gives_The_Pinned_Heights_On_Every_System()
    {
        var recipe = new Recipe(193, 161, 1f,
        [
            new Noise(11, 60f, 5, 12f),
            new Stamp(StampShape.Dome, new(10f, -5f), 50f, 25f),
            new RidgeErosion(8f, 0.5f, 4, 2),
        ]);

        Assert.Equal(PinnedRecipe, Fields.Hash(recipe.Build()));
    }

    private const ulong PinnedRecipe = 656374726743497382ul;

    [Fact]
    public void A_Number_Out_Of_Its_Range_Is_Refused_By_Name()
    {
        Assert.Throws<ArgumentOutOfRangeException>("Scale", () => new RidgeErosion(0f, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Scale", () => new RidgeErosion(float.NaN, 1f));
        Assert.Throws<ArgumentOutOfRangeException>("Strength", () => new RidgeErosion(1f, -1f));
        Assert.Throws<ArgumentOutOfRangeException>("Octaves", () => new RidgeErosion(1f, 1f, 0));
        Assert.Throws<ArgumentOutOfRangeException>("Octaves", () => new RidgeErosion(1f, 1f, 17));
        Assert.Throws<ArgumentOutOfRangeException>("Stripes", () => new RidgeErosion(1f, 1f, stripes: -1f));
        Assert.Throws<ArgumentOutOfRangeException>("Stripes", () => new RidgeErosion(1f, 1f, stripes: 65f));
        Assert.Throws<ArgumentOutOfRangeException>("Gain", () => new RidgeErosion(1f, 1f, gain: 0f));
        Assert.Throws<ArgumentOutOfRangeException>("Gain", () => new RidgeErosion(1f, 1f, gain: 1.5f));
        Assert.Throws<ArgumentOutOfRangeException>("Lacunarity", () => new RidgeErosion(1f, 1f, lacunarity: 0.5f));
        Assert.Throws<ArgumentOutOfRangeException>("Lacunarity", () => new RidgeErosion(1f, 1f, lacunarity: 5f));
    }

    [Fact]
    public void It_Reads_One_Point_Away_So_A_Recipe_Of_It_Builds_In_Tiles_And_Round_Trips_As_Json()
    {
        var recipe = new Recipe(65, 65, 1f, [new Noise(1, 10f, 3, 4f), new RidgeErosion(5f, 0.2f)]);
        Assert.True(recipe.CanTile);
        Assert.Equal(1, recipe.Steps[1].Reach);

        using var stream = new MemoryStream();
        recipe.Write(stream);
        Assert.Contains("\"ridgeErosion\"", System.Text.Encoding.UTF8.GetString(stream.ToArray()));
        stream.Position = 0;
        Assert.Equal(recipe.Steps, Recipe.Read(stream).Steps);
    }
}
