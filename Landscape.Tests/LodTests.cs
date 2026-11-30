using System.Numerics;
using Xunit;

namespace Landscape.Tests;

public class LodTests
{
    // Eight cells to a tile on 257 points a meter apart gives thirty-two tiles across and four
    // levels, a forest of sixteen nodes of the coarsest, small enough that every level shows.
    private const int Cells = 8;

    private static Heightfield Ground() => new Recipe(257, 257, 1f,
    [
        new Noise(4, 40f, 6, 6f),
        new Stamp(StampShape.Cone, new(-20f, 10f), 50f, 30f),
    ]).Build();

    private static LandscapeLod Lod(Heightfield? field = null, float screenError = 4f) =>
        new(field ?? Ground(), screenError, 500f, Cells);

    // Eyes about and over the field, near the ground and high, and one far outside it.
    private static IEnumerable<Vector3> Eyes()
    {
        var random = new Random(7);
        for (var i = 0; i < 40; i++)
            yield return new Vector3(random.NextSingle() * 300f - 150f, random.NextSingle() * 80f - 5f, random.NextSingle() * 300f - 150f);
        yield return new Vector3(900f, 400f, -700f);
    }

    // Which level covers each tile of a selection, and how many times a tile is covered.
    private static (int[,] Level, int[,] Covered) Map(LandscapeLod lod, IEnumerable<LandscapeNode> nodes, int tiles)
    {
        var (level, covered) = (new int[tiles, tiles], new int[tiles, tiles]);
        foreach (var node in nodes)
        {
            var (firstX, firstZ, width) = (node.Column << node.Level, node.Row << node.Level, 1 << node.Level);
            for (var z = firstZ; z < Math.Min(firstZ + width, tiles); z++)
            {
                for (var x = firstX; x < Math.Min(firstX + width, tiles); x++)
                {
                    level[x, z] = node.Level;
                    covered[x, z]++;
                }
            }
        }

        return (level, covered);
    }

    [Fact]
    public void A_Selection_Covers_Every_Tile_Of_The_Field_Once_At_Any_Eye()
    {
        var lod = Lod();
        var seen = new HashSet<int>();
        foreach (var eye in Eyes())
        {
            var nodes = lod.Select(eye);
            var (levels, covered) = Map(lod, nodes, 32);
            Assert.All(covered.Cast<int>(), count => Assert.Equal(1, count));
            foreach (var node in nodes) seen.Add(node.Level);
        }

        Assert.Equal(4, lod.Levels);
        Assert.Equal([0, 1, 2, 3], seen.Order());
    }

    [Fact]
    public void A_Field_Of_Tiles_Short_Of_A_Power_Of_Two_Is_Covered_With_The_Last_Nodes_Cut_Short()
    {
        var field = new Recipe(41, 25, 2f, [new Noise(2, 10f, 3, 3f)]).Build();
        var lod = new LandscapeLod(field, 4f, 500f, Cells);

        foreach (var eye in Eyes())
        {
            var nodes = lod.Select(eye);
            var (_, covered) = Map(lod, nodes, 5);
            for (var z = 0; z < 3; z++)
            {
                for (var x = 0; x < 5; x++) Assert.Equal(1, covered[x, z]);
            }

            Assert.All(nodes, node => Assert.True(node.High.X <= field.Place(40, 0).X && node.High.Z <= field.Place(0, 24).Y));
        }
    }

    [Fact]
    public void A_Node_Is_Drawn_Where_Its_Box_Is_Past_The_Range_Below_It_And_Its_Parent_Is_Not()
    {
        var (field, lod) = (Ground(), Lod());
        foreach (var eye in Eyes())
        {
            foreach (var node in lod.Select(eye))
            {
                var near = Distance(node.Low, node.High, eye);
                if (node.Level > 0) Assert.True(near >= lod.Ranges[node.Level - 1], $"{node} at {eye}");
                if (node.Level < lod.Levels - 1)
                {
                    var (low, high) = Box(field, (node.Column >> 1) * 2 * Cells << node.Level, (node.Row >> 1) * 2 * Cells << node.Level, Cells << (node.Level + 1));
                    Assert.True(Distance(low, high, eye) < lod.Ranges[node.Level], $"{node} at {eye}");
                }
            }
        }
    }

    // The distance from the eye to the nearest point of a box.
    private static float Distance(Vector3 low, Vector3 high, Vector3 eye)
    {
        var d = Vector3.Max(Vector3.Max(low - eye, eye - high), Vector3.Zero);
        return MathF.Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z);
    }

    // The box of the square of the field's points a span of cells wide from a first point, read
    // off the field and cut short at its edge.
    private static (Vector3 Low, Vector3 High) Box(Heightfield field, int firstColumn, int firstRow, int span)
    {
        var (lastColumn, lastRow) = (Math.Min(firstColumn + span, field.Columns - 1), Math.Min(firstRow + span, field.Rows - 1));
        var (low, high) = (float.PositiveInfinity, float.NegativeInfinity);
        for (var z = firstRow; z <= lastRow; z++)
        {
            for (var x = firstColumn; x <= lastColumn; x++)
            {
                low = Math.Min(low, field[x, z]);
                high = Math.Max(high, field[x, z]);
            }
        }

        var (from, to) = (field.Place(firstColumn, firstRow), field.Place(lastColumn, lastRow));
        return (new Vector3(from.X, low, from.Y), new Vector3(to.X, high, to.Y));
    }

    [Fact]
    public void Neighbors_Differ_By_One_Level_At_Most_And_The_Flags_Name_The_Coarser_Edges()
    {
        var lod = Lod();
        foreach (var eye in Eyes())
        {
            var nodes = lod.Select(eye);
            var (levels, _) = Map(lod, nodes, 32);
            for (var z = 0; z < 32; z++)
            {
                for (var x = 0; x < 31; x++)
                {
                    Assert.True(Math.Abs(levels[x, z] - levels[x + 1, z]) <= 1, $"{x},{z} at {eye}");
                    Assert.True(Math.Abs(levels[z, x] - levels[z, x + 1]) <= 1, $"{z},{x} at {eye}");
                }
            }

            foreach (var node in nodes)
            {
                var (x0, z0, width) = (node.Column << node.Level, node.Row << node.Level, 1 << node.Level);
                bool Coarser(int x, int z) => x >= 0 && z >= 0 && x < 32 && z < 32 && levels[x, z] > node.Level;
                var expected = LandscapeEdges.None;
                if (Coarser(x0 - 1, z0)) expected |= LandscapeEdges.LeastX;
                if (Coarser(x0 + width, z0)) expected |= LandscapeEdges.GreatestX;
                if (Coarser(x0, z0 - 1)) expected |= LandscapeEdges.LeastZ;
                if (Coarser(x0, z0 + width)) expected |= LandscapeEdges.GreatestZ;
                Assert.Equal(expected, node.Coarser);
            }
        }
    }

    // A corner of a node as a host draws it, its place across the ground and its height, moved
    // toward the coarser grid by the morph its distance to the eye gives. The distance is that of
    // the corner's own place on the field, where the field's points lie, and not the moved one.
    private static Vector3 Corner(Heightfield field, LandscapeNode node, int i, int j, Vector3 eye, float? distance = null)
    {
        var (x, z) = (Math.Min(node.FirstColumn + i * node.Step, field.Columns - 1), Math.Min(node.FirstRow + j * node.Step, field.Rows - 1));
        var own = new Vector3(field.Place(x, z).X, field[x, z], field.Place(x, z).Y);
        var d = distance ?? Vector3.Distance(own, eye);
        var (mx, mz) = (LandscapeLod.Morph(x, node.Level, d, node.MorphStart, node.MorphEnd), LandscapeLod.Morph(z, node.Level, d, node.MorphStart, node.MorphEnd));
        var (column, row) = ((int)MathF.Floor(mx), (int)MathF.Floor(mz));
        var (across, along) = (mx - column, mz - row);
        var (column2, row2) = (Math.Min(column + 1, field.Columns - 1), Math.Min(row + 1, field.Rows - 1));
        var near = field[column, row] + (field[column2, row] - field[column, row]) * across;
        var far = field[column, row2] + (field[column2, row2] - field[column, row2]) * across;
        return new Vector3((mx - (field.Columns - 1) * 0.5f) * field.Spacing, near + (far - near) * along, (mz - (field.Rows - 1) * 0.5f) * field.Spacing);
    }

    [Fact]
    public void A_Node_At_The_End_Of_Its_Range_Gives_The_Corners_Of_Its_Parent_To_The_Bit()
    {
        var (field, lod) = (Ground(), Lod());
        var checkedAny = 0;
        foreach (var eye in Eyes().Take(10))
        {
            foreach (var node in lod.Select(eye).Where(n => n.Level < lod.Levels - 1))
            {
                var parentStep = node.Step * 2;
                for (var j = 0; j <= Cells; j++)
                {
                    for (var i = 0; i <= Cells; i++)
                    {
                        var moved = Corner(field, node, i, j, eye, node.MorphEnd);
                        var (x, z) = (node.FirstColumn + i * node.Step, node.FirstRow + j * node.Step);
                        var (px, pz) = (x - x % parentStep, z - z % parentStep);
                        var parent = new Vector3(field.Place(px, pz).X, field[px, pz], field.Place(px, pz).Y);
                        Assert.Equal(BitConverter.SingleToInt32Bits(parent.X), BitConverter.SingleToInt32Bits(moved.X));
                        Assert.Equal(BitConverter.SingleToInt32Bits(parent.Y), BitConverter.SingleToInt32Bits(moved.Y));
                        Assert.Equal(BitConverter.SingleToInt32Bits(parent.Z), BitConverter.SingleToInt32Bits(moved.Z));
                        checkedAny++;
                    }
                }
            }
        }

        Assert.True(checkedAny > 1000);
    }

    [Fact]
    public void No_Edge_Opens_Between_Neighbors_One_Level_Apart_At_Any_Sample_Along_It()
    {
        var (field, lod) = (Ground(), Lod());
        var edges = 0;
        foreach (var eye in Eyes())
        {
            var nodes = lod.Select(eye);
            foreach (var fine in nodes.Where(n => n.Coarser != LandscapeEdges.None))
            {
                foreach (var edge in new[] { LandscapeEdges.LeastX, LandscapeEdges.GreatestX, LandscapeEdges.LeastZ, LandscapeEdges.GreatestZ })
                {
                    if ((fine.Coarser & edge) == 0) continue;
                    var coarse = Neighbor(nodes, fine, edge);
                    var alongX = edge is LandscapeEdges.LeastZ or LandscapeEdges.GreatestZ;
                    var fineLine = Line(field, fine, edge, eye);
                    var coarseLine = Line(field, coarse, Opposite(edge), eye);
                    var (first, last) = (alongX ? fine.FirstColumn : fine.FirstRow, (alongX ? fine.FirstColumn : fine.FirstRow) + Cells * fine.Step);
                    for (var s = 0; s <= 64; s++)
                    {
                        var at = (alongX ? field.Place(first, 0).X : field.Place(0, first).Y) + (last - first) * field.Spacing * s / 64f;
                        var (a, b) = (At(fineLine, at), At(coarseLine, at));
                        Assert.True(MathF.Abs(a.Y - b.Y) < 1e-3f && MathF.Abs(a.Across - b.Across) < 1e-3f, $"{fine} against {coarse} at {eye}, sample {s}: {a} {b}");
                    }

                    edges++;
                }
            }
        }

        Assert.True(edges > 200);
    }

    private static LandscapeEdges Opposite(LandscapeEdges edge) => edge switch
    {
        LandscapeEdges.LeastX => LandscapeEdges.GreatestX,
        LandscapeEdges.GreatestX => LandscapeEdges.LeastX,
        LandscapeEdges.LeastZ => LandscapeEdges.GreatestZ,
        _ => LandscapeEdges.LeastZ,
    };

    // The node of the selection a fine node's edge meets, the one that holds the point just across.
    private static LandscapeNode Neighbor(IReadOnlyList<LandscapeNode> nodes, LandscapeNode fine, LandscapeEdges edge)
    {
        var span = Cells * fine.Step;
        var (x, z) = (fine.FirstColumn, fine.FirstRow);
        if (edge == LandscapeEdges.LeastX) x -= 1;
        if (edge == LandscapeEdges.GreatestX) x += span;
        if (edge == LandscapeEdges.LeastZ) z -= 1;
        if (edge == LandscapeEdges.GreatestZ) z += span;
        return nodes.Single(n => x >= n.FirstColumn && x < n.FirstColumn + Cells * n.Step && z >= n.FirstRow && z < n.FirstRow + Cells * n.Step);
    }

    // The corners along one edge of a node as drawn, each as its place along the edge, the place
    // across it and its height, in the order of the corners.
    private static List<(float Along, float Across, float Y)> Line(Heightfield field, LandscapeNode node, LandscapeEdges edge, Vector3 eye)
    {
        var line = new List<(float, float, float)>();
        for (var k = 0; k <= Cells; k++)
        {
            var (i, j) = edge switch
            {
                LandscapeEdges.LeastX => (0, k),
                LandscapeEdges.GreatestX => (Cells, k),
                LandscapeEdges.LeastZ => (k, 0),
                _ => (k, Cells),
            };
            var corner = Corner(field, node, i, j, eye);
            var alongX = edge is LandscapeEdges.LeastZ or LandscapeEdges.GreatestZ;
            line.Add(alongX ? (corner.X, corner.Z, corner.Y) : (corner.Z, corner.X, corner.Y));
        }

        return line;
    }

    // The place and height on a drawn edge at a place along it, found between the corners either
    // side, where the edge's corners that stand together give the same answer from either.
    private static (float Across, float Y) At(List<(float Along, float Across, float Y)> line, float along)
    {
        for (var k = 0; k + 1 < line.Count; k++)
        {
            var (a, b) = (line[k], line[k + 1]);
            if (along < a.Along || along > b.Along || b.Along == a.Along) continue;
            var t = (along - a.Along) / (b.Along - a.Along);
            return (a.Across + (b.Across - a.Across) * t, a.Y + (b.Y - a.Y) * t);
        }

        var last = line[^1];
        Assert.True(MathF.Abs(along - last.Along) < 1e-3f || MathF.Abs(along - line[0].Along) < 1e-3f, $"{along} lies off the edge");
        return along > line[0].Along ? (last.Across, last.Y) : (line[0].Across, line[0].Y);
    }

    [Fact]
    public void A_Coarser_Screen_Error_Selects_No_More_Nodes_And_A_Great_One_Fewer()
    {
        var field = Ground();
        var eyes = Eyes().Take(12).ToArray();
        var counts = new[] { 0.5f, 1f, 2f, 4f, 8f, 16f, 64f }
            .Select(error => eyes.Sum(eye => new LandscapeLod(field, error, 500f, Cells).Select(eye).Count))
            .ToArray();

        for (var i = 0; i + 1 < counts.Length; i++) Assert.True(counts[i] >= counts[i + 1], string.Join(' ', counts));
        Assert.True(counts[0] > counts[^1] * 2, string.Join(' ', counts));
    }

    [Fact]
    public void The_Ranges_Grow_By_Twice_A_Nodes_Diagonal_And_The_Last_Is_Infinite()
    {
        var lod = Lod();
        var ranges = lod.Ranges;

        Assert.Equal(lod.Levels, ranges.Count);
        Assert.True(float.IsPositiveInfinity(ranges[^1]));
        Assert.True(ranges[0] >= 2f * MathF.Sqrt(2f) * Cells);
        for (var level = 1; level + 1 < ranges.Count; level++)
            Assert.True(ranges[level] >= ranges[level - 1] + 2f * MathF.Sqrt(2f) * Cells * (1 << level), $"{level}: {ranges[level]}");
    }

    [Fact]
    public void The_Coarsest_Nodes_Never_Morph_And_Every_Other_Node_Morphs_Between_Its_Ranges()
    {
        var lod = Lod();
        foreach (var node in lod.Select(new Vector3(0f, 20f, 0f)))
        {
            if (node.Level == lod.Levels - 1)
            {
                Assert.True(float.IsPositiveInfinity(node.MorphStart) && float.IsPositiveInfinity(node.MorphEnd));
                continue;
            }

            var before = node.Level == 0 ? 0f : lod.Ranges[node.Level - 1];
            Assert.Equal(lod.Ranges[node.Level], node.MorphEnd);
            Assert.True(node.MorphStart > before && node.MorphStart < node.MorphEnd);
        }
    }

    [Fact]
    public void A_Frustum_That_Holds_Everything_Changes_Nothing_And_One_That_Holds_Nothing_Selects_None()
    {
        var lod = Lod();
        var all = new LandscapeFrustum([new Plane(0f, 1f, 0f, 1e6f), new Plane(1f, 0f, 0f, 1e6f)]);
        var none = new LandscapeFrustum([new Plane(0f, 1f, 0f, -1e6f)]);

        foreach (var eye in Eyes().Take(8))
        {
            Assert.Equal(lod.Select(eye), lod.Select(eye, all));
            Assert.Empty(lod.Select(eye, none));
        }
    }

    [Fact]
    public void A_View_Keeps_The_Nodes_It_Sees_And_Drops_Some_Of_Those_Behind_It()
    {
        var lod = Lod();
        var eye = new Vector3(-100f, 30f, -100f);
        var view = Matrix4x4.CreateLookAt(eye, new Vector3(0f, 0f, 0f), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3f, 16f / 9f, 0.5f, 600f);
        var frustum = LandscapeFrustum.FromViewProjection(view);

        var (all, seen) = (lod.Select(eye), lod.Select(eye, frustum));

        Assert.True(seen.Count < all.Count && seen.Count > 0);
        Assert.All(seen, node => Assert.Contains(node, all));
        foreach (var node in all.Except(seen))
        {
            // Every corner of a dropped node's box is out of the view's sight on one side.
            var corners = Enumerable.Range(0, 8).Select(k => new Vector3(
                (k & 1) == 0 ? node.Low.X : node.High.X, (k & 2) == 0 ? node.Low.Y : node.High.Y, (k & 4) == 0 ? node.Low.Z : node.High.Z));
            var clip = corners.Select(c => Vector4.Transform(new Vector4(c, 1f), view)).ToArray();
            Assert.True(clip.All(c => c.X < -c.W) || clip.All(c => c.X > c.W) || clip.All(c => c.Y < -c.W) || clip.All(c => c.Y > c.W)
                || clip.All(c => c.Z < 0f) || clip.All(c => c.Z > c.W), $"{node} was dropped in sight");
        }

        // The flags are of the structure, so a dropped neighbor still shows in the ones kept.
        var whole = all.ToDictionary(n => (n.Level, n.Column, n.Row));
        Assert.All(seen, node => Assert.Equal(whole[(node.Level, node.Column, node.Row)].Coarser, node.Coarser));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_Planes_Of_A_View_Hold_What_Lies_Between_Its_Near_And_Far_And_Its_Sides(bool zeroToOne)
    {
        var projection = zeroToOne
            ? Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 2f, 1f, 1f, 100f)
            : OpenGl(MathF.PI / 2f, 1f, 1f, 100f);
        var frustum = LandscapeFrustum.FromViewProjection(projection, zeroToOne);

        Assert.True(frustum.Intersects(new Vector3(0f, 0f, -10f), new Vector3(0f, 0f, -10f)));
        Assert.True(frustum.Intersects(new Vector3(8.9f, -8.9f, -10f), new Vector3(8.9f, -8.9f, -10f)));
        Assert.False(frustum.Intersects(new Vector3(0f, 0f, 0.5f), new Vector3(0f, 0f, 0.5f)));
        Assert.False(frustum.Intersects(new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, -0.9f)));
        Assert.False(frustum.Intersects(new Vector3(0f, 0f, -101f), new Vector3(0f, 0f, -101f)));
        Assert.False(frustum.Intersects(new Vector3(10.5f, 0f, -10f), new Vector3(10.5f, 0f, -10f)));
        Assert.False(frustum.Intersects(new Vector3(0f, -10.5f, -10f), new Vector3(0f, -10.5f, -10f)));
        Assert.False(frustum.Intersects(new Vector3(10.5f, 0f, -10f), new Vector3(12f, 0f, -10f)));
        Assert.True(frustum.Intersects(new Vector3(-50f, -50f, -20f), new Vector3(50f, 50f, -5f)));
        Assert.Equal(6, frustum.Planes.Count);
    }

    // A projection whose depth runs from minus one to one, as OpenGL has it, as a row-vector
    // matrix.
    private static Matrix4x4 OpenGl(float fov, float aspect, float near, float far)
    {
        var f = 1f / MathF.Tan(fov * 0.5f);
        return new Matrix4x4(
            f / aspect, 0f, 0f, 0f,
            0f, f, 0f, 0f,
            0f, 0f, (far + near) / (near - far), -1f,
            0f, 0f, 2f * far * near / (near - far), 0f);
    }

    [Fact]
    public void A_Selection_Into_A_List_Fills_It_Again_And_Gives_The_Same_Nodes()
    {
        var lod = Lod();
        var list = new List<LandscapeNode> { default };

        lod.Select(new Vector3(10f, 10f, 10f), null, list);

        Assert.Equal(lod.Select(new Vector3(10f, 10f, 10f)), list);
    }

    [Fact]
    public void A_Node_Names_Its_Grid_And_Its_Box()
    {
        var (field, lod) = (Ground(), Lod());
        foreach (var node in lod.Select(new Vector3(0f, 20f, 0f)))
        {
            var span = Cells << node.Level;
            Assert.Equal(1 << node.Level, node.Step);
            Assert.Equal(node.Column * span, node.FirstColumn);
            Assert.Equal(node.Row * span, node.FirstRow);
            Assert.Equal(field.Place(node.FirstColumn, node.FirstRow).X, node.Low.X);
            Assert.Equal(field.Place(node.FirstColumn + span, node.FirstRow + span).Y, node.High.Z);
            var (low, high) = (float.PositiveInfinity, float.NegativeInfinity);
            for (var z = node.FirstRow; z <= node.FirstRow + span; z++)
            {
                for (var x = node.FirstColumn; x <= node.FirstColumn + span; x++)
                {
                    low = Math.Min(low, field[x, z]);
                    high = Math.Max(high, field[x, z]);
                }
            }

            Assert.Equal(low, node.Low.Y);
            Assert.Equal(high, node.High.Y);
            var worst = 0f;
            for (var z = node.Row << node.Level; z < Math.Min((node.Row + 1) << node.Level, 32); z++)
            {
                for (var x = node.Column << node.Level; x < Math.Min((node.Column + 1) << node.Level, 32); x++)
                    worst = Math.Max(worst, LandscapeGeometry.StepError(field, x, z, node.Step, Cells));
            }

            Assert.Equal(worst, node.Error);
        }
    }

    [Fact]
    public void A_Field_Or_Number_The_Selection_Cannot_Use_Is_Refused_By_Name()
    {
        var field = Ground();

        Assert.Throws<ArgumentNullException>("field", () => new LandscapeLod(null!, 1f, 500f));
        Assert.Throws<ArgumentOutOfRangeException>("tileCells", () => new LandscapeLod(field, 1f, 500f, 0));
        Assert.Throws<ArgumentException>("field", () => new LandscapeLod(field, 1f, 500f, 7));
        foreach (var bad in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
        {
            Assert.Throws<ArgumentOutOfRangeException>("screenError", () => new LandscapeLod(field, bad, 500f, Cells));
            Assert.Throws<ArgumentOutOfRangeException>("focalPixels", () => new LandscapeLod(field, 1f, bad, Cells));
        }

        var lod = Lod(field);
        Assert.Throws<ArgumentOutOfRangeException>("eye", () => lod.Select(new Vector3(float.NaN, 0f, 0f)));
        Assert.Throws<ArgumentOutOfRangeException>("eye", () => lod.Select(new Vector3(0f, float.PositiveInfinity, 0f)));
        Assert.Throws<ArgumentNullException>("into", () => lod.Select(Vector3.Zero, null, null!));
        Assert.Throws<ArgumentNullException>("planes", () => new LandscapeFrustum(null!));
        Assert.Throws<ArgumentException>("planes", () => new LandscapeFrustum([new Plane(0f, 0f, 0f, 1f)]));
        Assert.Throws<ArgumentException>("planes", () => new LandscapeFrustum([new Plane(0f, 1f, 0f, float.NaN)]));
    }

    [Fact]
    public void A_Coarsest_Level_Of_One_Gives_One_Node_At_Every_Eye_And_No_Flag()
    {
        var field = new Recipe(65, 65, 1f, [new Noise(1, 20f, 3, 2f)]).Build();
        var lod = new LandscapeLod(field, 4f, 500f, 1);

        Assert.Equal(1, lod.Levels);
        foreach (var eye in Eyes().Take(5))
        {
            var nodes = lod.Select(eye);
            Assert.Equal(64 * 64, nodes.Count);
            Assert.All(nodes, node => Assert.Equal(LandscapeEdges.None, node.Coarser));
        }
    }

    [Fact]
    public void The_Selection_Of_Ten_Eyes_Is_The_Same_On_Every_System()
    {
        var lod = Lod();
        var hash = 14695981039346656037ul;
        void Add(uint bits)
        {
            for (var shift = 0; shift < 32; shift += 8)
            {
                hash ^= (bits >> shift) & 0xFF;
                hash *= 1099511628211ul;
            }
        }

        foreach (var eye in Eyes().Take(10))
        {
            foreach (var node in lod.Select(eye))
            {
                Add((uint)node.Level);
                Add((uint)node.Column);
                Add((uint)node.Row);
                Add((uint)node.Coarser);
            }
        }

        foreach (var range in lod.Ranges) Add((uint)BitConverter.SingleToInt32Bits(range));
        Assert.Equal(PinnedSelection, hash);
    }

    [Fact]
    public void The_Morph_Leaves_Even_Corners_And_Takes_Odd_Ones_To_The_Even_Before_Them_By_The_Distance()
    {
        // Level 2 has a step of 4, so places 8 and 12 are even and 4 and 20 odd.
        float At(float place, float distance) => LandscapeLod.Morph(place, 2, distance, 100f, 200f);
        foreach (var distance in new[] { -5f, 0f, 100f, 150f, 200f, 1e9f })
        {
            Assert.Equal(8f, At(8f, distance));
            Assert.Equal(16f, At(16f, distance));
            Assert.Equal(0f, At(0f, distance));
        }

        Assert.Equal(4f, At(4f, -5f));
        Assert.Equal(4f, At(4f, 100f));
        Assert.Equal(2f, At(4f, 150f));
        Assert.Equal(18f, At(20f, 150f));
        Assert.Equal(0f, At(4f, 200f));
        Assert.Equal(16f, At(20f, 1e9f));

        // A corner moves toward the even one before it, never past it and never back.
        var last = 4f;
        for (var distance = 100f; distance <= 200f; distance += 5f)
        {
            var moved = At(4f, distance);
            Assert.InRange(moved, 0f, last);
            last = moved;
        }
    }

    [Fact]
    public void The_Morph_Of_The_Coarsest_Level_Never_Moves_A_Corner()
    {
        var inf = float.PositiveInfinity;
        foreach (var distance in new[] { 0f, 1e6f, inf })
            Assert.Equal(5f, LandscapeLod.Morph(5f, 0, distance, inf, inf));
    }

    [Fact]
    public void The_Morph_Refuses_What_It_Cannot_Move()
    {
        var nan = float.NaN;
        Assert.Throws<ArgumentOutOfRangeException>(() => LandscapeLod.Morph(0f, -1, 0f, 1f, 2f));
        Assert.Throws<ArgumentOutOfRangeException>(() => LandscapeLod.Morph(0f, 31, 0f, 1f, 2f));
        Assert.Throws<ArgumentOutOfRangeException>(() => LandscapeLod.Morph(nan, 1, 0f, 1f, 2f));
        Assert.Throws<ArgumentOutOfRangeException>(() => LandscapeLod.Morph(0f, 1, nan, 1f, 2f));
        Assert.Throws<ArgumentOutOfRangeException>(() => LandscapeLod.Morph(0f, 1, 0f, nan, 2f));
        Assert.Throws<ArgumentOutOfRangeException>(() => LandscapeLod.Morph(0f, 1, 0f, 1f, nan));
        Assert.Throws<ArgumentOutOfRangeException>(() => LandscapeLod.Morph(0f, 1, 0f, 3f, 2f));
    }

    [Fact]
    public void The_Morph_Of_A_Selected_Node_Starts_On_Its_Own_Grid_And_Ends_On_Its_Parents()
    {
        var lod = Lod();
        foreach (var eye in Eyes().Take(10))
        {
            foreach (var node in lod.Select(eye).Where(n => n.Level < lod.Levels - 1))
            {
                for (var i = 0; i <= Cells; i++)
                {
                    var place = node.FirstColumn + i * node.Step;
                    Assert.Equal(place, LandscapeLod.Morph(place, node.Level, node.MorphStart, node.MorphStart, node.MorphEnd));
                    Assert.Equal(place - i % 2 * node.Step, LandscapeLod.Morph(place, node.Level, node.MorphEnd, node.MorphStart, node.MorphEnd));
                }
            }
        }
    }

    [Fact]
    public void The_Readme_Gives_The_Morphs_Text_Line_For_Line_As_The_Library_Has_It()
    {
        var source = File.ReadAllLines(Path.Combine(Fields.Root(), "Landscape", "LandscapeLod.cs"));
        var from = Array.FindIndex(source, line => line.Contains("float step = 1 << level;", StringComparison.Ordinal));
        var to = Array.FindIndex(source, from, line => line.Contains("return place - odd", StringComparison.Ordinal));
        Assert.True(from > 0 && to > from);
        var text = string.Join("\n", source[from..(to + 1)].Select(line => line.Trim()));
        var readme = File.ReadAllText(Path.Combine(Fields.Root(), "README.md")).Replace("\r\n", "\n");
        Assert.Contains("```csharp\n" + text + "\n```", readme, StringComparison.Ordinal);
    }

    // The hash of the selection of ten eyes and the ranges, read on Linux at the commit that wrote
    // these tests and held on Windows and macOS by the build workflow.
    private const ulong PinnedSelection = 8534686779075712516ul;
}
