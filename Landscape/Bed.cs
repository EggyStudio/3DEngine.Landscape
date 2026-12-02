using System.Collections.ObjectModel;
using System.Numerics;

namespace Landscape;

/// <summary>
/// A bed cut along a path across the ground, a floor of a given height at each point of the path
/// that the ground between the path and its banks is drawn to, kept as a step like a stamp.
/// </summary>
/// <remarks>
/// <para>
/// A bed follows the ground where a <see cref="Stroke"/> does not. A stroke raises, lowers or
/// flattens by a number the host gives, where a bed reads the ground along its path as the steps
/// before it left it and works out a floor from that, which a <see cref="River"/> lets only fall
/// and a <see cref="Road"/> holds to a grade. A point within half the width of the path is put on
/// the floor of the nearest part of the path, the floor between two points of the path being the
/// line between theirs, and past that the ground comes back to its own height over the bank by
/// Hermite's smooth step, so a bed is level across its width and its banks are as long as the
/// bank is. The floor is a height, so where the ground stands below it the bed fills to it.
/// </para>
/// <para>
/// The floor is worked out once, from the ground at the points of the path alone, before any point
/// is changed, so the result does not depend on the order the points are visited in and a path that
/// doubles back or crosses itself touches a point once. A path is as fine as its points are, so a
/// host places them about as often as the field's spacing for the floor to follow the ground
/// closely.
/// </para>
/// </remarks>
public abstract record Bed : LandscapeStep
{
    private protected Bed(IReadOnlyList<Vector2> path, float width, float bank)
    {
        Path = path;
        Width = width;
        Bank = bank;
    }

    /// <summary>
    /// The points the bed passes through in order, X in X and Z in Y, about the field's middle.
    /// </summary>
    public IReadOnlyList<Vector2> Path
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value, nameof(Path));
            if (value.Count == 0) throw new ArgumentOutOfRangeException(nameof(Path), value, "A bed's path holds a point or more.");
            var points = new Vector2[value.Count];
            for (var i = 0; i < points.Length; i++)
            {
                points[i] = float.IsFinite(value[i].X) && float.IsFinite(value[i].Y) ? value[i] : throw new ArgumentOutOfRangeException(nameof(Path), value[i], "A bed's points are finite.");
            }

            field = new ReadOnlyCollection<Vector2>(points);
        }
    }

    /// <summary>How wide the floor is across the path, in meters.</summary>
    public float Width
    {
        get;
        init => field = value > 0f && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Width), value, "A bed's width is a finite number of meters above zero.");
    }

    /// <summary>
    /// How far beyond the floor's edge the ground comes back to its own height, in meters, nothing
    /// for a wall.
    /// </summary>
    public float Bank
    {
        get;
        init => field = value >= 0f && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Bank), value, "A bed's bank is a finite number of meters from nothing up.");
    }

    /// <summary>The floor's height at each point of the path, in meters, from the ground.</summary>
    /// <param name="ground">The ground's height at each point of the path.</param>
    internal abstract float[] Floor(float[] ground);

    /// <summary>The weight of a point a distance from the path, from nothing to one.</summary>
    /// <param name="distance">
    /// How far the point lies from the path's nearest part, in meters.
    /// </param>
    public float Weight(float distance)
    {
        var half = Width * 0.5f;
        if (distance <= half) return 1f;
        if (!(distance < half + Bank)) return 0f;
        var t = (distance - half) / Bank;
        return 1f - t * t * (3f - 2f * t);
    }

    /// <summary>The floor's height at each point of the path over a field, in meters.</summary>
    /// <param name="field">The ground the bed would be cut into.</param>
    /// <exception cref="ArgumentNullException">The field is null.</exception>
    public IReadOnlyList<float> Profile(Heightfield field)
    {
        ArgumentNullException.ThrowIfNull(field);
        var ground = new float[Path.Count];
        for (var i = 0; i < ground.Length; i++) ground[i] = field.Height(Path[i]);
        return new ReadOnlyCollection<float>(Floor(ground));
    }

    private protected bool SameBed(Bed other) =>
        Width.Equals(other.Width) && Bank.Equals(other.Bank) && Path.SequenceEqual(other.Path);

    private protected HashCode BedHash()
    {
        var hash = new HashCode();
        hash.Add(Width);
        hash.Add(Bank);
        foreach (var point in Path) hash.Add(point);
        return hash;
    }

    // The floor follows the ground at every point of the path and, for a river, the lowest of it so
    // far, wherever on the field those lie, so no part of the field is built alone.
    internal override int? Reach => null;

    internal override void Apply(Heightfield field, BuildContext context)
    {
        var (columns, rows, heights, spacing) = (field.Columns, field.Rows, field.Heights, field.Spacing);
        var middleZ = (rows - 1) * 0.5f;
        var floor = Profile(field);
        var (least, most) = (new Vector2(float.PositiveInfinity), new Vector2(float.NegativeInfinity));
        foreach (var point in Path)
        {
            least = Vector2.Min(least, point);
            most = Vector2.Max(most, point);
        }

        // The rows the path's box, grown by the floor's half width and the bank, reaches.
        var radius = Width * 0.5f + Bank;
        var reach = radius / spacing;
        var firstRow = PathReach.Cell(least.Y / spacing + middleZ - reach, rows, MathF.Floor);
        var lastRow = PathReach.Cell(most.Y / spacing + middleZ + reach, rows, MathF.Ceiling);

        context.Options.Rows(firstRow, lastRow, row =>
        {
            var (near, along) = PathReach.Row(field, Path, radius, row);
            for (var column = 0; column < columns; column++)
            {
                var weight = Weight(MathF.Sqrt(near[column]));
                if (weight == 0f) continue;
                var segment = Math.Min((int)along[column], Math.Max(Path.Count - 2, 0));
                var share = along[column] - segment;
                var next = Math.Min(segment + 1, Path.Count - 1);
                var bed = floor[segment] + (floor[next] - floor[segment]) * share;
                var at = row * columns + column;
                heights[at] = weight >= 1f ? bed : heights[at] + (bed - heights[at]) * weight;
            }
        });
    }
}
