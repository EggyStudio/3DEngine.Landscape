using System.Numerics;

namespace Landscape;

/// <summary>
/// Places for a planting over a rectangle of ground, one in each square cell of a grid, moved off
/// the cell's middle by a draw from a seed so that no two lie nearer than a least spacing.
/// </summary>
/// <remarks>
/// <para>
/// A place may move from its cell's middle by half of what the cell has over the least spacing,
/// each way along each axis. Two places in cells that touch then stand at least the least spacing
/// apart, along an axis by the sum of those moves and across a corner by more, and places in cells
/// further off stand further, so the spacing holds without a place looking at any other. That is
/// also what makes a place the same in every engine and under any order of work, since it hangs on
/// the seed and its own cell alone, drawn from the module's generator by integer steps.
/// </para>
/// <para>
/// A cell whose place falls outside the rectangle gives none, so the rectangle's edge is a cut and
/// a forest over two rectangles that meet, drawn from one seed with the same cell, has the places
/// it would have had over their union only where the cells line up. The places are at the height
/// zero, which <see cref="Placement.Keep"/> replaces with the ground's.
/// </para>
/// </remarks>
public static class Scatter
{
    /// <summary>The places of a rectangle, a seed each, in the order of its rows.</summary>
    /// <param name="min">The rectangle's corner of least X and least Z, in meters.</param>
    /// <param name="max">The rectangle's corner of greatest X and greatest Z, in meters.</param>
    /// <param name="cell">The width of a cell, in meters, which is a place for each.</param>
    /// <param name="least">
    /// The least distance between two places, in meters, from nothing up to the cell's width, the
    /// width itself putting every place at its cell's middle.
    /// </param>
    /// <param name="seed">The seed the places are drawn from.</param>
    /// <returns>
    /// The places, each with a seed of its own for <see cref="Placement.Keep"/> to draw its chance
    /// and its size and its yaw from.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The corners are not finite or do not enclose an area, the cell is not above nothing and
    /// finite, the least spacing is not from nothing up to the cell, or the cells number over
    /// sixteen million.
    /// </exception>
    public static IReadOnlyList<(Vector3 Place, uint Seed)> Places(Vector2 min, Vector2 max, float cell, float least, uint seed)
    {
        if (!float.IsFinite(min.X) || !float.IsFinite(min.Y)) throw new ArgumentOutOfRangeException(nameof(min), min, "The corner is not finite.");
        if (!float.IsFinite(max.X) || !float.IsFinite(max.Y) || max.X <= min.X || max.Y <= min.Y)
            throw new ArgumentOutOfRangeException(nameof(max), max, "The corners must enclose an area.");
        if (!float.IsFinite(cell) || cell <= 0f) throw new ArgumentOutOfRangeException(nameof(cell), cell, "The cell must be above nothing and finite.");
        if (!(least >= 0f && least <= cell)) throw new ArgumentOutOfRangeException(nameof(least), least, "The least spacing must lie from nothing up to the cell.");

        var (columns, rows) = ((long)MathF.Ceiling((max.X - min.X) / cell), (long)MathF.Ceiling((max.Y - min.Y) / cell));
        if (columns * rows > 16_777_216) throw new ArgumentOutOfRangeException(nameof(cell), cell, "The cells number over sixteen million.");

        var reach = (cell - least) * 0.5f;
        var places = new List<(Vector3, uint)>();
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var random = new Pcg(Mix(seed, column, row));
                var x = min.X + (column + 0.5f) * cell + (random.Unit() * 2f - 1f) * reach;
                var z = min.Y + (row + 0.5f) * cell + (random.Unit() * 2f - 1f) * reach;
                var own = random.Next();
                if (x < min.X || x >= max.X || z < min.Y || z >= max.Y) continue;
                places.Add((new Vector3(x, 0f, z), own));
            }
        }

        return places;
    }

    // The seed and a cell as one number whose bits do not follow theirs, by SplitMix64's steps, so
    // a cell's draws do not hang on its neighbors' and the generator's start is not near theirs.
    private static ulong Mix(uint seed, long column, long row)
    {
        var z = ((ulong)seed << 40) ^ ((ulong)row << 20) ^ (ulong)column;
        z += 0x9E3779B97F4A7C15ul;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9ul;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBul;
        return z ^ (z >> 31);
    }
}
