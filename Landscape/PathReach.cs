using System.Numerics;

namespace Landscape;

// How near a path lies to each point of a row of a field, which the strokes and the beds weigh the
// ground by. Only sums, products, quotients and the floor and ceiling of cells are used, so the
// same bits come out on every system and at any thread count.
internal static class PathReach
{
    // The cell a place in cells lies at, held to the field so that a path far off it, or a place
    // too large for an integer, ends at the edge and touches nothing.
    internal static int Cell(float place, int count, Func<float, float> round) =>
        (int)Math.Clamp(float.IsNaN(place) ? 0f : round(place), 0f, count - 1);

    // The squares of every point of a row's distance to the nearest part of the path, infinite
    // where the path's segments, each grown by the radius, do not reach, and the place along the
    // path of the nearest part, the number of the segment's first point and the share of the way
    // to its next. Where two parts are as near as each other the earlier one is taken.
    internal static (float[] Near, float[] Along) Row(Heightfield field, IReadOnlyList<Vector2> path, float radius, int row)
    {
        // The places are the whole field's where the field is a window of one, so a tile's row is
        // reckoned from the same columns and rows its part of the whole's is.
        var (columns, spacing) = (field.Columns, field.Spacing);
        var middleX = (field.WholeColumns - 1) * 0.5f;
        var z = (field.FirstRow + row - (field.WholeRows - 1) * 0.5f) * spacing;
        var near = new float[columns];
        var along = new float[columns];
        Array.Fill(near, float.PositiveInfinity);
        for (var i = 0; i < Math.Max(path.Count - 1, 1); i++)
        {
            var a = path[i];
            var b = path[Math.Min(i + 1, path.Count - 1)];
            if (z < MathF.Min(a.Y, b.Y) - radius || z > MathF.Max(a.Y, b.Y) + radius) continue;
            var (alongX, alongZ) = (b.X - a.X, b.Y - a.Y);
            var length = alongX * alongX + alongZ * alongZ;
            var first = Math.Max(Cell((MathF.Min(a.X, b.X) - radius) / spacing + middleX, field.WholeColumns, MathF.Floor) - field.FirstColumn, 0);
            var last = Math.Min(Cell((MathF.Max(a.X, b.X) + radius) / spacing + middleX, field.WholeColumns, MathF.Ceiling) - field.FirstColumn, columns - 1);
            for (var column = first; column <= last; column++)
            {
                var (fromX, fromZ) = ((field.FirstColumn + column - middleX) * spacing - a.X, z - a.Y);
                var t = length > 0f ? Math.Clamp((fromX * alongX + fromZ * alongZ) / length, 0f, 1f) : 0f;
                var (offX, offZ) = (fromX - alongX * t, fromZ - alongZ * t);
                var gap = offX * offX + offZ * offZ;
                if (!(gap < near[column])) continue;
                near[column] = gap;
                along[column] = i + t;
            }
        }

        return (near, along);
    }
}
