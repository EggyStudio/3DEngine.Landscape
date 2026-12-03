[Devlog](https://github.com/EggyStudio/3DEngine.Landscape/blob/main/DEVLOG.md) [Cheatsheet](https://github.com/EggyStudio/3DEngine.Landscape/blob/main/CHEATSHEET.md)

# Landscape

![A heightfield of noise and two hills before hydraulic erosion, and after it](.github/assets/readings/2026-11-25-readme-erosion.webp)

A heightfield of noise, a dome and a cone, drawn lit from one side before hydraulic erosion and after 150,000 droplets have cut channels into the hills.

Landscape is a library any engine on .NET takes as a git submodule, for a heightfield whose recipe
is an ordered list of stamps and procedural operations applied again on each change, erosion among
them, with vegetation placed through Vegetation by slope, height and a density map, and a splat map
over a few materials. It references no engine, and an engine whose recipes stamp pictures implements
the one interface it declares, `ILandscapePictures`, where it binds the module.

## What it holds

| Type | What it is |
|---|---|
| `Heightfield` | Heights in meters on a grid of points, columns along X and rows along Z with Y up about the field's middle, sampled anywhere for a height, a normal and a slope, and met by a ray in `Heightfield.Raycast`, which gives a `RayHit` where the ray first meets the drawn ground |
| `Recipe` | A field's size and its ordered steps, each a `LandscapeStep`, a stamp or an operation of the module's, built from flat ground each time |
| `Stamp` | A shape, `StampShape`, pressed in at a place with a radius and a height and met by a blend, `StampBlend` |
| `Noise`, `Terrace`, `Smoothing`, `ThermalErosion`, `HydraulicErosion` | The procedural operations, fractal gradient noise from a seed, terraces with a flat tread, a binomial blur, ground slumping to its talus, and droplets from a seed cutting channels and filling the feet of slopes |
| `RidgeErosion` | Ridges laid down the slope of the ground a recipe has built so far, a few octaves of them, each finer one turned by the slope the coarser ones left, a port of the shader of the post "Fast and Gorgeous Erosion Filter" by Rune Skovbo Johansen (runevision) of 2026-03-30, at https://blog.runevision.com/2026/03/fast-and-gorgeous-erosion-filter.html and on Shadertoy as wXcfWn, taken from a copy of its source, whole in `Landscape/RidgeErosion.cs`, whose header carries the post's notice, the shader being under the Mozilla Public License 2.0 as the module is, its sine and cosine polynomials so that the heights are the same to the bit on every system, reading one point away so that a recipe of it builds in tiles |
| `LandscapeTile` | A window of a recipe's field built alone, by `Recipe.BuildTile` for a square of cells with the row it shares with its neighbor or by `Recipe.BuildWindow` for any rectangle, its points equal to the whole's in every bit, with where it lies in the whole's columns and rows and where its middle lies in meters, for a host that streams a world a tile at a time, which `Recipe.CanTile` says a recipe allows, a hydraulic erosion, a river or a road reaching the whole field and refusing it |
| `LandscapeBuilder` | A recipe built and built again after each change from the first step that changed, each rebuild giving a `LandscapeChange` with the `LandscapeArea` of points it changed and the tiles that reaches |
| `ErosionTrace` | What a hydraulic erosion's droplets left, a water-passed value a point normalized so that 1 is the field's mean and the meters of sediment laid, taken by `HydraulicErosion.Erode`, by a builder given `BuildOptions.KeepErosion` as `LandscapeBuilder.Erosion`, or into a `BuildContext`, and read by a rule's range of flow in `SplatMap.Of` and `Placement.Keep`, a rule's range of curvature taking `Heightfield.Curvature`, positive in a hollow and negative on a ridge |
| `SplatMap` | A weight a point for each of up to eight materials by a `SplatRule` each, a range of height, of steepness, of curvature and of the erosion's flow with blends, summing to one, and the same as RGBA bytes four materials a layer, summing to 255 |
| `Masked` | A step scaled by a picture of weights over a rectangle, turned by quarter turns as a picture stamp's, read through `ILandscapePictures`, a painted one or a `DensityMap` given by `ToPicture`, so the step acts on part of the field, a weight of one taking its change whole and nothing leaving the ground |
| `Stroke`, `StrokeEffect` | A pass of a hand kept as a step, a path of points across the ground with a radius, a falloff and a strength, which raises the ground, lowers it, presses it flat to a height or smooths it along the path, applied where it stands in the recipe and read and written as JSON like every step, with no editor and no input, which a host brings |
| `Bed`, `River`, `Road` | A river's bed or a road laid along a path of points across the ground, a width of floor level across the path and a bank over which the ground comes back to its own height, the river's floor never rising along its path and cut a depth below the ground, the road's following the ground within a grade, applied where it stands in the recipe and read and written as JSON like every step |
| `Hole` | A hole in the ground, the cells whose middles lie within its radius, which no tile draws and no ray meets, for a cave's or a tunnel's mouth an engine fills with a mesh of its own, the field's `Heightfield.Holes` carrying the cells |
| `PictureStamp` | A picture's heights pressed in over a rectangle, a share of its height a texel, drawn toward by a blend, faded in over an edge and turned by quarter turns, the picture a `HeightPicture` the engine reads through `ILandscapePictures` |
| `NormalMap` | The field's normals as RGBA bytes, a texel a point, the way up in the field's axes from minus one at 0 to one at 255, written again over a change, which lights a tile drawn far off at the field's own detail |
| `Scatter` | The places of a rectangle for a planting, a seed each, one to a square cell moved off its middle by a draw so that no two lie nearer than a least spacing, which a place's cell and the seed alone decide |
| `Placement`, `PlacementRule`, `DensityMap` | The places a planting gives, as a place and a seed each, kept by a rule's ranges of height, steepness, curvature and flow and a density map, painted or taken from a splat material, and lifted onto the ground as `Planted` with the ground's normal, a size between two limits and a yaw, drawn from its seed |
| `LandscapeGeometry` | The field cut into square tiles of triangles, each a `LandscapeMesh` of positions, normals, texture coordinates over the whole field, indices with their 16-bit `ShortIndices` and its bounds, at a step of every point or coarser with a skirt below its edges for a tile drawn far off |
| `LandscapeLod`, `LandscapeNode`, `LandscapeEdges`, `LandscapeFrustum` | A continuous level of detail on the CPU: from the eye's place and a screen error a host names, a quadtree of squares of the field to draw, each tile a leaf and each level above it the same grid over twice the width, with its level, its box, its error, the distances between which its corners move to the coarser grid and the edges that meet a coarser neighbor, those a view's planes leave out dropped, with the ranges grown so that no neighbor is more than a level off and no crack opens, and the one grid's indices every node shares, its skirt hung along the field's outer edge alone |

A recipe gives the same heights to the bit on Linux, Windows and macOS, since its steps use only
the arithmetic IEEE 754 rounds alike on every system, and a test holds a recipe's heights to a hash
on each of them. The module gives out arrays, from which an engine builds its own meshes and bodies.

`build/reading.cs` draws a recipe's field on the CPU, oblique, from above and in contours, as the
pictures of a reading, with no window and no GPU. `--no-cache` builds the library again, since a
file-based program's cached build does not follow a change to a project it references:

```bash
dotnet run --no-cache build/reading.cs -- <folder> <stamps|erosion-before|erosion-after|ridges-before|ridges-after|droplets-before|droplets-after|splat|placement|picture|distance|distance-bare|far-fine|far-corners|far-mapped|holes|masked|lod>
```

`build/bench.cs` builds a recipe of every step at 513, 1,025, 2,049 and 4,097 points a side and
prints each stage's time and bytes a point, the level of detail's reckoning, and the time and the
nodes of a frame's selection over ten eyes, a timing to run alone on the machine:

```bash
dotnet run -c Release --no-cache build/bench.cs -- <numbers.json>
```

## Taking it into an engine

An engine adds the repository as a git submodule under `modules/` and references its project, here
from a project one folder below the engine's root.

```bash
git submodule add https://github.com/EggyStudio/3DEngine.Landscape.git modules/Landscape
```

```xml
<ProjectReference Include="..\modules\Landscape\Landscape\Landscape.csproj" />
```

The project builds the assembly `3DEngine.Landscape`, whose types are in the namespace `Landscape`.

A clone of the engine fetches the module with `git clone --recurse-submodules`, or with
`git submodule update --init` in a clone made without it, and a workflow checks it out with
`submodules: true` on `actions/checkout`. A change the engine uses is committed and pushed here
before the engine's commit that moves its pointer, so the engine's history never names a commit
this repository does not have.

## Binding it in your engine

The module needs nothing of an engine but the pictures a `PictureStamp` names. It declares one
interface, `ILandscapePictures`, through which the engine gives a picture's heights by its name as
a `HeightPicture`, read from its own files, and it calls no renderer, window, scheduler or file
system. What it gives out is arrays of .NET's own types and `System.Numerics`' vectors, which an
engine turns into its own meshes, textures and bodies, and any engine on .NET 10 binds it so. A
recipe with no picture stamp needs no interface at all, as the smallest binding below shows.

### Conventions

| What | The module's convention |
|---|---|
| Units | Meters for every length and height |
| Axes | Y up and right-handed, the field's columns along X and its rows along Z, about the field's middle |
| Winding | A tile's triangles run counter-clockwise seen from above, the front faces with Y up and right-handed axes |
| Heights | A row at a time, each row along X and the rows along Z, the order a physics heightfield takes, and a field with holes gives `Heightfield.Holes` beside them, a cell between four points a row at a time, which a physics that takes holes takes as it is |
| Texture coordinates | U along X and V along Z, from nothing at the field's first point to one at its last |
| Splat layers | RGBA bytes, a texel a point, four materials' weights a layer, linear values and not sRGB color |
| Distance | A binding picks each tile's step itself, by its distance or by the error on screen it accepts, `LandscapeGeometry.StepError` giving the meters a tile at a step stands off the field's points, and hangs every tile's skirt at the depth `LandscapeGeometry.SkirtDepth` gives for the coarsest step it draws, so tiles at different steps meet with no crack, or takes `LandscapeLod`'s selection of nodes, which holds the ranges of each level from the error and the corners' morph between them |
| Pictures | A row at a time from the stamp's least Z, each along X, the order an image file is read from its top, its gray a share of the stamp's height |
| Recipes | JSON on a `Stream`, by `Recipe.Write` and `Recipe.Read`, format 1, each step by its kind and each number as the shortest text that reads back to the same float |
| Light and color | None, the module holds no light, no color and no exposure |
| Threads | A build runs on the thread that calls it, stops on its cancellation token, and shares the rows of its stamps, noise, terraces and smoothing, and a splat map's and the tiles', among the threads a `BuildOptions` allows, the erosions on one, so it gives the same bits at any count; it reports each step it applies as a `BuildProgress`, and one builder serves one thread at a time |

An engine with Z up and right-handed axes takes a corner `(x, y, z)` as `(x, -z, y)`, a turn about
X that keeps the winding. An engine with left-handed axes and Y up takes it as `(x, y, -z)`, and an
engine with left-handed axes and Z up as `(x, z, y)`; either is a mirror, so it takes each
triangle's corners in the other order as well. Normals turn as positions do, and an engine whose
unit is not the meter scales positions and heights by its units a meter.

A splat layer has a texel a point, its middle half a texel in from the edge, so a tile's texture
coordinates sample it as `uv * (n - 1) / n + 0.5f / n`, where `n` is the field's columns for U and
its rows for V.

### The smallest binding

The engine's side is four calls of its own, one making a tile's mesh, one uploading a splat layer
as a texture and one a rectangle of it, and one giving the heights to its physics, here on an
object named `engine`. The module builds the recipe, cuts the field into tiles and, after an edit,
says which tiles and which texels the edit reached.

```csharp
var builder = new LandscapeBuilder(recipe);
var field = builder.Field;
foreach (var tile in LandscapeGeometry.Tiles(field))
    engine.MeshTile(tile.Column, tile.Row, tile.Positions, tile.Normals, tile.Uvs, tile.Indices);
var splat = SplatMap.Of(field, rules);
for (var layer = 0; layer < splat.Layers.Count; layer++)
    engine.SplatLayer(layer, splat.Columns, splat.Rows, splat.Layers[layer]);
engine.CollisionHeights(field.Columns, field.Rows, field.Spacing, field.Heights);

// After an edit, the tiles the change reached are made again and the rest kept, the
// splat layers' texels it reached are weighed again and given, and so are the heights.
var change = builder.Rebuild(edited);
field = builder.Field;
if (change.Changed is { } area)
{
    foreach (var (column, row) in area.Tiles(field))
    {
        var tile = LandscapeGeometry.Tile(field, column, row);
        engine.MeshTile(column, row, tile.Positions, tile.Normals, tile.Uvs, tile.Indices);
    }

    if (splat.Update(field, area) is { } weighed)
    {
        for (var layer = 0; layer < splat.Layers.Count; layer++)
            engine.SplatRegion(layer, weighed, splat.Columns, splat.Layers[layer]);
    }

    engine.CollisionHeights(field.Columns, field.Rows, field.Spacing, field.Heights);
}
```

### Morphing a corner of the level of detail

A host that draws `LandscapeLod`'s nodes gives its vertex program each node's level, its first
column and row, its step and its morph start and end, and each vertex its place in the node's grid.
The corner's column and row in the field are the node's first plus the place times the step. The
vertex program reckons the distance from the eye to the corner's own point of the field, at the
height the field has there, and not to the place the corner moves to, so that the two nodes sharing
a corner agree on how far it has moved. It reads the height by interpolating the field's heights
between the four points about the moved place, linear along each axis, and takes the position as
the place times the spacing from the field's middle. A node at its range's end has the corners of
its parent's grid to the bit, so a node and its parent meet with no gap and no skirt between
levels. The module gives the function as `LandscapeLod.Morph`, called for the column and again for
the row with the one distance, and the text below is the same line for line in C# and in Slang,
where `place` may as well be a `float2`.

```csharp
float step = 1 << level;
float amount = end > start ? Math.Clamp((distance - start) / (end - start), 0f, 1f) : 0f;
float cell = MathF.Floor(place / step);
float odd = cell - 2f * MathF.Floor(cell * 0.5f);
return place - odd * (step * amount);
```

```slang
float step = exp2(float(level));
float amount = end > start ? saturate((distance - start) / (end - start)) : 0.0;
float cell = floor(place / step);
float odd = cell - 2.0 * floor(cell * 0.5);
return place - odd * (step * amount);
```

A node of the coarsest level has an infinite start and end, so its amount is nothing.

### Fitting the grid to a node

Every node, whatever its level, is the same grid of `TileCells + 1` corners a side, so a host holds
one vertex buffer of the grid's places, the column and the row of each corner in the node, and
draws every node with it, the node's level, first column and row and morph range going to the
vertex program a node at a time. `LandscapeLod.Indices` gives the triangles, one array shared by
every node whatever its level that lies on the same outer edges of the field, so a host holds at
most nine of them, since a node lies on none of the field's edges, on one or at a corner on two.
`LandscapeLod.Outer` names those edges for a node. No skirt hangs inside the field, since the morph
leaves no crack there, and along an outer edge the array adds a corner below each edge corner,
counted by `LandscapeLod.Corners` and placed as the corner above it, moved by the morph with it and
then lowered by `LandscapeLod.Skirt`, which hides the gap a neighboring field's grid leaves at
another level and the field's side seen from the ground.

```csharp
foreach (var node in lod.Select(eye, frustum))
{
    var outer = lod.Outer(node);
    engine.DrawGrid(grid, lod.Indices(outer), lod.Corners(outer), node, lod.Skirt);
}
```

## Building and testing

The tests take the checks every module keeps from the Tools module, a git submodule under
`modules/Tools`, so a clone fetches it with `git clone --recurse-submodules`, or with
`git submodule update --init` in a clone made without it. With the .NET 10 SDK:

```bash
dotnet build Landscape.slnx
dotnet test Landscape.Tests
```

## License

The Mozilla Public License 2.0, in [LICENSE](LICENSE).
