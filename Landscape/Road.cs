using System.Numerics;

namespace Landscape;

/// <summary>
/// A road laid along a path, a flattened bed that follows the ground as closely as a grade allows,
/// cut into the slope it crosses and filled below it, with shoulders that grade back to the ground.
/// </summary>
/// <remarks>
/// The floor at the path's first point is the ground there. Each point after it takes the ground's
/// height there where that keeps within the grade of the point before, and otherwise the nearest
/// height that does, a rise or fall of the grade times the distance between them, so a road crosses
/// a hill at a slope a vehicle could climb and cuts or fills the ground to its floor where the
/// ground is steeper. The floor is level across the width, so a road across a flank is cut into the
/// slope on the uphill side and built out on the downhill one, and the bank is its shoulder.
/// </remarks>
public sealed record Road : Bed
{
    /// <summary>A road's bed along a path.</summary>
    /// <param name="path">
    /// The points it runs through in order, X in X and Z in Y, about the field's middle. The step
    /// keeps a copy.
    /// </param>
    /// <param name="width">How wide the road is across the path, in meters.</param>
    /// <param name="bank">
    /// How far beyond the road's edge the shoulder grades back to the ground, in meters.
    /// </param>
    /// <param name="grade">
    /// The steepest slope the road runs at along the path, a rise over a run.
    /// </param>
    /// <exception cref="ArgumentNullException">The path is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The path holds no point or a point that is not finite, the width or the grade is not a
    /// finite number above zero, or the bank is not a finite number from nothing up.
    /// </exception>
    public Road(IReadOnlyList<Vector2> path, float width, float bank, float grade) : base(path, width, bank)
    {
        Grade = grade;
    }

    /// <summary>The steepest slope the road runs at along the path, a rise over a run.</summary>
    public float Grade
    {
        get;
        init => field = value > 0f && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Grade), value, "A road's grade is a finite number above zero.");
    }

    internal override float[] Floor(float[] ground)
    {
        var floor = new float[ground.Length];
        for (var i = 0; i < floor.Length; i++)
        {
            if (i == 0)
            {
                floor[i] = ground[i];
                continue;
            }

            var step = Grade * Vector2.Distance(Path[i - 1], Path[i]);
            floor[i] = Math.Clamp(ground[i], floor[i - 1] - step, floor[i - 1] + step);
        }

        return floor;
    }

    /// <summary>Whether two roads are laid the same along the same path, point for point.</summary>
    /// <param name="other">The other road.</param>
    public bool Equals(Road? other) => other is not null && Grade.Equals(other.Grade) && SameBed(other);

    /// <summary>A hash of the numbers and the path, equal for equal roads.</summary>
    public override int GetHashCode()
    {
        var hash = BedHash();
        hash.Add(Grade);
        return hash.ToHashCode();
    }
}
