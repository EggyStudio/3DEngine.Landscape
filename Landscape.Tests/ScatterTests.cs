using System.Numerics;
using Xunit;

namespace Landscape.Tests;

public class ScatterTests
{
    // The places over a square 96 m across from the corner at minus 48 m, a cell 3 m wide and no
    // two nearer than 2.4 m, which leaves each a tenth of a cell's width to move by each way.
    private static IReadOnlyList<(Vector3 Place, uint Seed)> Forest(uint seed = 7) =>
        Scatter.Places(new(-48f, -48f), new(48f, 48f), 3f, 2.4f, seed);

    // FNV-1a over each place's X and Z bits and its seed, so two sets hash alike only where every
    // bit agrees.
    private static ulong Hash(IEnumerable<(Vector3 Place, uint Seed)> places)
    {
        var hash = 14695981039346656037ul;
        foreach (var (place, seed) in places)
        {
            foreach (var bits in new[] { (uint)BitConverter.SingleToInt32Bits(place.X), (uint)BitConverter.SingleToInt32Bits(place.Z), seed })
            {
                for (var shift = 0; shift < 32; shift += 8)
                {
                    hash ^= (bits >> shift) & 0xFF;
                    hash *= 1099511628211ul;
                }
            }
        }

        return hash;
    }

    // Read on Linux and held on Windows and macOS by the build workflow, as the other pins are.
    private const ulong PinnedForest = 15316634526610462755;

    [Fact]
    public void No_Two_Places_Stand_Nearer_Than_The_Least_Spacing()
    {
        var places = Forest();

        Assert.True(places.Count > 900);
        for (var a = 0; a < places.Count; a++)
        {
            for (var b = a + 1; b < places.Count; b++)
            {
                var gap = Vector2.Distance(new(places[a].Place.X, places[a].Place.Z), new(places[b].Place.X, places[b].Place.Z));
                Assert.True(gap >= 2.4f - 1e-4f, $"Places {a} and {b} stand {gap} m apart.");
            }
        }
    }

    [Fact]
    public void Every_Place_Lies_Inside_The_Rectangle_And_Moves_No_Further_Than_Its_Cell_Allows()
    {
        var places = Forest();

        Assert.All(places, place =>
        {
            Assert.InRange(place.Place.X, -48f, 48f);
            Assert.InRange(place.Place.Z, -48f, 48f);
            Assert.Equal(0f, place.Place.Y);
            var (column, row) = (MathF.Floor((place.Place.X + 48f) / 3f), MathF.Floor((place.Place.Z + 48f) / 3f));
            Assert.InRange(MathF.Abs(place.Place.X - (-48f + (column + 0.5f) * 3f)), 0f, 0.3f + 1e-4f);
            Assert.InRange(MathF.Abs(place.Place.Z - (-48f + (row + 0.5f) * 3f)), 0f, 0.3f + 1e-4f);
        });
    }

    [Fact]
    public void A_Least_Spacing_Of_A_Cells_Width_Puts_Every_Place_At_Its_Cells_Middle()
    {
        var places = Scatter.Places(new(0f, 0f), new(9f, 6f), 3f, 3f, 11);

        Assert.Equal(6, places.Count);
        Assert.Equal(
            [new Vector2(1.5f, 1.5f), new(4.5f, 1.5f), new(7.5f, 1.5f), new(1.5f, 4.5f), new(4.5f, 4.5f), new(7.5f, 4.5f)],
            places.Select(place => new Vector2(place.Place.X, place.Place.Z)));
    }

    [Fact]
    public void A_Seed_Gives_The_Same_Places_And_Another_Gives_Others()
    {
        Assert.Equal(Forest(), Forest());
        Assert.NotEqual(Hash(Forest(7)), Hash(Forest(8)));
    }

    [Fact]
    public void A_Place_Hangs_On_Its_Seed_And_Its_Cell_Alone()
    {
        var whole = Forest();
        var part = Scatter.Places(new(-48f, -48f), new(0f, 0f), 3f, 2.4f, 7);

        Assert.NotEmpty(part);
        Assert.All(part, place => Assert.Contains(place, whole));
    }

    [Fact]
    public void The_Places_Are_The_Same_On_Every_System()
    {
        Assert.Equal(PinnedForest, Hash(Forest()));
    }

    [Fact]
    public void A_Rectangle_Cell_Or_Spacing_That_Does_Not_Make_Sense_Is_Refused()
    {
        Assert.Equal("max", Assert.Throws<ArgumentOutOfRangeException>(() => Scatter.Places(new(0f, 0f), new(0f, 5f), 3f, 2f, 1)).ParamName);
        Assert.Equal("min", Assert.Throws<ArgumentOutOfRangeException>(() => Scatter.Places(new(float.NaN, 0f), new(5f, 5f), 3f, 2f, 1)).ParamName);
        Assert.Equal("cell", Assert.Throws<ArgumentOutOfRangeException>(() => Scatter.Places(new(0f, 0f), new(5f, 5f), 0f, 0f, 1)).ParamName);
        Assert.Equal("least", Assert.Throws<ArgumentOutOfRangeException>(() => Scatter.Places(new(0f, 0f), new(5f, 5f), 3f, 3.5f, 1)).ParamName);
        Assert.Equal("least", Assert.Throws<ArgumentOutOfRangeException>(() => Scatter.Places(new(0f, 0f), new(5f, 5f), 3f, -1f, 1)).ParamName);
        Assert.Equal("cell", Assert.Throws<ArgumentOutOfRangeException>(() => Scatter.Places(new(0f, 0f), new(1e6f, 1e6f), 1f, 1f, 1)).ParamName);
    }

    [Fact]
    public void A_Kept_Place_Has_A_Size_Between_The_Limits_And_A_Yaw_Within_A_Turn_From_Its_Seed()
    {
        var field = new Recipe(129, 129, 1f, [new Noise(9, 24f, 4, 1.5f)]).Build();
        var places = Scatter.Places(new(-60f, -60f), new(60f, 60f), 2f, 1.6f, 3);
        var kept = Placement.Keep(field, places, new PlacementRule(), leastSize: 0.6f, mostSize: 1.8f);

        Assert.Equal(places.Count, kept.Count);
        Assert.All(kept, planted =>
        {
            Assert.InRange(planted.Size, 0.6f, 1.8f);
            Assert.InRange(planted.Yaw, 0f, 2f * MathF.PI);
        });
        Assert.True(kept.Max(planted => planted.Size) > 1.7f && kept.Min(planted => planted.Size) < 0.7f);
        Assert.True(kept.Max(planted => planted.Yaw) > 6f && kept.Min(planted => planted.Yaw) < 0.3f);

        var reversed = Placement.Keep(field, places.Reverse(), new PlacementRule(), leastSize: 0.6f, mostSize: 1.8f);
        Assert.Equal(kept.OrderBy(planted => planted.Seed), reversed.OrderBy(planted => planted.Seed));
    }

    [Fact]
    public void A_Size_Range_That_Does_Not_Make_Sense_Is_Refused()
    {
        var field = new Recipe(33, 33, 1f, []).Build();

        Assert.Equal("leastSize", Assert.Throws<ArgumentOutOfRangeException>(() => Placement.Keep(field, [], new PlacementRule(), leastSize: 0f)).ParamName);
        Assert.Equal("mostSize", Assert.Throws<ArgumentOutOfRangeException>(() => Placement.Keep(field, [], new PlacementRule(), leastSize: 2f, mostSize: 1f)).ParamName);
    }
}
