using System.Numerics;

namespace Landscape;

/// <summary>
/// A river bed cut along a path, whose floor lies a depth below the ground and never rises along
/// the way the path runs, so water put in at its first point runs out at its last.
/// </summary>
/// <remarks>
/// The floor at a point of the path is the lower of the floor before it and the ground there less
/// the depth, the first point's floor being the ground there less the depth. Where the ground
/// climbs along the path the floor holds its height and the bed deepens into the rise, which is a
/// cut, and where the ground falls the floor follows it at the depth. The bed's floor is level
/// across its width, so a river on a slope is cut on the uphill side and banked on the downhill
/// one, and the bank is what the ground comes back over. The path runs downstream, so a host that
/// has points the other way reverses them.
/// </remarks>
public sealed record River : Bed
{
    /// <summary>A river's bed along a path.</summary>
    /// <param name="path">
    /// The points it flows through in order, X in X and Z in Y, about the field's middle, from the
    /// source to the mouth. The step keeps a copy.
    /// </param>
    /// <param name="width">How wide the floor is across the path, in meters.</param>
    /// <param name="depth">How far below the ground the floor lies, in meters.</param>
    /// <param name="bank">
    /// How far beyond the floor's edge the ground comes back to its own height, in meters.
    /// </param>
    /// <exception cref="ArgumentNullException">The path is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The path holds no point or a point that is not finite, the width is not a finite number
    /// above zero, or the depth or the bank is not a finite number from nothing up.
    /// </exception>
    public River(IReadOnlyList<Vector2> path, float width, float depth, float bank) : base(path, width, bank)
    {
        Depth = depth;
    }

    /// <summary>How far below the ground the floor lies at the most, in meters.</summary>
    public float Depth
    {
        get;
        init => field = value >= 0f && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Depth), value, "A river's depth is a finite number of meters from nothing up.");
    }

    internal override float[] Floor(float[] ground)
    {
        var floor = new float[ground.Length];
        for (var i = 0; i < floor.Length; i++)
        {
            var level = ground[i] - Depth;
            floor[i] = i == 0 ? level : MathF.Min(floor[i - 1], level);
        }

        return floor;
    }

    /// <summary>Whether two rivers cut the same along the same path, point for point.</summary>
    /// <param name="other">The other river.</param>
    public bool Equals(River? other) => other is not null && Depth.Equals(other.Depth) && SameBed(other);

    /// <summary>A hash of the numbers and the path, equal for equal rivers.</summary>
    public override int GetHashCode()
    {
        var hash = BedHash();
        hash.Add(Depth);
        return hash.ToHashCode();
    }
}
