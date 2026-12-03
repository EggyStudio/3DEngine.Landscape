#:project ../Landscape/Landscape.csproj
#:property PublishAot=false
// Draws a recipe's field on the CPU as the pictures a reading is made of, each a PNG of the
// module's own tiles lit from one side on a white ground, which Tools' sheet.py lays out with a
// title and labels. It opens no window and uses no GPU.
//
//   dotnet run --no-cache build/reading.cs -- <folder> <recipe>
//
// The cached build of a file-based program does not follow a change to the library, so --no-cache
// builds it again.
//
// The recipe is one of the names below. It writes <recipe>-oblique.png, the field seen from its
// corner of least X and greatest Z at 35 degrees down, and <recipe>-above.png, seen from straight
// above with X to the right and Z down the picture, each lit by a sun 33 degrees high from the
// corner of least X and Z, the top left seen from above, and <recipe>-contours.png, a line each
// meter of height from above on white, every fifth darker, which shows the shape a single light
// hides where it falls along a slope. The two drawings are made at three samples a pixel each way
// and averaged, so their edges are smooth. The lod recipe writes lod-<n>-above.png,
// lod-<n>-side.png, lod-<n>-band.png and lod-<n>-detail.png instead, for an eye over the near
// corner at three heights.
using System.IO.Compression;
using System.Numerics;
using Landscape;

var recipes = new Dictionary<string, Recipe>
{
    // The tests' three stamps (Landscape.Tests/Fields.cs), a dome, a plateau flattened into it and
    // a crater added over the corner.
    ["stamps"] = new(129, 129, 1f,
    [
        new Stamp(StampShape.Dome, new(-10f, 5f), 45f, 18f),
        new Stamp(StampShape.Plateau, new(20f, -15f), 25f, 8f, StampBlend.Replace),
        new Stamp(StampShape.Crater, new(55f, 50f), 30f, 6f),
    ]),
    // Noise with a steep cone over it, before and after thermal erosion at 31 degrees.
    ["erosion-before"] = Erosion(eroded: false),
    ["erosion-after"] = Erosion(eroded: true),
    // Noise and two hills, before and after 150,000 droplets of hydraulic erosion.
    ["droplets-before"] = Droplets(eroded: false),
    ["droplets-after"] = Droplets(eroded: true),
    // The droplets recipe's ground before and after three octaves of ridge erosion, stripes laid
    // down its slopes 12 m across.
    ["ridges-before"] = Ridges(eroded: false),
    ["ridges-after"] = Ridges(eroded: true),
    // The tests' ground of three stamps, noise and a steep cone (Landscape.Tests/SplatTests.cs),
    // drawn in the colors of the splat map's four materials.
    ["placement"] = Splat(),
    // Noise and a cone on 257 by 257 points, its tiles drawn at a step by their distance from the
    // near corner, every point near, every fourth beyond and every sixteenth far, with skirts.
    ["distance"] = Distance(),
    ["distance-bare"] = Distance(),
    // The distance recipe's field drawn whole at every point, at every 16th lit by its corners'
    // normals, and at every 16th lit by the normal map, the far-off tile's two lightings.
    // The distance recipe's field with a hole in the cone's flank and one on the plain, a cave's
    // mouth and a shaft's, drawn as the tiles leave them out.
    ["holes"] = new(257, 257, 1f,
    [
        .. Distance().Steps,
        new Hole(new(-35f, 25f), 6f),
        new Hole(new(60f, -50f), 10f),
    ]),
    // Rough noise masked by a ramp of weights rising across the field, the noise whole at one
    // side and nothing at the other.
    ["masked"] = new(129, 129, 1f, [new Masked(new Noise(5, 24f, 5, 6f), "ramp", Vector2.Zero, new(128f, 128f))]),
    ["lod"] = Distance(),
    ["far-fine"] = Distance(),
    ["far-corners"] = Distance(),
    ["far-mapped"] = Distance(),
    // A drawn picture of a ridge with a valley across it, 64 by 32 texels, stamped over 80 by 40 m
    // on noise and faded in over 8 m, and the same added over a dome.
    ["picture"] = new(129, 129, 1f,
    [
        new Noise(3, 40f, 5, 2f),
        new Stamp(StampShape.Dome, new(20f, 30f), 35f, 12f),
        new PictureStamp("ridge", new(0f, -20f), new(80f, 40f), 18f, StampBlend.Max, 8f),
        new PictureStamp("ridge", new(20f, 30f), new(40f, 20f), 6f, StampBlend.Add, 4f),
    ]),
    ["splat"] = Splat(),
    // The droplets recipe's eroded ground weighed by height and steepness alone, then with a
    // material over the floors of its channels, which the erosion's flow gives.
    ["flow-old"] = Droplets(eroded: true),
    ["flow-new"] = Droplets(eroded: true),
    // The placement recipe's ground and trees, then with the trees kept off the ridges by a range
    // of curvature.
    ["ridges-old"] = Splat(),
    ["ridges-new"] = Splat(),
    // The same ground with the placement's places taken from a hash of each number, then from a
    // scatter with a least spacing, a size and a yaw each, marked by a size's radius.
    ["forest-old"] = Splat(),
    ["forest-new"] = Splat(),
    // Rough noise and two hills, then the same with one stroke over it of each kind along the same
    // curved path, which raises the ground, lowers it, flattens it to 6 m and smooths it.
    ["strokes-before"] = Strokes(null),
    ["strokes-raise"] = Strokes(StrokeEffect.Raise),
    ["strokes-lower"] = Strokes(StrokeEffect.Lower),
    ["strokes-flatten"] = Strokes(StrokeEffect.Flatten),
    ["strokes-smooth"] = Strokes(StrokeEffect.Smooth),
    // Rough noise and a cone, then with a river bed cut across the noise from the north to the
    // south, and with a road laid across the cone's flank at a grade of 0.12.
    ["beds-before"] = Beds(river: false, road: false),
    ["beds-river"] = Beds(river: true, road: false),
    ["beds-road"] = Beds(river: false, road: true),
    // Noise, a dome over the field's middle, a smoothing and a thermal erosion on 257 by 257
    // points, built whole and as sixteen tiles of 64 cells that share their border rows.
    ["tiles"] = new(257, 257, 1f,
    [
        new Noise(4, 40f, 6, 6f),
        new Stamp(StampShape.Dome, new(0f, 0f), 70f, 14f),
        new Stamp(StampShape.Crater, new(50f, -40f), 30f, 6f),
        new Smoothing(2),
        new ThermalErosion(0.5f, 3),
    ]),
};

// The splat recipe's materials as the tests give them, sand, grass, rock and snow, and a color
// each, linear, which the picture blends by the map's weights.
SplatRule[] rules =
[
    new("sand", highest: 1f, heightBlend: 1f, mostSteep: 0.5f, steepBlend: 0.2f),
    new("grass", lowest: 1f, highest: 12f, heightBlend: 1f, mostSteep: 0.5f, steepBlend: 0.2f),
    new("rock", leastSteep: 0.7f, steepBlend: 0.2f),
    new("snow", lowest: 14f, heightBlend: 2f, mostSteep: 0.7f, steepBlend: 0.2f),
];
Vector3[] colors = [new(0.75f, 0.62f, 0.38f), new(0.18f, 0.36f, 0.10f), new(0.30f, 0.28f, 0.27f), new(0.92f, 0.93f, 0.95f)];

// Where the wet material of the flow recipe starts, as flow over the field's mean, and the width
// it fades in over.
const float FlowFrom = 1.7f;
const float FlowBlend = 0.5f;

// The flow recipes' materials, a ground by height and a rock by steepness, and in the new one a
// wet material where the erosion's flow is several times the mean, whose color is a dark blue.
var flowing = args.Length == 2 && args[1].StartsWith("flow-", StringComparison.Ordinal);
if (flowing)
{
    rules =
    [
        new("ground", mostSteep: 0.6f, steepBlend: 0.3f),
        new("rock", leastSteep: 0.6f, steepBlend: 0.3f),
        .. args[1] == "flow-new" ? new[] { new SplatRule("wet", leastFlow: FlowFrom, flowBlend: FlowBlend) } : [],
    ];
    colors = new Vector3[] { new(0.50f, 0.45f, 0.30f), new(0.30f, 0.28f, 0.27f), new(0.05f, 0.18f, 0.40f) }[..rules.Length];
}

if (args.Length != 2 || !recipes.TryGetValue(args[1], out var recipe))
{
    Console.Error.WriteLine($"Usage: dotnet run --no-cache build/reading.cs -- <folder> <{string.Join('|', recipes.Keys)}>");
    return 2;
}

Directory.CreateDirectory(args[0]);
ErosionTrace? trace = null;
Heightfield field;
if (flowing)
{
    var builder = new LandscapeBuilder(recipe, new DrawnPictures(), new BuildOptions(keepErosion: true));
    (field, trace) = (builder.Field, builder.Erosion);
}
else
{
    field = recipe.Build(new DrawnPictures());
}

if (args[1] == "lod") return Lod(field, args[0]);
if (args[1] == "tiles") return Tiles(field, recipe, args[0]);
var tiles = args[1] switch
{
    "distance" or "distance-bare" => Distant(field, skirted: args[1] == "distance"),
    "far-corners" or "far-mapped" => LandscapeGeometry.Tiles(field, step: 16, skirt: LandscapeGeometry.SkirtDepth(field, coarsest: 16)),
    _ => LandscapeGeometry.Tiles(field),
};

// The far-mapped recipe lights each pixel by the normal map at its place, bilinear between the
// texels, where every other recipe lights it by its triangle's corners' normals.
var normals = args[1] == "far-mapped" ? NormalMap.Of(field) : null;
Vector3? NormalAt(Vector3 place)
{
    if (normals is null) return null;
    var x = Math.Clamp(place.X / field.Spacing + (field.Columns - 1) * 0.5f, 0f, field.Columns - 1.001f);
    var z = Math.Clamp(place.Z / field.Spacing + (field.Rows - 1) * 0.5f, 0f, field.Rows - 1.001f);
    var (c, r) = ((int)x, (int)z);
    var (u, v) = (x - c, z - r);
    Vector3 Texel(int column, int row)
    {
        var at = (row * field.Columns + column) * 4;
        return new Vector3(normals.Texels[at], normals.Texels[at + 1], normals.Texels[at + 2]) / 127.5f - Vector3.One;
    }

    var near = Vector3.Lerp(Texel(c, r), Texel(c + 1, r), u);
    var far = Vector3.Lerp(Texel(c, r + 1), Texel(c + 1, r + 1), u);
    return Vector3.Normalize(Vector3.Lerp(near, far, v));
}
var splat = args[1] is "splat" or "placement" or "ridges-old" or "ridges-new" or "forest-old" or "forest-new" or "flow-old" or "flow-new"
    ? SplatMap.Of(field, rules, trace) : null;

// The placement recipe's trees, a place every 1.5 m jittered from a hash of its number (the
// forest-new recipe's from Scatter), kept on grass below 12 m and no steeper than 0.4 by the
// grass's weight as their density, each marking its nearest point.
var trees = new HashSet<(int, int)>();
var planting = new List<Planted>();
if (args[1] is "placement" or "ridges-old" or "ridges-new" or "forest-old" or "forest-new")
{
    IEnumerable<(Vector3 Place, uint Seed)> places = args[1] == "forest-new"
        ? Scatter.Places(new(-63f, -63f), new(63f, 63f), 1.5f, 0.75f, 5)
        : Enumerable.Range(0, 85 * 85).Select(i =>
    {
        // A hash of the number by Murmur3's finalizer, whose bits do not follow the number's.
        var hash = (uint)i * 2654435761u;
        hash ^= hash >> 16;
        hash *= 0x85EBCA6Bu;
        hash ^= hash >> 13;
        hash *= 0xC2B2AE35u;
        hash ^= hash >> 16;
        var (x, z) = ((hash & 0xFFFF) / 65536f - 0.5f, (hash >> 16) / 65536f - 0.5f);
        return (new Vector3(-63f + 1.5f * (i % 85 + x), 0f, -63f + 1.5f * (i / 85 + z)), hash);
    });
    var rule = args[1] == "ridges-new"
        ? new PlacementRule(lowest: 1f, highest: 12f, heightBlend: 1f, mostSteep: 0.4f, steepBlend: 0.1f, leastCurve: -0.01f, curveBlend: 0.03f)
        : new PlacementRule(lowest: 1f, highest: 12f, heightBlend: 1f, mostSteep: 0.4f, steepBlend: 0.1f);
    var scattered = args[1] == "forest-new";
    foreach (var planted in Placement.Keep(field, places, rule, DensityMap.Of(splat!, 1), null, scattered ? 0.5f : 1f, scattered ? 1.8f : 1f))
    {
        planting.Add(planted);
        // A tree marks its nearest point and every point within 0.6 m of its size.
        var (x, z) = (planted.Place.X / field.Spacing + (field.Columns - 1) * 0.5f, planted.Place.Z / field.Spacing + (field.Rows - 1) * 0.5f);
        trees.Add(((int)MathF.Round(x), (int)MathF.Round(z)));
        var reach = (int)MathF.Ceiling(0.6f * planted.Size / field.Spacing);
        for (var dz = -reach; dz <= reach; dz++)
            for (var dx = -reach; dx <= reach; dx++)
                if (MathF.Sqrt(MathF.Pow(MathF.Round(x) + dx - x, 2) + MathF.Pow(MathF.Round(z) + dz - z, 2)) * field.Spacing <= 0.6f * planted.Size)
                    trees.Add(((int)MathF.Round(x) + dx, (int)MathF.Round(z) + dz));
    }
}

// A corner's color, the splat map's materials blended by their weights at its point, the step's
// tint of the distance recipe's tiles, or a dry ground's.
Vector3 Tint(Vector3 corner)
{
    if (args[1].StartsWith("distance", StringComparison.Ordinal))
    {
        var step = StepAt(field, corner);
        return step == 1 ? new Vector3(0.62f, 0.55f, 0.42f) : step == 4 ? new Vector3(0.42f, 0.52f, 0.62f) : new Vector3(0.62f, 0.42f, 0.42f);
    }

    if (splat is null) return new Vector3(0.62f, 0.55f, 0.42f);
    var column = (int)MathF.Round(corner.X / field.Spacing + (field.Columns - 1) * 0.5f);
    var row = (int)MathF.Round(corner.Z / field.Spacing + (field.Rows - 1) * 0.5f);
    if (trees.Contains((column, row))) return new Vector3(0.03f, 0.10f, 0.03f);
    var color = Vector3.Zero;
    for (var m = 0; m < colors.Length; m++) color += splat.Weight(m, column, row) * colors[m];
    return color;
}
// How many samples a pixel of a drawing takes across it, each way, so a silhouette on the white
// ground is the average of nine and its edge is smooth, never all or nothing (NORM.md, N 4.12).
const int Samples = 3;

var sun = Vector3.Normalize(new Vector3(-0.6f, 0.55f, -0.6f));
foreach (var (view, yaw, pitch, wide) in new[] { ("oblique", 45f, 35f, 720), ("above", 0f, 90f, 440) })
{
    var path = Path.Combine(args[0], $"{args[1]}-{view}.png");
    WritePng(path, Smooth(Draw(tiles, Tint, NormalAt, yaw * MathF.PI / 180f, pitch * MathF.PI / 180f, sun, wide * Samples), Samples));
    Console.WriteLine(path);
}

// The forest recipes' close view, 40 m of the second hill's flank from above at 11 pixels a
// meter, the ground by the splat map and each tree a disc of 0.3 m of its size, so the sizes and
// the spacing that one point of the field cannot hold are seen.
if (args[1] is "forest-old" or "forest-new")
{
    const int Close = 440;
    var (originX, originZ, scale) = (0f, -34f, 40f / Close);
    var close = new byte[Close * Close * 3];
    for (var py = 0; py < Close; py++)
    {
        for (var px = 0; px < Close; px++)
        {
            var (wx, wz) = (originX + (px + 0.5f) * scale, originZ + (py + 0.5f) * scale);
            var (gc, gr) = ((int)MathF.Round(wx / field.Spacing + (field.Columns - 1) * 0.5f), (int)MathF.Round(wz / field.Spacing + (field.Rows - 1) * 0.5f));
            var ground = Vector3.Zero;
            for (var m = 0; m < colors.Length; m++) ground += splat!.Weight(m, gc, gr) * colors[m];
            foreach (var planted in planting)
            {
                var radius = 0.3f * planted.Size;
                var (dx, dz) = (planted.Place.X - wx, planted.Place.Z - wz);
                var gap = MathF.Sqrt(dx * dx + dz * dz);
                if (gap <= radius) ground = new Vector3(0.03f, 0.10f, 0.03f);
                else if (gap <= radius + scale) ground = Vector3.Lerp(new Vector3(0.03f, 0.10f, 0.03f), ground, (gap - radius) / scale);
            }

            for (var c = 0; c < 3; c++) close[(py * Close + px) * 3 + c] = (byte)Math.Clamp((int)(ground[c] * 255f + 0.5f), 0, 255);
        }
    }

    var closePath = Path.Combine(args[0], $"{args[1]}-close.png");
    WritePng(closePath, (Close, Close, close));
    Console.WriteLine(closePath);
}

var contours = Path.Combine(args[0], $"{args[1]}-contours.png");
WritePng(contours, Contours(field, 440, 1f));
Console.WriteLine(contours);
return 0;

// The tiles recipe, the field built whole and again as sixteen tiles of 64 cells, which a host
// would build one at a time as it needs them. It writes tiles-whole-contours.png, tiles-seams.png,
// the field put together from the tiles with a red line along each seam, and tiles-close.png, 48
// meters about the field's middle where four tiles meet, with the lines the heights make carried
// across the seams, and prints how many of the compared points differ in a bit.
static int Tiles(Heightfield whole, Recipe recipe, string folder)
{
    const int cells = 64;
    var pictures = new DrawnPictures();
    var joined = new Heightfield(whole.Columns, whole.Rows, whole.Spacing);
    var (compared, differing) = (0, 0);
    for (var row = 0; row < (whole.Rows - 1) / cells; row++)
    {
        for (var column = 0; column < (whole.Columns - 1) / cells; column++)
        {
            var tile = recipe.BuildTile(column, row, cells, pictures);
            for (var y = 0; y < tile.Field.Rows; y++)
            {
                for (var x = 0; x < tile.Field.Columns; x++)
                {
                    var at = (tile.FirstRow + y) * whole.Columns + tile.FirstColumn + x;
                    compared++;
                    if (BitConverter.SingleToInt32Bits(tile.Field.Heights[y * tile.Field.Columns + x]) != BitConverter.SingleToInt32Bits(whole.Heights[at])) differing++;
                    joined.Heights[at] = tile.Field.Heights[y * tile.Field.Columns + x];
                }
            }
        }
    }

    Console.WriteLine($"{compared} points compared, {differing} differ");
    var wholePath = Path.Combine(folder, "tiles-whole-contours.png");
    WritePng(wholePath, Contours(whole, 440, 1f));
    Console.WriteLine(wholePath);

    var seams = Contours(joined, 440, 1f);
    for (var seam = 1; seam < (whole.Columns - 1) / cells; seam++) Line(seams, seam * cells / (whole.Columns - 1f));
    var seamsPath = Path.Combine(folder, "tiles-seams.png");
    WritePng(seamsPath, seams);
    Console.WriteLine(seamsPath);

    const int span = 48;
    var close = new Heightfield(span + 1, span + 1, whole.Spacing);
    var origin = (whole.Columns - 1 - span) / 2;
    for (var y = 0; y <= span; y++) Array.Copy(joined.Heights, (origin + y) * whole.Columns + origin, close.Heights, y * close.Columns, close.Columns);
    var zoomed = Contours(close, 440, 0.25f);
    Line(zoomed, 0.5f);
    var closePath = Path.Combine(folder, "tiles-close.png");
    WritePng(closePath, zoomed);
    Console.WriteLine(closePath);
    return 0;
}

// A red line across a picture along each axis at a share of its width and height, where the
// tiles of a field meet.
static void Line((int Width, int Height, byte[] Rgb) picture, float share)
{
    var (x, y) = ((int)MathF.Round(share * (picture.Width - 1)), (int)MathF.Round(share * (picture.Height - 1)));
    for (var i = 0; i < picture.Width; i++) Paint(picture, i, y);
    for (var i = 0; i < picture.Height; i++) Paint(picture, x, i);
}

static void Paint((int Width, int Height, byte[] Rgb) picture, int x, int y)
{
    var at = (y * picture.Width + x) * 3;
    (picture.Rgb[at], picture.Rgb[at + 1], picture.Rgb[at + 2]) = (210, 40, 40);
}

// The distance recipe's tiles, each at the step its distance from the near corner gives, every
// skirt hung for the coarsest of them, or none for the bare recipe that shows the cracks.
static IReadOnlyList<LandscapeMesh> Distant(Heightfield field, bool skirted)
{
    var skirt = skirted ? LandscapeGeometry.SkirtDepth(field, coarsest: 16) : 0f;
    var tiles = new List<LandscapeMesh>();
    for (var row = 0; row < 4; row++)
    {
        for (var column = 0; column < 4; column++)
            tiles.Add(LandscapeGeometry.Tile(field, column, row, step: StepOf(column, row), skirt: skirt));
    }

    return tiles;
}

// A tile's step by its distance from the near corner, the tile of least X and greatest Z.
static int StepOf(int column, int row) => Math.Max(column, 3 - row) switch { 0 or 1 => 1, 2 => 4, _ => 16 };

// The step of the tile a corner lies in, a corner on an edge taken into the nearer tile.
static int StepAt(Heightfield field, Vector3 corner)
{
    var (x, z) = (corner.X / field.Spacing + 128f, corner.Z / field.Spacing + 128f);
    var (column, row) = (Math.Min((int)(x / 64f), 3), Math.Min((int)(z / 64f), 3));
    return StepOf(column, row);
}

// The lod recipe, the field's selected nodes for an eye over the near corner at three heights, each
// node a mesh of its own corners moved by LandscapeLod.Morph and colored by its level. It writes
// lod-<n>-above.png, lod-<n>-side.png, lod-<n>-band.png and lod-<n>-detail.png for n from 1 to 3,
// and a line to the console of how many nodes of each level the eye selected.
static int Lod(Heightfield field, string folder)
{
    var lod = new LandscapeLod(field, screenError: 4f, focalPixels: 500f, tileCells: 8);
    Vector3[] levelColors = [new(0.62f, 0.55f, 0.42f), new(0.42f, 0.52f, 0.62f), new(0.62f, 0.42f, 0.42f), new(0.50f, 0.60f, 0.40f)];
    var sun = Vector3.Normalize(new Vector3(-0.6f, 0.55f, -0.6f));
    var heights = new[] { 6f, 50f, 120f };
    for (var n = 0; n < heights.Length; n++)
    {
        var eye = new Vector3(-100f, field.Height(new Vector2(-100f, 100f)) + heights[n], 100f);
        var nodes = lod.Select(eye);
        var meshes = nodes.Select(node => MorphedTile(field, node, eye)).ToArray();
        Console.WriteLine($"eye {n + 1} at height {heights[n]} m: " + string.Join(", ", nodes.GroupBy(node => node.Level).OrderBy(g => g.Key).Select(g => $"level {g.Key} x{g.Count()}")));
        Vector3? NoMap(Vector3 place) => null;
        foreach (var (view, yaw, pitch, wide) in new[] { ("above", 0f, 90f, 440), ("side", 45f, 25f, 720) })
        {
            var path = Path.Combine(folder, $"lod-{n + 1}-{view}.png");
            WritePng(path, Smooth(Draw(meshes, place => levelColors[0], NoMap, yaw * MathF.PI / 180f, pitch * MathF.PI / 180f, sun, wide * Samples, t => levelColors[Math.Min(nodes[t].Level, 3)]), Samples));
            Console.WriteLine(path);
        }

        // The band, the nodes of the level whose corners the morph moves, from above with every
        // triangle's edges. Each corner moved is a dark dot where the morph puts it and a ring
        // where it would stand at full detail, so each other corner is seen sliding onto the
        // coarser grid's edge as the distance grows toward the end of the range.
        var (band, bandLevel, bandYaw) = Band(field, nodes, meshes, eye);
        if (band.Length > 0)
        {
            var marks = new List<(Vector3 Place, Vector3 Color, bool Ring)>();
            foreach (var t in band.Where(t => nodes[t].Level == bandLevel))
            {
                foreach (var (own, morphed) in Moved(field, nodes[t], meshes[t]))
                {
                    marks.Add((own, new Vector3(0.45f, 0.45f, 0.45f), true));
                    marks.Add((morphed, new Vector3(0.65f, 0.1f, 0.1f), false));
                }
            }

            var strip = Path.Combine(folder, $"lod-{n + 1}-band.png");
            WritePng(strip, Smooth(Draw(band.Select(t => meshes[t]).ToArray(), place => levelColors[0], NoMap, bandYaw, 90f * MathF.PI / 180f, sun, 900 * Samples, k => levelColors[Math.Min(nodes[band[k]].Level, 3)], edges: true, marks: marks), Samples));
            Console.WriteLine(strip + $" level {bandLevel}, {band.Length} nodes, {marks.Count / 2} corners moved");
        }

        // The detail, the nearest pair of neighbors a level apart with the nodes about them, drawn
        // with every triangle's edges, which shows the corners of the finer one on their way to the
        // coarser one's grid.
        var pair = (from a in nodes from b in nodes
                    where b.Level == a.Level + 1 && a.Low.X <= b.High.X && b.Low.X <= a.High.X && a.Low.Z <= b.High.Z && b.Low.Z <= a.High.Z
                    orderby Vector3.Distance((a.Low + a.High) * 0.5f, eye)
                    select (a, b)).FirstOrDefault();
        if (pair.a.Step == 1 && pair.b.Step == 1) continue;
        var half = (pair.b.High.X - pair.b.Low.X) * 0.75f;
        var middle = new Vector2((pair.a.Low.X + pair.a.High.X + pair.b.Low.X + pair.b.High.X) * 0.25f, (pair.a.Low.Z + pair.a.High.Z + pair.b.Low.Z + pair.b.High.Z) * 0.25f);
        var near = Enumerable.Range(0, nodes.Count).Where(t => nodes[t].Low.X <= middle.X + half && nodes[t].High.X >= middle.X - half && nodes[t].Low.Z <= middle.Y + half && nodes[t].High.Z >= middle.Y - half).ToArray();
        var detail = Path.Combine(folder, $"lod-{n + 1}-detail.png");
        WritePng(detail, Smooth(Draw(near.Select(t => meshes[t]).ToArray(), place => levelColors[0], NoMap, 0f, 90f * MathF.PI / 180f, sun, 520 * Samples, k => levelColors[Math.Min(nodes[near[k]].Level, 3)], edges: true), Samples));
        Console.WriteLine(detail);
    }

    return 0;
}

// The selected nodes of a strip across the boundary where a finer node borders one a level
// coarser, the strip two of the finer nodes wide and running four of them from the boundary toward
// the eye, with the finer node's level and the yaw that turns the strip's long side across the
// picture. The boundary is the one of the finer node nearest the eye whose corners the morph moves.
static (int[] Nodes, int Level, float Yaw) Band(Heightfield field, IReadOnlyList<LandscapeNode> nodes, LandscapeMesh[] meshes, Vector3 eye)
{
    const float Margin = 0.001f;
    var pairs = (from a in Enumerable.Range(0, nodes.Count)
                 from b in Enumerable.Range(0, nodes.Count)
                 where nodes[b].Level == nodes[a].Level + 1 && Moved(field, nodes[a], meshes[a]).Count > 0
                 let x = Math.Min(nodes[a].High.X, nodes[b].High.X) - Math.Max(nodes[a].Low.X, nodes[b].Low.X)
                 let z = Math.Min(nodes[a].High.Z, nodes[b].High.Z) - Math.Max(nodes[a].Low.Z, nodes[b].Low.Z)
                 where (x > Margin && MathF.Abs(z) < Margin) || (z > Margin && MathF.Abs(x) < Margin)
                 orderby Vector3.Distance((nodes[a].Low + nodes[a].High) * 0.5f, eye)
                 select (a, b, acrossX: MathF.Abs(x) < Margin)).ToArray();
    if (pairs.Length == 0) return ([], -1, 0f);
    var (fine, coarse, acrossX) = pairs[0];
    var (f, c) = (nodes[fine], nodes[coarse]);
    var width = f.High.X - f.Low.X;
    var (fineCenter, coarseCenter) = ((f.Low + f.High) * 0.5f, (c.Low + c.High) * 0.5f);
    var (lowX, highX, lowZ, highZ) = (0f, 0f, 0f, 0f);
    if (acrossX)
    {
        var (boundary, away) = (fineCenter.X < coarseCenter.X ? f.High.X : f.Low.X, fineCenter.X < coarseCenter.X ? -1f : 1f);
        (lowX, highX) = away < 0f ? (boundary - 4f * width, boundary) : (boundary, boundary + 4f * width);
        (lowZ, highZ) = (fineCenter.Z - width, fineCenter.Z + width);
    }
    else
    {
        var (boundary, away) = (fineCenter.Z < coarseCenter.Z ? f.High.Z : f.Low.Z, fineCenter.Z < coarseCenter.Z ? -1f : 1f);
        (lowZ, highZ) = away < 0f ? (boundary - 4f * width, boundary) : (boundary, boundary + 4f * width);
        (lowX, highX) = (fineCenter.X - width, fineCenter.X + width);
    }

    var inside = Enumerable.Range(0, nodes.Count).Where(t => t == coarse || nodes[t].Level <= f.Level + 1
        && nodes[t].High.X > lowX + Margin && nodes[t].Low.X < highX - Margin
        && nodes[t].High.Z > lowZ + Margin && nodes[t].Low.Z < highZ - Margin);
    return ([.. inside], f.Level, acrossX ? 0f : 0.5f * MathF.PI);
}

// The corners of a node's mesh the morph moved off the grid's own place, each as the place it
// would have at full detail and the place the morph put it.
static List<(Vector3 Own, Vector3 Morphed)> Moved(Heightfield field, LandscapeNode node, LandscapeMesh mesh)
{
    var moved = new List<(Vector3, Vector3)>();
    for (var j = 0; j <= 8; j++)
    {
        for (var i = 0; i <= 8; i++)
        {
            var (x, z) = (Math.Min(node.FirstColumn + i * node.Step, field.Columns - 1), Math.Min(node.FirstRow + j * node.Step, field.Rows - 1));
            var place = field.Place(x, z);
            var at = mesh.Positions[j * 9 + i];
            if (MathF.Abs(at.X - place.X) > 1e-4f || MathF.Abs(at.Z - place.Y) > 1e-4f) moved.Add((new Vector3(place.X, at.Y, place.Y), at));
        }
    }

    return moved;
}

// A node as a mesh of its grid's corners, each moved by the morph the distance of its own point of
// the field to the eye gives, and lifted to the field's height there by linear interpolation along
// each axis, the host's side of the function the README gives.
static LandscapeMesh MorphedTile(Heightfield field, LandscapeNode node, Vector3 eye)
{
    const int Cells = 8;
    var positions = new Vector3[(Cells + 1) * (Cells + 1)];
    var normals = new Vector3[positions.Length];
    for (var j = 0; j <= Cells; j++)
    {
        for (var i = 0; i <= Cells; i++)
        {
            var (x, z) = (Math.Min(node.FirstColumn + i * node.Step, field.Columns - 1), Math.Min(node.FirstRow + j * node.Step, field.Rows - 1));
            var own = new Vector3(field.Place(x, z).X, field[x, z], field.Place(x, z).Y);
            var distance = Vector3.Distance(own, eye);
            var (mx, mz) = (LandscapeLod.Morph(x, node.Level, distance, node.MorphStart, node.MorphEnd), LandscapeLod.Morph(z, node.Level, distance, node.MorphStart, node.MorphEnd));
            var (column, row) = ((int)MathF.Floor(mx), (int)MathF.Floor(mz));
            var (across, along) = (mx - column, mz - row);
            var (column2, row2) = (Math.Min(column + 1, field.Columns - 1), Math.Min(row + 1, field.Rows - 1));
            var near = field[column, row] + (field[column2, row] - field[column, row]) * across;
            var far = field[column, row2] + (field[column2, row2] - field[column, row2]) * across;
            var at = j * (Cells + 1) + i;
            positions[at] = new Vector3((mx - (field.Columns - 1) * 0.5f) * field.Spacing, near + (far - near) * along, (mz - (field.Rows - 1) * 0.5f) * field.Spacing);
            normals[at] = field.Normal(new Vector2(positions[at].X, positions[at].Z));
        }
    }

    var indices = new List<uint>();
    for (var j = 0; j < Cells; j++)
    {
        for (var i = 0; i < Cells; i++)
        {
            var a = (uint)(j * (Cells + 1) + i);
            indices.AddRange([a, a + 1, a + Cells + 1, a + 1, a + Cells + 2, a + Cells + 1]);
        }
    }

    return new LandscapeMesh(node.Column, node.Row, positions, normals, new Vector2[positions.Length], indices.ToArray());
}

static Recipe Distance() => new(257, 257, 1f, [new Noise(4, 40f, 6, 6f), new Stamp(StampShape.Cone, new(-20f, 10f), 50f, 30f)]);

static Recipe Splat() => new(129, 129, 1f,
[
    new Stamp(StampShape.Dome, new(-10f, 5f), 45f, 18f),
    new Stamp(StampShape.Plateau, new(20f, -15f), 25f, 8f, StampBlend.Replace),
    new Stamp(StampShape.Crater, new(55f, 50f), 30f, 6f),
    new Noise(9, 24f, 4, 1.5f),
    new Stamp(StampShape.Cone, new(-40f, -40f), 15f, 20f),
]);

static Recipe Droplets(bool eroded) => new(193, 193, 1f,
[
    new Noise(12, 80f, 7, 10f, 0.55f),
    new Stamp(StampShape.Dome, new(-30f, -20f), 60f, 40f),
    new Stamp(StampShape.Cone, new(45f, 40f), 40f, 30f),
    .. eroded ? new LandscapeStep[] { new HydraulicErosion(8, 150_000) } : [],
]);

static Recipe Ridges(bool eroded) => new(193, 193, 1f,
[
    .. Droplets(eroded: false).Steps,
    .. eroded ? new LandscapeStep[] { new RidgeErosion(12f, 0.8f, 3) } : [],
]);

static Recipe Strokes(StrokeEffect? effect) => new(129, 129, 1f,
[
    new Noise(21, 12f, 7, 4f, 0.85f),
    new Stamp(StampShape.Dome, new(-30f, -20f), 40f, 18f),
    new Stamp(StampShape.Dome, new(35f, 30f), 35f, 14f),
    .. effect is { } e
        ? new LandscapeStep[]
        {
            new Stroke(e, [new(-45f, -35f), new(-15f, 5f), new(15f, -5f), new(45f, 30f)], 12f, 0.6f,
                e is StrokeEffect.Raise or StrokeEffect.Lower ? 6f : 1f, 6f),
        }
        : [],
]);

// A path of a point every 2 m along a curve from its start to its end, which a bed follows the
// ground along as closely as its points are near.
static Vector2[] Winding(Func<float, Vector2> at, int points) =>
    [.. Enumerable.Range(0, points).Select(i => at(i / (float)(points - 1)))];

static Recipe Beds(bool river, bool road) => new(129, 129, 1f,
[
    new Noise(21, 12f, 7, 4f, 0.85f),
    new Stamp(StampShape.Cone, new(-25f, 10f), 35f, 30f),
    .. river
        ? new LandscapeStep[]
        {
            new River(Winding(t => new(30f + 16f * MathF.Sin(t * 5f), -58f + 116f * t), 80), 5f, 2f, 5f),
        }
        : [],
    .. road
        ? new LandscapeStep[]
        {
            new Road(Winding(t => new(-60f + 62f * t, 45f - 75f * t + 10f * MathF.Sin(t * 6f)), 60), 4f, 3f, 0.12f),
        }
        : [],
]);

static Recipe Erosion(bool eroded) => new(129, 129, 1f,
[
    new Noise(4, 64f, 6, 12f),
    new Stamp(StampShape.Cone, new(15f, 10f), 30f, 36f),
    .. eroded ? new LandscapeStep[] { new ThermalErosion(0.6f, 600) } : [],
]);

// The field from above, X to the right and Z down, a dark line where a pixel and the one to its
// right or below it fall between different meters of height, and darker every fifth.
static (int Width, int Height, byte[] Rgb) Contours(Heightfield field, int width, float interval)
{
    var size = field.Size;
    var height = (int)MathF.Round(width * size.Y / size.X);
    var levels = new int[width * height];
    for (var y = 0; y < height; y++)
    {
        for (var x = 0; x < width; x++)
        {
            var place = new Vector2((x + 0.5f) / width * size.X - size.X / 2f, (y + 0.5f) / height * size.Y - size.Y / 2f);
            levels[y * width + x] = (int)MathF.Floor(field.Height(place) / interval);
        }
    }

    var rgb = new byte[width * height * 3];
    Array.Fill(rgb, (byte)255);
    for (var y = 0; y < height; y++)
    {
        for (var x = 0; x < width; x++)
        {
            var at = y * width + x;
            var crossed = int.MinValue;
            if (x + 1 < width && levels[at + 1] != levels[at]) crossed = Math.Max(levels[at + 1], levels[at]);
            if (y + 1 < height && levels[at + width] != levels[at]) crossed = Math.Max(crossed, Math.Max(levels[at + width], levels[at]));
            if (crossed == int.MinValue) continue;
            var shade = (byte)(crossed % 5 == 0 ? 40 : 150);
            (rgb[at * 3], rgb[at * 3 + 1], rgb[at * 3 + 2]) = (shade, shade, shade);
        }
    }

    return (width, height, rgb);
}

// A drawing's pixels each the plain average of a square of samples on a side, by averaging in the
// sRGB bytes the drawing holds, which keeps a white ground white. Rows and columns the square does
// not fill are left out.
static (int Width, int Height, byte[] Rgb) Smooth((int Width, int Height, byte[] Rgb) drawing, int samples)
{
    var (width, height) = (drawing.Width / samples, drawing.Height / samples);
    var rgb = new byte[width * height * 3];
    for (var y = 0; y < height; y++)
    {
        for (var x = 0; x < width; x++)
        {
            for (var channel = 0; channel < 3; channel++)
            {
                var sum = 0;
                for (var v = 0; v < samples; v++)
                {
                    for (var u = 0; u < samples; u++)
                        sum += drawing.Rgb[((y * samples + v) * drawing.Width + x * samples + u) * 3 + channel];
                }

                rgb[(y * width + x) * 3 + channel] = (byte)((sum + samples * samples / 2) / (samples * samples));
            }
        }
    }

    return (width, height, rgb);
}

// The tiles' triangles drawn by a depth buffer in an orthographic view turned about up by the yaw
// and tipped down by the pitch, each pixel lit by its corners' normals, on white.
static (int Width, int Height, byte[] Rgb) Draw(IReadOnlyList<LandscapeMesh> tiles, Func<Vector3, Vector3> tint, Func<Vector3, Vector3?> normalAt, float yaw, float pitch, Vector3 sun, int width, Func<int, Vector3>? tileTint = null, bool edges = false, IReadOnlyList<(Vector3 Place, Vector3 Color, bool Ring)>? marks = null)
{
    var turn = Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateRotationX(pitch);
    var corners = tiles.Select(tile => tile.Positions.Select(p => Vector3.Transform(p, turn)).ToArray()).ToArray();
    var all = corners.SelectMany(c => c).ToArray();
    var (left, right) = (all.Min(p => p.X), all.Max(p => p.X));
    var (bottom, top) = (all.Min(p => p.Y), all.Max(p => p.Y));
    const int margin = 16 * Samples;
    var scale = (width - 2 * margin) / (right - left);
    var height = (int)MathF.Ceiling((top - bottom) * scale) + 2 * margin;
    var depth = new float[width * height];
    Array.Fill(depth, float.NegativeInfinity);
    var rgb = new byte[width * height * 3];
    Array.Fill(rgb, (byte)255);

    for (var t = 0; t < tiles.Count; t++)
    {
        var (tile, turned) = (tiles[t], corners[t]);
        var screen = turned.Select(p => new Vector3(margin + (p.X - left) * scale, margin + (top - p.Y) * scale, p.Z)).ToArray();
        var tints = tile.Positions.Select(p => tileTint is null ? tint(p) : tileTint(t)).ToArray();
        for (var i = 0; i < tile.Indices.Length; i += 3)
        {
            var (a, b, c) = (tile.Indices[i], tile.Indices[i + 1], tile.Indices[i + 2]);
            var (pa, pb, pc) = (screen[a], screen[b], screen[c]);
            var area = Edge(pa, pb, pc);
            if (area == 0f) continue;
            var (x0, x1) = ((int)MathF.Max(0, MathF.Floor(MathF.Min(pa.X, MathF.Min(pb.X, pc.X)))), (int)MathF.Min(width - 1, MathF.Ceiling(MathF.Max(pa.X, MathF.Max(pb.X, pc.X)))));
            var (y0, y1) = ((int)MathF.Max(0, MathF.Floor(MathF.Min(pa.Y, MathF.Min(pb.Y, pc.Y)))), (int)MathF.Min(height - 1, MathF.Ceiling(MathF.Max(pa.Y, MathF.Max(pb.Y, pc.Y)))));
            for (var y = y0; y <= y1; y++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    var p = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    var (wa, wb, wc) = (Edge(pb, pc, p) / area, Edge(pc, pa, p) / area, Edge(pa, pb, p) / area);
                    if (wa < 0f || wb < 0f || wc < 0f) continue;
                    var z = wa * pa.Z + wb * pb.Z + wc * pc.Z;
                    // The view looks down the turned frame's negative Z, so the nearest is the
                    // largest.
                    if (z <= depth[y * width + x]) continue;
                    depth[y * width + x] = z;
                    var normal = normalAt(wa * tile.Positions[a] + wb * tile.Positions[b] + wc * tile.Positions[c])
                        ?? Vector3.Normalize(wa * tile.Normals[a] + wb * tile.Normals[b] + wc * tile.Normals[c]);
                    var ground = wa * tints[a] + wb * tints[b] + wc * tints[c];
                    var lit = ground * (0.3f + 0.7f * MathF.Max(0f, Vector3.Dot(normal, sun)));
                    // A drawing with edges shows its triangles' edges a pixel thick, so that how
                    // many corners a level keeps, and where they moved, can be counted.
                    if (edges)
                    {
                        var nearest = MathF.Min(wa * area / MathF.Sqrt((pc.X - pb.X) * (pc.X - pb.X) + (pc.Y - pb.Y) * (pc.Y - pb.Y)),
                            MathF.Min(wb * area / MathF.Sqrt((pa.X - pc.X) * (pa.X - pc.X) + (pa.Y - pc.Y) * (pa.Y - pc.Y)),
                                wc * area / MathF.Sqrt((pb.X - pa.X) * (pb.X - pa.X) + (pb.Y - pa.Y) * (pb.Y - pa.Y))));
                        if (MathF.Abs(nearest) < 0.75f) lit *= 0.45f;
                    }

                    var at = (y * width + x) * 3;
                    (rgb[at], rgb[at + 1], rgb[at + 2]) = (Byte(lit.X), Byte(lit.Y), Byte(lit.Z));
                }
            }
        }
    }

    // Marks go over the finished picture, a dot or a ring about three pixels across, drawn at
    // the turned place of a corner whatever lies over it.
    foreach (var (place, color, ring) in marks ?? [])
    {
        var turned = Vector3.Transform(place, turn);
        var (cx, cy) = (margin + (turned.X - left) * scale, margin + (top - turned.Y) * scale);
        var radius = 4f * Samples;
        for (var y = (int)MathF.Max(0, cy - radius - 2); y <= (int)MathF.Min(height - 1, cy + radius + 2); y++)
        {
            for (var x = (int)MathF.Max(0, cx - radius - 2); x <= (int)MathF.Min(width - 1, cx + radius + 2); x++)
            {
                var d = MathF.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                if (ring ? MathF.Abs(d - radius) > 0.8f * Samples : d > radius) continue;
                var at = (y * width + x) * 3;
                (rgb[at], rgb[at + 1], rgb[at + 2]) = (Byte(color.X), Byte(color.Y), Byte(color.Z));
            }
        }
    }

    return (width, height, rgb);
}

static float Edge(Vector3 a, Vector3 b, Vector3 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);

// A linear share as an sRGB byte, by sRGB's own curve.
static byte Byte(float linear)
{
    var v = Math.Clamp(linear, 0f, 1f);
    var encoded = v <= 0.0031308f ? 12.92f * v : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f;
    return (byte)MathF.Round(255f * encoded);
}

// A PNG of 8-bit RGB, each row with no filter, deflated whole.
static void WritePng(string path, (int Width, int Height, byte[] Rgb) picture)
{
    using var file = File.Create(path);
    file.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
    var header = new byte[13];
    System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header, picture.Width);
    System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), picture.Height);
    (header[8], header[9]) = (8, 2);
    Chunk(file, "IHDR", header);
    using var packed = new MemoryStream();
    using (var deflate = new ZLibStream(packed, CompressionLevel.SmallestSize, leaveOpen: true))
    {
        for (var y = 0; y < picture.Height; y++)
        {
            deflate.WriteByte(0);
            deflate.Write(picture.Rgb, y * picture.Width * 3, picture.Width * 3);
        }
    }

    Chunk(file, "IDAT", packed.ToArray());
    Chunk(file, "IEND", []);
}

static void Chunk(Stream file, string kind, byte[] data)
{
    Span<byte> word = stackalloc byte[4];
    System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(word, data.Length);
    file.Write(word);
    var named = System.Text.Encoding.ASCII.GetBytes(kind).Concat(data).ToArray();
    file.Write(named);
    System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(word, Crc(named));
    file.Write(word);
}

// The CRC-32 a PNG chunk ends with, over its kind and its data.
static uint Crc(byte[] bytes)
{
    var crc = 0xFFFFFFFFu;
    foreach (var b in bytes)
    {
        crc ^= b;
        for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
    }

    return ~crc;
}

// The picture recipe's one picture, a ridge along X with a valley cut across it, drawn as a
// function of the texel, which an engine would read from a file.
sealed class DrawnPictures : ILandscapePictures
{
    public HeightPicture? Heights(string name)
    {
        if (name == "ramp") return new HeightPicture(2, 2, [0f, 1f, 0f, 1f]);
        if (name != "ridge") return null;
        var shares = new float[64 * 32];
        for (var z = 0; z < 32; z++)
        {
            for (var x = 0; x < 64; x++)
            {
                var across = (z - 15.5f) / 15.5f;
                var ridge = MathF.Max(0f, 1f - across * across * 1.6f);
                var valley = MathF.Min(1f, MathF.Abs(x - 40f) / 6f);
                shares[z * 64 + x] = ridge * (0.35f + 0.65f * valley);
            }
        }

        return new HeightPicture(64, 32, shares);
    }
}
