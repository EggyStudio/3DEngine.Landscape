using System.Numerics;

namespace Landscape;

/// <summary>
/// The squares of a field to draw at each eye place, each at the coarseness its distance allows,
/// chosen by a quadtree whose levels' ranges come from the screen error a host will put up with.
/// </summary>
/// <remarks>
/// <para>
/// The leaves are the field's tiles, drawn at every point, and a node of each level above lays the
/// same grid of cells over twice the width, so a level costs the same to draw whatever it covers.
/// A node is drawn where its box lies at least as far from the eye as the range of the level below
/// it and is split into its four children where it lies nearer, so a ring of the ground about the
/// eye is drawn at each level. A range is the greater of the distance at which the next level's
/// error shows as the screen error and the one before it grown by twice a node's diagonal. The
/// error is the most in meters the level's grid stands off the field's points, and its share of a
/// screen's height grows as the eye nears, so the first reckoning keeps what a person sees to the
/// screen error and the second makes the two guarantees the morph needs. A node's neighbor is never
/// more than a level off, and a corner of a node at the edge it shares with a coarser one is moved
/// to the coarser one's grid by the distance alone, so no crack opens whichever way the eye lies.
/// </para>
/// <para>
/// The selection holds no camera and no engine's types. A host gives the eye in the field's axes
/// about its middle, with its height in Y, and the number of pixels a meter spans at a meter's
/// distance, <c>screenHeight / (2 * tan(fov / 2))</c>, which a host reckons from its camera, so the
/// module takes no tangent. The field's points a side must be a whole number of tiles
/// plus one. The ground a hole cuts is the host's to leave out of what it draws, as it is with a
/// tile. Every comparison is of sums, products and square roots of floats, so a selection comes out
/// the same on every system.
/// </para>
/// </remarks>
public sealed class LandscapeLod
{
    private readonly Heightfield _field;
    private readonly int _top;
    private readonly (int Columns, int Rows)[] _count;
    private readonly (Vector3 Low, Vector3 High, float Error)[][] _nodes;
    private readonly float[] _ranges;
    private readonly float[] _rangesSquared;
    private readonly float[] _morphStart;
    private readonly float _skirt;

    /// <summary>Reckons the levels of a field and the range of each from a screen error.</summary>
    /// <param name="field">The field to draw, which is kept and not changed.</param>
    /// <param name="screenError">
    /// The most in pixels a level's grid may stand off the ground where it is drawn.
    /// </param>
    /// <param name="focalPixels">
    /// How many pixels a meter spans at a meter's distance, the screen's height in pixels over
    /// twice the tangent of half the vertical field of view.
    /// </param>
    /// <param name="tileCells">
    /// How many cells a tile's side spans, as the geometry cuts them.
    /// </param>
    /// <param name="options">The threads the reckoning may use, as a build has them.</param>
    /// <exception cref="ArgumentNullException">The field is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The tile has no cell, or the screen error or the focal length is not a finite number above
    /// zero.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The field's cells along an axis are not a whole number of tiles.
    /// </exception>
    public LandscapeLod(Heightfield field, float screenError, float focalPixels, int tileCells = LandscapeGeometry.TileCells, BuildOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (tileCells < 1) throw new ArgumentOutOfRangeException(nameof(tileCells), tileCells, "A tile has a cell or more.");
        if (!(screenError > 0f) || !float.IsFinite(screenError)) throw new ArgumentOutOfRangeException(nameof(screenError), screenError, "The screen error is a finite number of pixels above zero.");
        if (!(focalPixels > 0f) || !float.IsFinite(focalPixels)) throw new ArgumentOutOfRangeException(nameof(focalPixels), focalPixels, "The focal length is a finite number of pixels above zero.");
        if ((field.Columns - 1) % tileCells != 0 || (field.Rows - 1) % tileCells != 0)
            throw new ArgumentException($"The field's {field.Columns - 1} by {field.Rows - 1} cells are not a whole number of tiles of {tileCells}.", nameof(field));
        options ??= BuildOptions.Default;
        _field = field;
        TileCells = tileCells;
        var (tilesX, tilesZ) = ((field.Columns - 1) / tileCells, (field.Rows - 1) / tileCells);
        var across = 0;
        while ((1 << across) < Math.Max(tilesX, tilesZ)) across++;
        _top = Math.Min(across, System.Numerics.BitOperations.TrailingZeroCount(tileCells));
        _count = new (int, int)[_top + 1];
        for (var level = 0; level <= _top; level++) _count[level] = (Ceil(tilesX, level), Ceil(tilesZ, level));

        _nodes = new (Vector3, Vector3, float)[_top + 1][];
        BuildLeaves(options, tilesX, tilesZ);
        for (var level = 1; level <= _top; level++) BuildLevel(level, options, tilesX, tilesZ);

        var worst = 0f;
        foreach (var level in _nodes)
        {
            foreach (var node in level) worst = MathF.Max(worst, node.Error);
        }

        _skirt = worst == 0f ? 0f : 2f * worst + 0.001f;

        _ranges = new float[_top + 1];
        _rangesSquared = new float[_top + 1];
        _morphStart = new float[_top + 1];
        var scale = focalPixels / screenError;
        var before = 0f;
        for (var level = 0; level < _top; level++)
        {
            var (size, rise, nextError) = (tileCells * (float)(1 << level) * field.Spacing, 0f, 0f);
            foreach (var node in _nodes[level]) rise = MathF.Max(rise, node.High.Y - node.Low.Y);
            foreach (var node in _nodes[level + 1]) nextError = MathF.Max(nextError, node.Error);
            var diagonal = MathF.Sqrt(2f * size * size + rise * rise);
            _ranges[level] = MathF.Max(nextError * scale, before + 2f * diagonal);
            _morphStart[level] = (_ranges[level] + before + diagonal) * 0.5f;
            before = _ranges[level];
        }

        _ranges[_top] = float.PositiveInfinity;
        _morphStart[_top] = float.PositiveInfinity;
        for (var level = 0; level <= _top; level++) _rangesSquared[level] = _ranges[level] * _ranges[level];
    }

    /// <summary>How many cells a tile's side spans, which each level's grid keeps.</summary>
    public int TileCells { get; }

    /// <summary>
    /// How many levels there are, from the tile drawn at every point to the coarsest.
    /// </summary>
    public int Levels => _top + 1;

    /// <summary>
    /// The distance in meters from the eye to a node's box at which each level gives way to the
    /// next, in the order of the levels, the coarsest level's infinite.
    /// </summary>
    public IReadOnlyList<float> Ranges => _ranges;

    /// <summary>
    /// How far in meters the skirt of a node hangs below the field's outer edge, nothing where
    /// every level lies on the field's points.
    /// </summary>
    /// <remarks>
    /// Twice the most any node's grid stands off the field's points, and a thousandth of a meter
    /// more for the rounding of the lines, as <see cref="LandscapeGeometry.SkirtDepth"/> reckons it
    /// for tiles at different steps. Within the field the morph closes every crack and no skirt
    /// hangs, so the skirt only hides the gap a neighboring field's grid, drawn at another level
    /// along the same edge, leaves, and the field's side seen from the ground.
    /// </remarks>
    public float Skirt => _skirt;

    /// <summary>
    /// The edges of a node that lie on the field's outer edge, where a skirt hangs.
    /// </summary>
    /// <param name="node">A node of this selection's levels.</param>
    /// <returns>The edges, none for a node wholly within the field.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The node's level, column or row is not one the field has.
    /// </exception>
    /// <remarks>
    /// A node's far edge counts as the field's where the node's span reaches the field's last
    /// tile, which holds for a node cut short as much as for a whole one.
    /// </remarks>
    public LandscapeEdges Outer(LandscapeNode node)
    {
        if (node.Level < 0 || node.Level > _top) throw new ArgumentOutOfRangeException(nameof(node), node.Level, "The node's level is one of the field's.");
        var (columns, rows) = _count[node.Level];
        if (node.Column < 0 || node.Column >= columns) throw new ArgumentOutOfRangeException(nameof(node), node.Column, "The node's column is one of its level's.");
        if (node.Row < 0 || node.Row >= rows) throw new ArgumentOutOfRangeException(nameof(node), node.Row, "The node's row is one of its level's.");
        var edges = LandscapeEdges.None;
        if (node.Column == 0) edges |= LandscapeEdges.LeastX;
        if (node.Column == columns - 1) edges |= LandscapeEdges.GreatestX;
        if (node.Row == 0) edges |= LandscapeEdges.LeastZ;
        if (node.Row == rows - 1) edges |= LandscapeEdges.GreatestZ;
        return edges;
    }

    /// <summary>
    /// The triangles of a node's grid with a skirt along each of the edges named, the one array
    /// every node of any level that lies on the same outer edges is drawn with.
    /// </summary>
    /// <param name="outer">
    /// The edges the skirt hangs from, as <see cref="Outer"/> gives them.
    /// </param>
    /// <returns>
    /// Indices into the corners, <see cref="Corners"/> of them, three to a triangle, shared and so
    /// not to be changed.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The edges are not some of the four.
    /// </exception>
    /// <remarks>
    /// The corners are the node's grid a row at a time, each row along X and the rows along Z,
    /// <c>TileCells + 1</c> a side, and after them a corner below each edge corner of each skirted
    /// edge, in the order of the least Z, the greatest Z, the least X and the greatest X, each
    /// along its own axis. A host places a skirt corner as the surface corner above it and lowers
    /// it by <see cref="Skirt"/>. The array is the same whatever the level, since a level lays
    /// the same grid over a wider square, so a host holds at most sixteen of them and a node
    /// within the field draws with the one that has no skirt.
    /// </remarks>
    public uint[] Indices(LandscapeEdges outer)
    {
        CheckEdges(outer);
        return LandscapeGeometry.Indices(TileCells + 1, TileCells + 1, outer);
    }

    /// <summary>
    /// How many corners a node's grid has with a skirt along the edges named.
    /// </summary>
    /// <param name="outer">
    /// The edges the skirt hangs from, as <see cref="Outer"/> gives them.
    /// </param>
    /// <returns>
    /// The corners of the grid and of the skirts, the count <see cref="Indices"/> reads.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The edges are not some of the four.
    /// </exception>
    public int Corners(LandscapeEdges outer)
    {
        CheckEdges(outer);
        return (TileCells + 1) * (TileCells + 1 + System.Numerics.BitOperations.PopCount((uint)outer));
    }

    private static void CheckEdges(LandscapeEdges outer)
    {
        if ((int)outer is < 0 or > 15) throw new ArgumentOutOfRangeException(nameof(outer), outer, "The edges are some of the four.");
    }

    /// <summary>
    /// Where a corner of a node is drawn along one axis, the place of its point in the field's grid
    /// moved toward the grid of the level above by how far the corner lies from the eye.
    /// </summary>
    /// <param name="place">
    /// The corner's column or its row in the field, a whole number a multiple of the node's
    /// <see cref="LandscapeNode.Step"/> from the node's first.
    /// </param>
    /// <param name="level">The node's level, from zero for a tile.</param>
    /// <param name="distance">
    /// How far in meters the eye lies from the corner's own point of the field, at its height,
    /// before the corner is moved.
    /// </param>
    /// <param name="start">The node's <see cref="LandscapeNode.MorphStart"/>.</param>
    /// <param name="end">The node's <see cref="LandscapeNode.MorphEnd"/>.</param>
    /// <returns>
    /// The column or the row to draw the corner at, a fraction of a point where it is partway. A
    /// host calls it for the column and for the row with the one distance, and reads the height
    /// from the field by interpolating between the four points about the two.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The level is not from zero to thirty, a number is not a number, or the start lies past the
    /// end.
    /// </exception>
    /// <remarks>
    /// <para>
    /// A corner at an odd place of the node's grid moves toward the even one before it along an
    /// axis, none of the way up to the start and all of it at the end, so a node's corners at the
    /// end of its range are the corners of its parent's grid exactly, and the node and its parent
    /// meet without a gap where the selection passes from one to the other. A corner at an even
    /// place stays where it is. The distance is that of the corner's own point and not of the place
    /// it moves to, so the two nodes that share a corner agree on how far it has moved. A node of
    /// the coarsest level has no end, and its corners never move.
    /// </para>
    /// <para>
    /// A host reads the field's height at the place by interpolating in the grid's own axes, linear
    /// along each, so the corner stays on the surface between the points it leaves. The module
    /// reads no height here, so the function is the one a vertex program copies line for line from
    /// the README, where its text stands beside this one's.
    /// </para>
    /// </remarks>
    public static float Morph(float place, int level, float distance, float start, float end)
    {
        if (level is < 0 or > 30) throw new ArgumentOutOfRangeException(nameof(level), level, "A level is from zero to thirty.");
        if (float.IsNaN(place) || float.IsNaN(distance) || float.IsNaN(start) || float.IsNaN(end))
            throw new ArgumentOutOfRangeException(nameof(distance), "A place, a distance and a range are numbers.");
        if (start > end) throw new ArgumentOutOfRangeException(nameof(start), start, "A morph starts before it ends.");

        // The lines to the return are the text the README gives, kept the same by a test.
        float step = 1 << level;
        float amount = end > start ? Math.Clamp((distance - start) / (end - start), 0f, 1f) : 0f;
        float cell = MathF.Floor(place / step);
        float odd = cell - 2f * MathF.Floor(cell * 0.5f);
        return place - odd * (step * amount);
    }

    /// <summary>
    /// The nodes to draw for an eye, those a frustum leaves in sight if one is given.
    /// </summary>
    /// <param name="eye">
    /// The eye's place in the field's axes about its middle, its height in Y.
    /// </param>
    /// <param name="frustum">
    /// The view's planes, which drop the nodes wholly outside them, or null for every node.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">The eye is not finite.</exception>
    /// <remarks>
    /// With no frustum the nodes cover the field exactly once, none over another and none missing.
    /// The order is the quadtree's, the nodes of a parent together, the same for the same eye.
    /// </remarks>
    public IReadOnlyList<LandscapeNode> Select(Vector3 eye, LandscapeFrustum? frustum = null)
    {
        var nodes = new List<LandscapeNode>();
        Select(eye, frustum, nodes);
        return nodes;
    }

    /// <summary>
    /// Fills a list with the nodes to draw for an eye, so a frame allocates none.
    /// </summary>
    /// <param name="eye">
    /// The eye's place in the field's axes about its middle, its height in Y.
    /// </param>
    /// <param name="frustum">
    /// The view's planes, which drop the nodes wholly outside them, or null for every node.
    /// </param>
    /// <param name="into">The list, which is emptied first.</param>
    /// <exception cref="ArgumentNullException">The list is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The eye is not finite.</exception>
    public void Select(Vector3 eye, LandscapeFrustum? frustum, List<LandscapeNode> into)
    {
        ArgumentNullException.ThrowIfNull(into);
        if (!float.IsFinite(eye.X + eye.Y + eye.Z)) throw new ArgumentOutOfRangeException(nameof(eye), eye, "The eye is a finite place.");
        into.Clear();
        var (columns, rows) = _count[_top];
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++) Visit(_top, column, row, eye, frustum, into);
        }
    }

    private void Visit(int level, int column, int row, Vector3 eye, LandscapeFrustum? frustum, List<LandscapeNode> into)
    {
        var (low, high, error) = _nodes[level][row * _count[level].Columns + column];
        if (frustum is not null && !frustum.Intersects(low, high)) return;
        if (level > 0 && Nearer(low, high, eye) < _rangesSquared[level - 1])
        {
            var (columns, rows) = _count[level - 1];
            for (var j = 0; j < 2; j++)
            {
                for (var i = 0; i < 2; i++)
                {
                    var (c, r) = (column * 2 + i, row * 2 + j);
                    if (c < columns && r < rows) Visit(level - 1, c, r, eye, frustum, into);
                }
            }

            return;
        }

        var span = TileCells << level;
        into.Add(new LandscapeNode(level, column, row, column * span, row * span, low, high, error, _morphStart[level], _ranges[level], Coarser(level, column, row, eye)));
    }

    // The edges whose neighbor is drawn a level coarser, found from the structure alone, so a node
    // the frustum drops still tells its neighbors what it would have been. A neighbor in the same
    // parent is never coarser, and one in another parent is exactly where that parent's square, a
    // level up, is not split by the range of this one's level.
    private LandscapeEdges Coarser(int level, int column, int row, Vector3 eye)
    {
        if (level == _top) return LandscapeEdges.None;
        var edges = LandscapeEdges.None;
        if (CoarserAcross(level, column, row, -1, 0, eye)) edges |= LandscapeEdges.LeastX;
        if (CoarserAcross(level, column, row, 1, 0, eye)) edges |= LandscapeEdges.GreatestX;
        if (CoarserAcross(level, column, row, 0, -1, eye)) edges |= LandscapeEdges.LeastZ;
        if (CoarserAcross(level, column, row, 0, 1, eye)) edges |= LandscapeEdges.GreatestZ;
        return edges;
    }

    private bool CoarserAcross(int level, int column, int row, int stepX, int stepZ, Vector3 eye)
    {
        var (c, r) = (column + stepX, row + stepZ);
        if (c < 0 || r < 0 || c >= _count[level].Columns || r >= _count[level].Rows) return false;
        if (c >> 1 == column >> 1 && r >> 1 == row >> 1) return false;
        var (low, high, _) = _nodes[level + 1][(r >> 1) * _count[level + 1].Columns + (c >> 1)];
        return Nearer(low, high, eye) >= _rangesSquared[level];
    }

    // The square of the distance from the eye to the nearest point of a box.
    private static float Nearer(Vector3 low, Vector3 high, Vector3 eye)
    {
        var x = MathF.Max(MathF.Max(low.X - eye.X, eye.X - high.X), 0f);
        var y = MathF.Max(MathF.Max(low.Y - eye.Y, eye.Y - high.Y), 0f);
        var z = MathF.Max(MathF.Max(low.Z - eye.Z, eye.Z - high.Z), 0f);
        return x * x + y * y + z * z;
    }

    private static int Ceil(int count, int level) => (count + (1 << level) - 1) >> level;

    private void BuildLeaves(BuildOptions options, int tilesX, int tilesZ)
    {
        var (field, tileCells) = (_field, TileCells);
        var leaves = new (Vector3, Vector3, float)[tilesX * tilesZ];
        options.Rows(0, tilesZ - 1, tz =>
        {
            for (var tx = 0; tx < tilesX; tx++)
            {
                var (first, last) = (tx * tileCells, tz * tileCells);
                var (low, high) = (float.PositiveInfinity, float.NegativeInfinity);
                for (var z = last; z <= last + tileCells; z++)
                {
                    for (var x = first; x <= first + tileCells; x++)
                    {
                        low = MathF.Min(low, field[x, z]);
                        high = MathF.Max(high, field[x, z]);
                    }
                }

                var (from, to) = (field.Place(first, last), field.Place(first + tileCells, last + tileCells));
                leaves[tz * tilesX + tx] = (new Vector3(from.X, low, from.Y), new Vector3(to.X, high, to.Y), 0f);
            }
        });
        _nodes[0] = leaves;
    }

    private void BuildLevel(int level, BuildOptions options, int tilesX, int tilesZ)
    {
        var (columns, rows) = _count[level];
        var (below, belowColumns) = (_nodes[level - 1], _count[level - 1].Columns);
        var nodes = new (Vector3 Low, Vector3 High, float Error)[columns * rows];
        var step = 1 << level;
        options.Rows(0, rows - 1, row =>
        {
            for (var column = 0; column < columns; column++)
            {
                var (low, high) = (new Vector3(float.PositiveInfinity), new Vector3(float.NegativeInfinity));
                for (var j = 0; j < 2; j++)
                {
                    for (var i = 0; i < 2; i++)
                    {
                        var (c, r) = (column * 2 + i, row * 2 + j);
                        if (c >= _count[level - 1].Columns || r >= _count[level - 1].Rows) continue;
                        var child = below[r * belowColumns + c];
                        (low, high) = (Vector3.Min(low, child.Low), Vector3.Max(high, child.High));
                    }
                }

                // The error of each tile at this level's step, the most of those the node covers.
                var error = 0f;
                for (var tz = row * step; tz < Math.Min((row + 1) * step, tilesZ); tz++)
                {
                    for (var tx = column * step; tx < Math.Min((column + 1) * step, tilesX); tx++)
                        error = MathF.Max(error, LandscapeGeometry.StepError(_field, tx, tz, step, TileCells));
                }

                nodes[row * columns + column] = (low, high, error);
            }
        });
        _nodes[level] = nodes;
    }
}
