using System.Collections.ObjectModel;
using System.Numerics;

namespace Landscape;

/// <summary>
/// A pass of a hand over the ground kept as a step, a path of points across the ground with a
/// radius, a falloff and a strength, which raises the ground, lowers it, presses it flat to a
/// height or smooths it along the path.
/// </summary>
/// <remarks>
/// A stroke is a step like a stamp, so it lands where it stands in the recipe, a builder rebuilds
/// from the first step that changed, and a recipe read back from its JSON builds the same bits. The
/// module gives the step and its application alone. Where the path comes from, a pointer, a pen or
/// a script, and how a host shows the brush, is the host's. A point of the ground is weighed by its
/// distance from the nearest part of the path, the segments between its points and a round cap at
/// each end, whole within the radius less the falloff's share of it and falling by Hermite's smooth
/// step to nothing at the radius, so a path that doubles back or crosses itself touches a point
/// once and never twice. Every effect reads the ground as the steps before the stroke left it, so
/// the result does not depend on the order the points are visited in.
/// </remarks>
public sealed record Stroke : LandscapeStep
{
    /// <summary>A stroke of an effect along a path.</summary>
    /// <param name="effect">What the stroke does to the ground.</param>
    /// <param name="path">
    /// The points it passes through in order, X in X and Z in Y, about the field's middle, one for
    /// a dab and more for the segments between them. The stroke keeps a copy.
    /// </param>
    /// <param name="radius">How far from the path a point is touched, in meters.</param>
    /// <param name="falloff">
    /// The share of the radius, from nothing up to one, over which the touch fades, nothing for a
    /// hard edge and one for a fade from the path itself.
    /// </param>
    /// <param name="strength">
    /// A raise's or lower's meters at a whole weight, and a flatten's or smooth's share of the way
    /// to its target, a share of one or more reaching it.
    /// </param>
    /// <param name="height">
    /// The height a flatten draws the ground to, in meters, which no other effect reads.
    /// </param>
    /// <exception cref="ArgumentNullException">The path is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The effect is not one the module has, the path holds no point or a point that is not
    /// finite, the radius or the strength is not a finite number above zero, the falloff is not
    /// from nothing up to one, or the height is not finite.
    /// </exception>
    public Stroke(StrokeEffect effect, IReadOnlyList<Vector2> path, float radius, float falloff, float strength, float height = 0f)
    {
        Effect = effect;
        Path = path;
        Radius = radius;
        Falloff = falloff;
        Strength = strength;
        Height = height;
    }

    /// <summary>What the stroke does to the ground.</summary>
    public StrokeEffect Effect
    {
        get;
        init => field = Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(nameof(Effect), value, "A stroke's effect is one the module has.");
    }

    /// <summary>
    /// The points the stroke passes through in order, X in X and Z in Y, about the field's middle.
    /// </summary>
    public IReadOnlyList<Vector2> Path
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value, nameof(Path));
            if (value.Count == 0) throw new ArgumentOutOfRangeException(nameof(Path), value, "A stroke's path holds a point or more.");
            var points = new Vector2[value.Count];
            for (var i = 0; i < points.Length; i++)
            {
                points[i] = float.IsFinite(value[i].X) && float.IsFinite(value[i].Y) ? value[i] : throw new ArgumentOutOfRangeException(nameof(Path), value[i], "A stroke's points are finite.");
            }

            field = new ReadOnlyCollection<Vector2>(points);
        }
    }

    /// <summary>How far from the path a point is touched, in meters.</summary>
    public float Radius
    {
        get;
        init => field = value > 0f && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Radius), value, "A stroke's radius is a finite number of meters above zero.");
    }

    /// <summary>
    /// The share of the radius, from nothing up to one, over which the touch fades.
    /// </summary>
    public float Falloff
    {
        get;
        init => field = value is >= 0f and <= 1f ? value : throw new ArgumentOutOfRangeException(nameof(Falloff), value, "A stroke's falloff is from nothing up to one.");
    }

    /// <summary>
    /// A raise's or lower's meters at a whole weight, and a flatten's or smooth's share of the way
    /// to its target.
    /// </summary>
    public float Strength
    {
        get;
        init => field = value > 0f && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Strength), value, "A stroke's strength is a finite number above zero.");
    }

    /// <summary>
    /// The height a flatten draws the ground to, in meters, which no other effect reads.
    /// </summary>
    public float Height
    {
        get;
        init => field = float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Height), value, "A stroke's height is finite.");
    }

    /// <summary>The weight of a point a distance from the path, from nothing to one.</summary>
    /// <param name="distance">
    /// How far the point lies from the path's nearest part, in meters.
    /// </param>
    public float Weight(float distance)
    {
        if (!(distance < Radius)) return 0f;
        var inner = Radius * (1f - Falloff);
        if (distance <= inner) return 1f;
        var t = (distance - inner) / (Radius - inner);
        return 1f - t * t * (3f - 2f * t);
    }

    /// <summary>Whether two strokes do the same along the same path, point for point.</summary>
    /// <param name="other">The other stroke.</param>
    public bool Equals(Stroke? other) =>
        other is not null && Effect == other.Effect && Radius.Equals(other.Radius) && Falloff.Equals(other.Falloff)
        && Strength.Equals(other.Strength) && Height.Equals(other.Height) && Path.SequenceEqual(other.Path);

    /// <summary>A hash of the effect, the numbers and the path, equal for equal strokes.</summary>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Effect);
        hash.Add(Radius);
        hash.Add(Falloff);
        hash.Add(Strength);
        hash.Add(Height);
        foreach (var point in Path) hash.Add(point);
        return hash.ToHashCode();
    }

    internal override void Apply(Heightfield field, BuildContext context)
    {
        var (columns, rows, heights, spacing) = (field.Columns, field.Rows, field.Heights, field.Spacing);
        var middleZ = (rows - 1) * 0.5f;
        var (least, most) = (new Vector2(float.PositiveInfinity), new Vector2(float.NegativeInfinity));
        foreach (var point in Path)
        {
            least = Vector2.Min(least, point);
            most = Vector2.Max(most, point);
        }

        // The rows the path's box, grown by the radius, reaches, so a short stroke on a large field
        // visits the rows it touches alone.
        var reach = Radius / spacing;
        var firstRow = Cell(least.Y / spacing + middleZ - reach, rows, MathF.Floor);
        var lastRow = Cell(most.Y / spacing + middleZ + reach, rows, MathF.Ceiling);

        // A smooth reads the blur the ground has before the stroke, along X into a copy over the
        // rows it needs and down Z as it is applied, as a pass of the Smoothing step does.
        float[]? across = null;
        if (Effect == StrokeEffect.Smooth)
        {
            across = new float[heights.Length];
            context.Options.Rows(Math.Max(firstRow - 1, 0), Math.Min(lastRow + 1, rows - 1), row =>
            {
                for (var column = 0; column < columns; column++)
                {
                    var left = heights[row * columns + Math.Max(column - 1, 0)];
                    var right = heights[row * columns + Math.Min(column + 1, columns - 1)];
                    across[row * columns + column] = (left + 2f * heights[row * columns + column] + right) * 0.25f;
                }
            });
        }

        context.Options.Rows(firstRow, lastRow, row =>
        {
            var near = Nearest(field, row);
            for (var column = 0; column < columns; column++)
            {
                var weight = Weight(MathF.Sqrt(near[column]));
                if (weight == 0f) continue;
                var at = row * columns + column;
                var share = MathF.Min(Strength * weight, 1f);
                heights[at] = Effect switch
                {
                    StrokeEffect.Raise => heights[at] + Strength * weight,
                    StrokeEffect.Lower => heights[at] - Strength * weight,
                    StrokeEffect.Flatten => Toward(heights[at], Height, share),
                    _ => Toward(heights[at], Blurred(across!, row, column, rows, columns), share),
                };
            }
        });
    }

    // A height drawn a share of the way to a target, the target itself at a whole share so that
    // the rounding of a difference never leaves a flattened point a hair off its height.
    private static float Toward(float height, float target, float share) =>
        share >= 1f ? target : height + (target - height) * share;

    private static float Blurred(float[] across, int row, int column, int rows, int columns)
    {
        var back = across[Math.Max(row - 1, 0) * columns + column];
        var front = across[Math.Min(row + 1, rows - 1) * columns + column];
        return (back + 2f * across[row * columns + column] + front) * 0.25f;
    }

    // The cell a place in cells lies at, held to the field so that a path far off it, or a place
    // too large for an integer, ends at the edge and touches nothing.
    private static int Cell(float place, int count, Func<float, float> round) =>
        (int)Math.Clamp(float.IsNaN(place) ? 0f : round(place), 0f, count - 1);

    // The squares of every point of a row's distance to the nearest part of the path, infinite
    // where the path's segments, each grown by the radius, do not reach. Only sums, products,
    // quotients and the floor and ceiling of cells are used, so the same bits come out on every
    // system and at any thread count.
    private float[] Nearest(Heightfield field, int row)
    {
        var (columns, spacing) = (field.Columns, field.Spacing);
        var middleX = (columns - 1) * 0.5f;
        var z = (row - (field.Rows - 1) * 0.5f) * spacing;
        var near = new float[columns];
        Array.Fill(near, float.PositiveInfinity);
        for (var i = 0; i < Math.Max(Path.Count - 1, 1); i++)
        {
            var a = Path[i];
            var b = Path[Math.Min(i + 1, Path.Count - 1)];
            if (z < MathF.Min(a.Y, b.Y) - Radius || z > MathF.Max(a.Y, b.Y) + Radius) continue;
            var (alongX, alongZ) = (b.X - a.X, b.Y - a.Y);
            var length = alongX * alongX + alongZ * alongZ;
            var first = Cell((MathF.Min(a.X, b.X) - Radius) / spacing + middleX, columns, MathF.Floor);
            var last = Cell((MathF.Max(a.X, b.X) + Radius) / spacing + middleX, columns, MathF.Ceiling);
            for (var column = first; column <= last; column++)
            {
                var (fromX, fromZ) = ((column - middleX) * spacing - a.X, z - a.Y);
                var t = length > 0f ? Math.Clamp((fromX * alongX + fromZ * alongZ) / length, 0f, 1f) : 0f;
                var (offX, offZ) = (fromX - alongX * t, fromZ - alongZ * t);
                near[column] = MathF.Min(near[column], offX * offX + offZ * offZ);
            }
        }

        return near;
    }
}
