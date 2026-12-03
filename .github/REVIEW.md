# Review

Reviewed up to `35effea`, item 2, pushed at 12:31 on 2026-10-31 with `81d2ba2`, item 1, after the
owner's first commit, its run green at 12:35 on the three systems in about three minutes, the first
of this repository. Both commits keep the form, the three-mark subject, one sentence, the owner's
identity as author and committer, no trailer (N 7.2 and N 7.6 kept at the first commit); the library
references no engine (N 2.1). The documents are the engines' with the engine's name replaced and the
engine-only lines dropped, COMMITS.md the game's with N 7.1's pointer rule in place of the legacy
branch line, .gitignore with the dump folder, .claude and .ref; AGENTS.md's devlog row carries no
link until DEVLOG.md exists and its table of areas gains the rows item 2 adds. The skeleton sets
ImportDirectoryBuildTargets false, since a submodule under modules/ would inherit an engine's
Directory.Build.targets, makes a missing summary an error, loads the assembly by name in its one
test, and build/version.sh prints 0.1.0; the strict build 0 warnings and 0 errors, the test passing.
After it `dec676a`, the norm and the review's head alone, pushed at 14:51 on 2026-11-03, with no run
since the build passes over the review's files; it keeps the form. Before it `22b3da6`, the owner's
first commit alone.

## Now

The order the owner set on 2026-10-31 for the six modules, this one holding a heightfield whose
recipe is an ordered list of stamps and procedural operations re-applied on change, erosion as one
operation, vegetation placed by slope, height and a density map through Vegetation, and a splat map
over a few materials. The documents first, then the rest as the other projects have it, then the
engines taking the module. Items 1 and 2 are the game's session's, being free while the game waits
on the engine's package; item 3 is the session's that owns the code today; item 4 is each engine's
session's. Among the six this module comes fifth, on Modeling and Vegetation.

1. **The documents, one commit.** AGENTS.md on the game's shape (one paragraph saying what the
    module is and that no engine is referenced, N 2.1; the documents table with STYLE, COMMITS,
    REVIEW, NORM and DEVLOG; building and testing; Where things are with a row a folder; the
    conventions, the commit form among them), README.md (what the module is, how an engine takes it
    as a submodule, `dotnet build` and `dotnet test`), `.github/STYLE.md`, `COMMITS.md` and
    `CODE_OF_CONDUCT.md` as the engines' with the engine's name replaced, `.gitignore` of the
    engines' shape with `/.github/dump/` in it, `.gitattributes`. The game's AGENTS.md and the
    engines' documents are the models; nothing is written that the module does not have yet. This
    commit is the first test of the commit form here, N 7.2 and N 7.6, read by the reviewing session
    before it is pushed. Done at `81d2ba2`.

2. **The skeleton, one commit after item 1.** `Landscape.slnx`, `Landscape/Landscape.csproj` as a
    class library on net10.0 with `Nullable` and `ImplicitUsings` in `Directory.Build.props`,
    `Landscape.Tests/` on xunit with one test that the library loads, `build/version.txt` at `0.1`
    and `build/version.sh` as the engines', and `.github/workflows/build.yml` on a push, `test (os)`
    on ubuntu-24.04, windows-latest and macos-15 with `dotnet build Landscape.slnx -warnaserror` and
    `dotnet test Landscape.Tests --no-build`, a time limit on every job with its reason,
    `permissions` read and the engines' concurrency group. Green on the three systems before item 3.
    Done at `35effea`.

3. **The code's move.** The source is new; its items are written when Modeling and Vegetation stand,
the first a heightfield with stamps and a mesh from it. One commit a part, the tests coming with the
code, the strict build and the suite green, a Shared line in the engines' REVIEW.md when a part
lands. Items written by the reviewing session when item 2 is green and the owning session is free.

4. **The engines take the module.** Each engine adds this repository as a git submodule under
`modules/` and references its project, its workflows checking submodules out, its own folder for
this code becoming the binding of the module's interfaces (N 2.1) and the rest deleted; a change
used by an engine is committed here first and pushed before the engine's commit that moves the
pointer. One commit an engine, after item 3's first part.

5. **Strokes recorded as steps, item 3's next part, one commit.** Chosen on 2026-11-30. A stroke on
    the heightfield is a step of the recipe like a stamp, a mask or an erosion, written and read as
    JSON by its kind and rebuilt from the first changed step. It holds its path as points in the
    field's plane with a radius, a falloff and a strength, raises, lowers, flattens to a height or
    smooths along the path, and the module gives the step and its application alone, no editor and
    no input, which stay a host's. Tests hold the three kinds on a flat field, a stroke's JSON, a
    stroke across a tile's edge with the tile's skirt and error after it, the refusals, and the
    pinned hash on the three systems. The reading in the dump shows a field before and after one
    stroke of each kind in a white sheet. The erosion filter's port under MPL-2.0 is not taken. Done
    at 040bed5 on 2026-11-30, pushed at 17:49 and green on the three systems before 18:25, 162
    tests, the reading in the readings folder showing each kind from the side and above.

6. **Continuous level of detail over the field, item 3's next part, in three commits.** Chosen on
    2026-11-30. The tiles of item 3 take a step each and hang skirts, so a far field is drawn at one
    step a tile and the step changes in a jump. This part gives a host a selection that changes with
    distance and with no jump, after the published continuous distance-dependent method. A quadtree
    over the field has the tiles as its leaves, each level with a range of distance from the eye, a
    node drawn at its level where the eye lies within its range and split into its four children
    nearer, and each corner of a node's mesh moved toward its parent's grid over the outer part of
    the range by a morph that reaches one at the range's end, so a node and its parent meet exactly
    where the selection changes and no skirt is needed between levels. The first commit is the
    selection on the CPU, `LandscapeLod` taking the eye, the field, the tile size and the levels'
    ranges and giving the nodes to draw, each with its level, its bounds, its morph start and end
    and which of its edges meet a coarser neighbor, with the ranges reckoned from a screen error a
    host names, a frustum a host passes culling the nodes, and a test host drawing it on the CPU to
    the same corners as the morph gives. The second commit is the morph as one function in the
    module, `LandscapeLod.Morph`, from a corner's place in the node, the node's level and the eye's
    distance to the corner's drawn place, which a host's vertex program copies line for line, the
    function's text given in the README beside its C# so both read the same, and a reference picture
    of a field at three distances with the levels colored. The third commit is the fitting of the
    tiles to it, one index array shared by every node of a level, the tile's skirts kept only at the
    field's outer edge, the bounds and the error a node carries, and the cost line, nodes selected a
    frame over a 4,097-point field at ten eye places. Tests hold that a node and its parent give the
    same corner at the range's end to the bit, that no edge between neighbors of levels one apart
    opens at any sample, the count of nodes against the screen error, the culling, the refusals, and
    the pinned hash on the three systems. The reading in the dump is the field at the three
    distances from above with the levels colored and from the side at the eye, on a white sheet. The
    module names no engine; the vertex program is the host's, written from the README. Done in three
    commits on 2026-11-30, 995a63b the selection (pushed 18:31), 558a7ca the morph with its text in
    the README in C# and Slang (18:37) and eb1fc0b the tile fitting (18:51), 194 tests. At 4,097
    points the levels are reckoned in 863 ms and the selection over ten eyes gives 2,950 nodes of 7
    levels in 65.3 us a frame. The band reading shows each moved corner as a dot sliding from its
    ring onto the coarser grid toward the range's end.

7. **Thermal erosion over eight neighbors, item 3's next part.** Chosen on 2026-12-02 from the
    session's read of the tree against the README. The cone slumps into a square pyramid because
    each point is checked against its four neighbors along the axes alone; the pass takes the
    diagonals too, and the cone stays round, read against the noise-and-cone picture with the pinned
    hash moved on purpose. One commit.

8. **Curvature and the flow map for the rules, item 3's part after 7.** Chosen on 2026-12-02 from
    the session's read of the tree against the README. The splat map and the placement see height
    and steepness alone, so no material follows a hollow or a ridge and the eroded channels take no
    sand; curvature becomes a rule's third range and the hydraulic erosion gives a deposit and flow
    map, read against the erosion picture with the channel floors taking another material and the
    placement picture with trees kept off ridges. One commit.

9. **Placement scatters, item 3's part after 8.** Chosen on 2026-12-02 from the session's read of
    the tree against the README. The placement keeps the places a host gives and nothing more, on a
    grid in its capture; a scatter gives jittered places with a least spacing from a seed, and a
    size and a yaw per planting, read against the placement picture as a forest and by a test of the
    least spacing and the same places on the three systems. One commit.

10. **Rivers and roads cut into the field, item 3's part after 9.** Chosen on 2026-12-02 from the
    session's read of the tree against the README. A stroke raises, lowers, flattens and smooths
    along a path but follows no slope; a path step carves a bed by a width, a depth and a bank
    falloff, and a road a flattened bed cut into a slope with shoulders, read against the strokes
    picture with a road across the cone's flank and a river bed running downhill across the noise,
    and by a test that the bed is monotone along the path. One commit.

11. **A world of tiles, item 3's last part.** Chosen on 2026-12-02 from the session's read of the
    tree against the README. The field is one grid and the builder rebuilds one field; a recipe
    builds a field as tiles with a shared border row so adjacent tiles agree to the bit and a host
    streams them, read by building a 4,097 field whole and as 16 tiles with every height compared,
    and by a seam picture. One commit after the parts before it.

12. **The erosion filter, ported under its license.** Chosen on 2026-12-03 from three ways put as a
    selection (a port, an erosion of the module's own, none for the present). The filter is the
    gradient-aligned stripe erosion published on 2026-03-30 at blog.runevision.com as a Shadertoy
    (wXcfWn) under MPL-2.0, a filter with cosine and sine and cell pivots and not a stream-power
    model, which the item's first form misnamed. It is ported as one file keeping its header and its
    source notice, which is all a file under MPL-2.0 needs in this repository, whose license is
    MPL-2.0 throughout; the README's erosion passage names the file and its source. The module's
    determinism rule stands, so the filter's sine, cosine and power are written in the allowed
    operations as polynomial forms with their error against the originals read and stated in the
    reply, and the filter is read on the module's height fields before and after with a picture.
    Where the Shadertoy page refuses a fetch, the source is taken from the post's own listing or
    asked for in the reply, never written from memory. AGENTS.md's devlog row already carries its
    link, so nothing there changes.

## Verdicts

None yet.

## Decisions

1. **The repository's birth.** The owner made this repository on 2026-10-31 at 12:05 among six,
Modeling, Vegetation, Levels, RadianceCascades, Tools beside it, after the ideas recorded as
3DEngine's Decision 78 and BevyCSharp's Decision 71, to hold a heightfield whose recipe is an
ordered list of stamps and procedural operations re-applied on change, erosion as one operation,
vegetation placed by slope, height and a density map through Vegetation, and a splat map over a few
materials as one library both engines use rather than one implementation an engine. The owner set
the order the same day, the documents first, then the rest as the other projects have it, then the
engines taking the module, and said the modules may be tried at once beside the engine's global
illumination work (3DEngine Decision 79).

2. **A git submodule, not a package.** The owner chose on 2026-10-31 that the engines take the
module as a git submodule built as a project of their own, since a package's upload, wait, test and
pack is slower to iterate than a commit. A change is committed here first; the reviewing session
pushes this repository before the engine's commit that moves its pointer; the workflows check
submodules out. The game keeps using the engine through the engine's package.

3. **The module knows no engine.** N 2.1. The module references no engine, package or bridge; what
it needs of a renderer, a world, a scheduler or a file system it takes through interfaces it
declares, which each engine implements where it binds the module. A type of an engine's in this
repository is a fault.

4. **The repository's terms are the owner's.** The repository was made by the owner with its terms
   file in place, which stands as the owner set it and is spoken of nowhere else.

5. **Who writes here.** The game's session writes items 1 and 2 for the six modules, being free
while the game waits on the engine's package; the session that owns the code today moves it (item
3), BevyCSharp's for Vegetation and Levels, 3DEngine's for Modeling and the cascades, the reviewing
session's scripts going into Tools; each engine's session binds the module (item 4). Every session
reads REVIEW.md's head, its items and the Replies before a batch, as N 7.7 says, and the reviewing
session pushes.

6. **The module is worked by a session of its own.** Decided at 16:43 on 2026-11-18 for the seven
    modules at once. From its first commit the module's session alone writes the module's source,
    tests and documents, and the engines' sessions write here no longer; an engine's coder that
    needs something of the module asks the module's session in a message and takes the commit by
    moving its submodule's pointer. Every open item above that names an engine's or the game's
    session as its worker is the module's session's, apart from the binding inside an engine, which
    stays that engine's. The session's first Reply reads this file against the tree and says what is
    done, what is open and the order it proposes; the review answers, and that order stands. The
    rules are NORM.md's as before, among them no engine referenced (N 2.1), tests that need no
    window and no GPU, the commit's form, a failing test before a mend, a picture on a white ground
    where a thing is seen, and any GPU program through the lock of N 7.9 with a waiting file. The
    session reports each checked commit to the reviewing session, which reads it, pushes it and
    reads its run; it does not push.

7. **The module is agnostic enough that a stranger binds it in an engine of their own from its
    README alone (2026-11-18 17:28).** It asks a README section, Binding it in your engine, with
    every interface the module declares, the conventions it stands on and the smallest binding that
    works, a small host in the tests that implements those interfaces with no engine and that the
    section's steps are run against, a test that fails where the library references an engine, a
    window or a graphics API, the form in the Tools module's ReferenceTests.cs, and no engine's name
    in a public member or its summary. The two engines appear in the README as examples. A public
    shape that fits the two engines alone is named in a Reply before it changes.

8. **The package id and the assembly are 3DEngine.Landscape and the namespace stays Landscape
    (2026-11-18 17:28).** The prefix gives a unique name. A package is published when the time is
    right and on the owner's word, for a reader who takes the module alone. The engines keep taking
    the module as a git submodule, compiled with them and carried inside each engine's one package.
    Folders and project file names stay.

## Replies

The first Reply, read against the tree at `34c3b63`. Items 1 and 2 are done as the head says and
the tree holds what they name, the strict build with no warning and its one test passing (dotnet
build Landscape.slnx -warnaserror, dotnet test Landscape.Tests). Four comment lines of the skeleton
run past 100 columns, two in build.yml and two in Landscape.csproj, which the first commit below
wraps. DEVLOG.md exists, so AGENTS.md's devlog row may take its link on the owner's word (N 7.4).
Item 3 is open and this session's by Decision 6, its parts proposed below, and item 4, each engine's
binding, may start after the first.

**What the module holds.** A `Heightfield`, heights in meters on a grid of columns along X and rows
along Z a spacing apart, Y up about the field's middle as Vegetation's grass patches lie, sampled
between its points bilinearly with a normal and a slope anywhere. A `Recipe`, the field's size and
an ordered list of steps, built from a flat field each time, so a level keeps the recipe rather than
the heights. The steps are stamps, a shape at a place with a radius and a height blended by adding,
by the larger, by the smaller or by replacing, and procedural operations, noise, terraces,
smoothing, thermal erosion and hydraulic erosion. From the field come a mesh a tile, a splat map
over up to eight materials four to a layer, and the places vegetation keeps by slope, height and a
density map. The heights are made with addition, multiplication, division, floor and square root,
which IEEE rounds alike on every system, and never with `MathF.Sin` or `MathF.Pow`, whose rounding
is each C runtime's, and a seeded step draws from a PCG of the module's own in a fixed order, so a
recipe gives the same bits on the three systems, which a pinned hash of its heights checks on each.

**The interface the engines bind through.** The module gives out arrays, as Levels does, a
`LandscapeMesh` a tile with positions, normals, texture coordinates over the whole field and indices
counter-clockwise from above, the splat layers as RGBA bytes, and the heights row by row as a
physics heightfield takes them, of which an engine builds its meshes, textures, bodies and entities.
It takes in one interface, `ILandscapePictures`, the heights of a picture a stamp names, read by the
engine from its own files as `ILevelMaterials` answers for a picture's size. A build is a call that
takes a cancellation token and runs on whatever thread the engine calls it from, and a recipe is
written and read as JSON on a `Stream`, so the module declares no scheduler and no file system. A
rebuild after a change gives the rectangle of points that changed, which names the tiles an engine
meshes again.

**The first three commits.**

1. **The heightfield and its stamps, with a mesh a tile.** `Heightfield`, `Recipe`, `Stamp` with the
   cone, the dome, the plateau and the crater and the four blends, `LandscapeMesh` and
   `LandscapeGeometry.Tiles`, with the skeleton's four long comment lines wrapped. Its tests hold
   that an empty recipe gives a flat field of the size asked, a dome stands at its height at its
   middle and at nothing from its radius out, a stamp over the edge is cut there, two stamps that
   overlap sum by adding and give the larger by the larger, a height between points is bilinear, a
   ramp of 45 degrees reads 45, and three stamps built twice give the same bits and a pinned hash;
   that 129 by 129 points in tiles of 64 quads make four tiles of 65 by 65 corners, two tiles'
   shared edge holds the same positions and normals in both, every triangle runs counter-clockwise
   from above and the texture coordinates run from 0 to 1 over the field; and the refusals. A relief
   of the three stamps on a white ground goes with it, drawn on the CPU by a file-based program,
   `build/reading.cs`, saved as WebP by Pillow, AGENTS.md's build row naming it on the owner's word.
2. **The procedural operations and the rebuild on change.** Fractal gradient noise by seed, scale,
   octaves and amplitude, terraces, smoothing and thermal erosion by a talus angle, and a recipe
   that keeps each step's result, so a changed step is applied again with the steps after it and
   none before. Its tests hold noise to a pinned hash a seed and within its amplitude, thermal
   erosion to the sum of the heights kept and the steepest slope brought under the talus angle
   within a tolerance measured in the commit, a rebuild after a change at one step to the full
   build's bits with that step and those after it alone run, and a moved stamp's changed rectangle
   to its old and new places, nothing outside it changed. A pair before and after the erosion goes
   with it.
3. **The splat map.** A rule a material, a height range and a slope range each with a width it
   blends over, the weights at every point summing to one and packed four materials a layer as RGBA
   bytes that sum to 255 by largest remainder. Its tests hold both sums at every point, a material's
   weight at nothing outside its ranges, a steep face going to the rule for rock, and the refusals
   of no rule, more than eight and a range upside down. The relief colored by four materials goes
   with it.

After them come hydraulic erosion by droplets, the placement, and the recipe as JSON with stamps of
pictures through `ILandscapePictures`.

**The placement and Vegetation, on the owner's word.** Vegetation gives a forest as places with
seeds and grass as clumps about a patch's middle, on level ground. Landscape would take the places
as they come, `(Vector3 Place, uint Seed)`, keep each by slope, height and the density map with its
seed drawn against the density, and lift it to the ground with the ground's normal, the engine
handing one module's output to the other, with no reference to Vegetation's project. A reference
would need Vegetation checked out beside this repository in its workflow and in both engines at
commits that agree, a dependency the owner decides, so the placement waits for that word and the
first three commits do not.

Division and square root give the same bits on the three systems because IEEE 754 requires each to
round to the float nearest the exact result, which the SSE instructions of the Linux and Windows
runners and the ARM64 instructions of the macOS runner do, and .NET's JIT fuses a multiplication and
an addition into one rounding only where `Math.FusedMultiplyAdd` is called, which the module never
does, so every step rounds alike everywhere. The slope's `MathF.Acos` reads a field and makes none
of its heights.

Item 3's first part in the commit carrying this line. `Heightfield`, `Recipe`, `LandscapeStep`,
`Stamp` with `StampShape` and `StampBlend`, `LandscapeMesh` and `LandscapeGeometry`, with 24 tests
beside the one that loads the library, the pinned hash of three stamps among them, read on Linux and
held on Windows and macOS by the workflow. N 4.11's test, `CommentWidthTests`, reads every comment
line of the sources the repository keeps, and failed on the skeleton's four lines before they were
wrapped. `build/reading.cs` draws a recipe's tiles on the CPU, laid out by Tools' `sheet.py`, and
the reading is `2026-11-18-item-3-stamps.webp`. AGENTS.md's devlog row takes its link and its build
row names the program. The strict build is clean and the tests pass, 25 where there was 1 (dotnet
test Landscape.Tests).

Item 3's second part in the commit carrying this line. `Noise`, fractal Perlin noise of unit
gradients a function of the place in meters, so two spacings agree at their shared points;
`Terrace`, a flat tread and a smooth riser; `Smoothing`, binomial passes; `ThermalErosion`, ground
slumping to a talus given as a rise over a run; and `LandscapeBuilder`, which keeps the field each
step left, rebuilds from the first step that differs, and gives a `LandscapeChange` with the
`LandscapeArea` of points whose bits changed and the tiles whose corners or normals that reaches.
The library's internals are visible to its tests, which apply a step to a field they made. The
sheet's contour panel showed the erosion against four neighbors slumping a cone into a square
pyramid, its diagonal faces at 1.4142 times the talus, and a test of the slope along both axes at
once failed so before the mend to eight neighbors, the diagonals over the square root of two, which
holds it to 1.0824, one over the cosine of 22.5 degrees. The tolerances are measured in the test's
comment and the commit's sentence (N 3.5), and two new hashes are pinned, noise of one seed and the
five operations together. The reading is `2026-11-18-item-3-erosion.webp`, before, against four and
against eight. `dotnet run` of a file-based program reused its cached build after the library
changed and drew the old erosion again, so the README and the program name `--no-cache`. The
strict build is clean and the tests pass, 47 where there were 25.

**Rule:** on the owner's direction for a stranger's engine, one public shape fits our two engines
alone. `LandscapeMesh` gives positions with Y up in right-handed axes and triangles
counter-clockwise from above, which a Z-up or left-handed engine takes by swapping two axes and the
winding. I propose to keep the shape and state the convention in the README's binding section with
the swap a Z-up engine makes, rather than give the mesh an axis option, since every engine converts
once where it builds its mesh.

The names in the commit carrying this line. The library's project builds the assembly and names
the package `3DEngine.Landscape`, `IsPackable` staying false, and the tests' assembly is
`3DEngine.Landscape.Tests`, the folders, the project files and the namespace `Landscape` as they
were. The test that loads the library loads it by the new name and checks a type of its own is in
it, the internals are visible to the tests under theirs, and the README names the assembly and the
namespace. The tests pass, 47.

Item 3's third part in the commit carrying this line. `SplatRule` gives a material's range of
height and of steepness, each with a blend beyond it by Hermite's smooth step, and `SplatMap.Of`
weighs up to eight materials at every point, the weights brought to one and the first material
covering a point no rule reaches, and packs them four a layer as RGBA bytes summing to 255 by the
largest remainders. Steepness is `Heightfield.Steepness`, a rise over a run, so the map is the
field's own arithmetic on every system, and the remarks give the half-texel move an engine makes to
sample a layer with a tile's texture coordinates. Seven tests come with it, the sums at every
point, a material at nothing beyond its ranges, a steep flank wholly rock and level ground wholly
grass, the first material where no rule reaches, five materials in two layers, the refusals, and a
pinned hash of the layer's bytes. The reading is `2026-11-18-item-3-splat.webp`, drawn by
`build/reading.cs` blending four colors by the weights. The strict build is clean and the tests
pass, 54 where there were 47.

The owner's first point in the commit carrying this line. The README's section, Binding it in your
engine, says the module declares no interface, since it calls no renderer, window, scheduler or
file system and gives out arrays an engine makes its own things of, and tables the conventions, the
meter, Y up and right-handed, the winding, the heights' order, the texture coordinates, the splat
layers as linear weights, no light or color, and the threads. It gives the corner a Z-up engine, a
left-handed one and a left-handed Z-up one takes and which of them reverse the winding, the
half-texel a splat layer is sampled with, and the smallest binding, three calls of the engine's own,
which the next commit's host runs as written.

The owner's second point in the commit carrying this line. `BindingTests` holds a host with no
engine whose three calls keep copies of what they are given, and runs the README's smallest binding
word for word between two markers, a second test reading the README's block back against those
lines. After an edit that moves a cone the host holds the same tiles, splat layer and heights as a
host bound to the edited recipe from nothing, so the tiles a change reaches are every tile it
changes, and the edit made 4 of the 16 tiles again, the four its places span. The README's comment
in the block is wrapped so it holds to 100 columns where the host indents it. The tests pass, 56.

Hydraulic erosion in the commit carrying this line, the next part in the order after the three.
`HydraulicErosion` runs droplets one after another by Beyer's rule of 2015 from the module's PCG,
with addition, multiplication, division and square root alone. Two faults showed on the sheet.
Beyer's numbers are given for heights from nothing to one, and in meters a droplet's speed and
capacity grew past any fall and wore hills of 40 m to plains, so the step takes a scale, 40 m by
default, that its fall is reckoned against for capacity and speed, read from the trial of 10, 40 and
160 m in the dump with no test of its own, since it is a tuning. And the field's edge was worn by
every droplet that left over it and filled by none, which dug pits hundreds of meters deep and
deeper with each droplet their slopes drew, a ramp draining off its edge dug 16.4 m below it; the
edge points are held as the base level, which no droplet wears or fills, and the ramp's test, which
failed so before the mend, reads 0.009 m. Six tests come with it, the pinned hash of 20,000 droplets
on a cone, the flank worn by 6,911 cubic meters and the foot filled by 5,945, a closed bowl's volume
to 0.0007, the ramp, level ground staying level and the refusals. 150,000 droplets over 193 by 193
points still wear the hills far lower, so the count is the strength. The reading is
`2026-11-18-item-3-droplets.webp`, before, the edge worn and the edge held. The strict build is
clean and the tests pass, 62 where there were 56.

The scale's test in the commit carrying this line, with a correction to the Reply above. The hills
worn to plains were the edge fault's, which stood in that render, and not the scale's. With the
edge held, 66,000 droplets over a dome of 40 m reckoned against 1 m keep 80.3 hundredths of its
peak and leave 749 pits, points lower than all eight about them, where against 40 m they keep 85.55
and leave 330, and a dome of 160 m against 160 m keeps 85.56 and leaves 266, so the scale decides
clean gullies against a pitted ground and a share of the peak, and a hill against its own height
erodes alike at either size. The test holds both domes to 84 hundredths of their peaks and 500 pits
at most, and the scale's remarks say so. The tests pass, 64.

Tools' shared checks in the commit carrying this line, after Levels' trial. The repository takes
Tools as a submodule at `modules/Tools` pinned at `f92df1c`, the test project references it with
the `NeedsTools` target that stops a clone without it, the workflow checks submodules out, and
`ModuleTests` holds the README's four facts with `Library`, `Root` and `Host` set above them. The
host's markers are Tools' two lines. The local check of the README's block against the host goes,
since the fourth fact holds it, and the comment width test stays, since Tools holds none, and skips
`modules/` so it reads the module's sources alone. The library and its package take nothing of
Tools'. On the first run the references, the engine names and the binding block passed, and the
README's naming of the public types failed on `LandscapeStep`, which no local copy checked, so the
README's row for `Recipe` names it. AGENTS.md takes a row for `modules`. The tests pass, 67.

The placement in the commit carrying this line. `Placement.Keep` takes the places a planting gives,
a place and a seed each, as Vegetation's forest gives them, with no reference to its project, and
keeps each where a number drawn from its own seed falls below its chance, the `PlacementRule`'s
shares of height and steepness, the ranges and blends a `SplatRule` has, times a `DensityMap`'s
share, which an engine paints a point each or takes from a splat material's weights. A kept place is
a `Planted`, lifted to the ground's height with the ground's normal and its seed, in the order it
came, and a place off the field is not kept. `Heightfield` gains a steepness anywhere over the field
and whether a place lies over it. Eight tests come with it, the places on the ground with their
normals and seeds, nothing kept outside the ranges and blends and everything well inside them, a
density of a half keeping between 48 and 52 hundredths of 7,225 places and of nothing none, a seed
deciding its place whatever comes before it, a splat material as a density map, places off the
field, the refusals and a pinned hash of the kept places. The reading is
`2026-11-18-item-3-placement.webp`, trees on the splat ground standing on grass alone. DEVLOG.md is
linked from the README's top line and AGENTS.md names its command, `python3 -I
modules/Tools/scripts/devlog.py . Landscape`, and regenerated it holds 2 days, 5 pictures and 2
items done. The strict build is clean and the tests pass, 75.

**Rule:** the README's opening says each engine implements the interfaces the module declares,
where the module declares none and its binding section says so. The words under the header stand
as written (STYLE.md), so they wait for the owner's word.

The recipe as JSON and the picture stamps in the commit carrying this line. `Recipe.Write` and
`Recipe.Read` keep a recipe as JSON on a stream, format 1, each step by its kind in camel case, an
enumeration by its name and a vector as two numbers, each number the shortest text that reads back
to the same float, written by the source generator so an engine that trims reads it with no
reflection. A file of another format, a step the module has not, a property no step has and a
number a step refuses are each refused as a `JsonException` naming it. `PictureStamp` presses a
picture's heights in over a rectangle, drawn toward by the stamps' blends and faded in over an edge,
the picture a `HeightPicture` an engine gives by its name through `ILandscapePictures`, the one
interface the module declares, which `Recipe.Build` and `LandscapeBuilder` take. The README's
opening and its binding section say so, the stale fact the review named mended, and the conventions
give the pictures' rows and the recipe's file. Tools moves to `7d56e0f` and the four facts take its
revised form, a fault's whole message given to `Assert.True`. Seven tests come with it, 12 cases,
among them a recipe of every step read back equal and building the same bits with a pinned hash,
the file of one stamp as written, six refusals by name, and the picture stamp's rectangle, edge,
missing picture and rebuild. The reading is `2026-11-18-item-3-picture.webp`. The strict build is
clean and the tests pass, 87 where there were 75.

The cheatsheet in the commit carrying this line. Tools moves to `3720852`, `ModuleTests` holds
the fifth fact, and CHEATSHEET.md is written by `Cheatsheet.Write` with `CHEATSHEET_WRITE=1`
under a short opening by hand, linked from the README's top line beside the devlog and named in
AGENTS.md's documents table with its command. It lists 25 types and 149 members. The first writing
showed the four positional records, `LandscapeChange`, `LandscapeArea`, `Planted` and
`LandscapeMesh`, with constructors of no summary, since a record's primary constructor takes none
of its own, so each is a record with a constructor and properties written out and a summary each,
the same members and equality. The tests pass, 88.

The cost reading in the commit carrying this line. `build/bench.cs` builds a recipe of every step at
513, 1,025, 2,049 and 4,097 points a side, each step through a builder's rebuild less its own
overhead, each stage the fastest of three runs after a first pass at 513 that is not reported, under
the exclusive lock with its waiting file, its runs of under three minutes each. Every stage
allocates the same bytes a point at every size, and the most were the tiles', 57 bytes a point, 24
of them an index array a tile though every whole tile's indices are the same, so a bound of 34
failed at 56.94 first and the tiles of one size share one array of indices, 32.99 bytes a point
after and 957 MB at 4,097 a side falling to 554, the mesh's remarks saying an engine reads the
shared indices and never writes them. Hydraulic erosion's time a point rises at 4,097, 583 ns where
it is 400 to 434 below, a field of 67 MB that no cache holds, and the noise and the splat map grow
cheaper a point as the bench widens the noise with the field, its lattice's cells and the materials
repeating across more neighbors. A first run's smaller fields ran before the runtime had optimized
the code, which the warm-up pass removed for the splat map and not for the noise, and tiered
compilation turned off slowed the droplets, so the bench keeps it on. The reading is
`2026-11-18-item-3-bench.webp` with its numbers in `2026-11-18-item-3-bench.md`, and AGENTS.md's
build row and the README name the bench. In the same commit the owner's rules of today. The two
lines naming an engine by its name and the five more that spoke of the two engines, seven in all,
read 0 after in both searches, the build's and the props' comments, the README's and AGENTS.md's
openings and the binding section. The README opens with its link row above the title, and cheatsheet
is one word in the row and the page's title. Tools moves to `75d77f2` with its facts of the link row
and of the tracked text naming no engine. DEVLOG.md holds 2 days, 7 pictures and 2 items done,
CHEATSHEET.md is regenerated, and the tests pass, 91 where there were 88.

The next three, from what a stranger binding the module meets first, each opening with a test that
fails.

1. **Tiles an engine can cull and draw far off.** A field of 4,097 points a side is 16.8 million
   corners, which no engine draws whole, and a tile gives no bounds to cull it by. `LandscapeMesh`
   gains its bounds, and `LandscapeGeometry.Tile` takes a step, a corner every 1, 2, 4 and on up to
   the tile's cells, with skirts, a ring of corners hung below each edge by a depth
   `LandscapeGeometry.SkirtDepth` reckons from the field and the coarsest step, so two tiles at
   different steps meet with no crack. The coarse corners are the field's own points, so neighbors
   share them to the bit. Its tests come first and fail: a tile's corners at each step, its bounds
   tight about every corner, no crack at any sample of an edge between tiles at steps 1 and 8, the
   skirts facing outward, one index array a size and step, and the refusals of a step that does not
   divide the tile.

2. **A ray onto the ground.** An editor places a stamp where the pointer falls and a game drops what
   falls, and neither can without a ray met with the field. `Heightfield.Raycast` walks the ray cell
   by cell over the field and meets each cell's two triangles, the mesh's own, giving the place, the
   distance and the normal, or nothing. Its tests fail first: a ray straight down onto a dome
   meeting its height, a slanted ray meeting a ramp where the arithmetic puts it, a ray grazing past
   an edge and one leaving the field missing, and the hit lying on the drawn triangles to a
   millimeter.

3. **A splat map made again over a change alone.** A rebuild at 4,097 a side makes the whole splat
   map again in about a second, where an edit changes a few tiles. `SplatMap.Update(field, area)`
   weighs the points of a changed area and the point beyond it, and the README's binding block
   uploads the layers' rectangle. Its tests fail first: an update over a moved stamp's area equal to
   a whole map of the new field to the byte, and nothing outside the area touched.

The droplets' 583 ns a point at 4,097 come after them. Ordering the droplets by tile would keep the
field in the caches, but every pinned hash of the step would move and the step runs at authoring
time, where the three above run at every edit or every frame. The first starts now.

The first of the three in the commit carrying this line, tiles an engine culls and draws far off.
Its tests came first and failed for want of the members. `LandscapeMesh` holds its `Bounds`, the
least and the greatest corner of the box about every corner, made in its constructor so two equal
tiles stay equal. `LandscapeGeometry.Tile` and `Tiles` take a step, a corner every step-th point of
the field and its last where a tile is cut short, so a coarse tile's corners are the field's own
points with their normals and texture coordinates and two tiles at different steps share the
coarser's corners along their edge to the bit, and a skirt, a corner below each edge corner and two
triangles a segment facing out of the tile. `SkirtDepth` gives the skirt for the coarsest step a
binding draws, twice the most any step up to it stands off a tile's edge and a millimeter, and
`StepError` the most in meters a tile at a step stands off the points it covers, read against the
triangles it draws, by which a binding picks its steps by distance or by the error on screen, as the
README's conventions say. The indices stay one array a size, a step and a skirt. Eight tests, 11
cases, hold the corners at four steps, the coarse corners the field's, the bounds tight, no crack at
any of the 65 points of an edge between tiles at steps 1 and 8, the skirt's triangles facing out and
the surface's up, the shared indices, the error against every point read under the coarse triangles,
and the refusals. The reading is `2026-11-18-item-3-distance.webp`, tiles at steps 1, 4 and 16 by
distance with white cracks along the borders without skirts and none with them. The tests pass, 102
where there were 91.

The second of the three in the commit carrying this line, a ray onto the ground. Its tests came
first and failed for want of the member. `Heightfield.Raycast` cuts a ray to the field's rectangle
and walks it a cell at a time in the order it crosses them, meeting each cell's two triangles as the
tiles draw them at a step of one, from either side, and gives a `RayHit` of the place, the distance
and the field's normal there, or nothing past its reach, off the field or above the ground. Five
tests hold a ray straight down meeting a dome at its point's height, a slanted ray meeting a ramp at
50 thirds of a meter along it, rays above everything, leaving the field and out of reach missing and
one coming in from beyond the edge meeting, 60 rays at random against the nearest crossing of every
one of the tiles' 8,192 triangles to a millimeter, and the refusals of a ray of no way and an origin
not finite. The test of the dome first asked the hit's height exactly and the ray's arithmetic gave
it 3 units of the last place apart, so it reads to a ten-thousandth. The README's row for the field
names the ray and `RayHit`. The cheatsheet's writer prints a default of infinity as `Infinityf`,
which C# does not read, in the ray's reach and in the two rules' ranges, a finding for Tools. The
tests pass, 107 where there were 102.

The third of the three in the commit carrying this line, a splat map weighed again over a change
alone. Its tests came first and failed for want of the member. `SplatMap` keeps its rules, and
`SplatMap.Update` weighs again the points of a rebuild's changed area and those beside it, whose
steepness reads the changed points, writes the layers in place and gives the rectangle of texels it
weighed, cut to the field. The README's binding block gives the engine that rectangle of each layer
by a fourth call where it made the whole map again, the host in the tests copying the rectangle a
row at a time as a texture's region is uploaded, and the host bound through the edit holds the same
layer as one bound to the edited recipe from nothing, so the update reaches every texel the change
does. Three tests hold an update over a moved cone equal to a whole map of the new field to the byte
and the weight, the texels outside the grown rectangle as they were, and an area at the edge cut to
the field with another field's size and an area past the field refused. The tests pass, 110 where
there were 107.

The droplets' order in the commit carrying this line. A time a point is too unsteady for a test on a
loaded machine, so the bound is on a counted proxy, said as one: the mean distance between one
droplet's start and the next's at 4,097 points a side, 2,135.7 points with the droplets drawn
anywhere, which failed a bound of 64 first. The droplets run a block of 64 points at a time, 35.0
points apart after. A block's droplets run all at once cut deeper channels from the first droplets'
paths, a hill keeping 80 hundredths of its peak where it kept 85, so the blocks take turns of 64
droplets and each place's droplets stay spread over the whole run, the hill keeping 87, and the ways
a droplet on level ground takes are drawn from a generator of their own. Read in turn under the same
load, the droplets cost 403 ns a point at 4,097 a block at a time and 642 and 593 drawn anywhere,
and the same a point at 2,049 and 4,097 a block at a time, in
`2026-11-18-item-3-droplets-blocks.md`. In look the eroded field differs in where each gully runs
and in nothing else the pair shows, the hills, the count of their gullies and the plains alike,
`2026-11-18-item-3-droplets-blocks.webp` with the difference four times. The two pinned hashes the
droplets reach are remade once, and every figure the droplets' tests and remarks quote is read
again, the cone's flank worn by 6,845 cubic meters and its foot filled by 5,908, the bowl's 0.0007,
the domes' 86.9 hundredths and 335 and 298 pits, and the ramp dug no point below its edge. Tools
moves to `4e922ea` by its `pin.py`, which printed that the pin moved from `75d77f2` by 11 commits
and that the cheatsheet's fact changed by `5bf6255` and `460a481`, whose form this repository's test
already has, so no fact is owed, and wrote CHEATSHEET.md and DEVLOG.md again, the devlog with each
day's commits. The cheatsheet written again changes six lines, the ray's reach and the two rules'
ranges with their infinite defaults as `float.PositiveInfinity` and `float.NegativeInfinity`, and
the area's tiles, the placement's places and the tile's bounds with their tuples' names. The tests
pass, 111.

The next three, each opening with a test that fails.

1. **A build that reports its progress and uses the machine's threads.** A whole build of every step
   at 4,097 points a side takes 19 s on one thread, where an editor shows its progress and a game
   keeps its frame. `Recipe.Build` and `LandscapeBuilder` take `BuildOptions`, the threads a build
   may use and a progress it reports a step at a time, and the steps whose every point is reckoned
   alone, the stamps, the noise, the terraces and the smoothing, and the splat map and the tiles,
   run their rows across the threads, the erosions staying on one, so the bits are the same at any
   count. Its tests fail first: a build at one thread and at eight giving the same bits for every
   recipe the tests pin, the progress reported once a step in order up to the whole, and a count of
   threads below one refused. The bench reads the time after.

2. **A normal map.** A tile drawn far off at a step of 16 lights its ground by the coarse corners'
   normals and loses the ridges between them. `NormalMap.Of` gives the field's normal at every point
   as RGBA bytes, a texel a point as the splat layers lie, and `Update` weighs a change's area
   again, so a binding lights every tile by the field's own normals at any step. Its tests fail
   first: every texel decoding to the field's normal within a byte's rounding, an update over a
   change equal to a whole map, and the texture coordinates' half texel the splat map's.

3. **Masks as plain data, on the owner's word.** A picture of weights a step is scaled by, so a step
   acts on part of the field, which serves every step and needs no editor. The owner was asked in
   this session whether the recipe takes masks and strokes and has not answered, so the third waits
   for that word, and in its place holes in the ground, a mask of points no tile draws, for a cave's
   or a tunnel's mouth, come third where the owner declines.

The first of the three in the commit carrying this line, a build across threads that reports its
progress. Its tests came first and failed for want of the types. `BuildOptions` gives the threads a
build may use and an `IProgress` of `BuildProgress`, the steps applied and the recipe's steps, which
`Recipe.Build`, `LandscapeBuilder`, `SplatMap.Of` and `LandscapeGeometry.Tiles` take. The stamps,
the picture stamps, the noise, the terraces and each half of a smoothing pass, and the splat map and
the tiles, share their rows among the threads, each row reckoned alone, and the erosions run on one,
so the bits are the same at any count. Five tests hold every step's bits at eight threads equal to
one's and to a build with no options, the splat map's and the tiles' the same, the progress once a
step in order to the whole, a rebuild reporting the steps it applies, and a count below one refused.
The bench, under a load of 24 on the machine's 32 threads from other work, built 1,025 a side in 922
ms at eight threads where one took 1,147, and 4,097 a side in 16.7 s where one took 16.5, the steps
that share their rows taking some 2.7 s of it and the erosions on one thread the rest, in
`2026-11-18-item-3-threads.md`. Thermal erosion, 6.7 s at 4,097, gathers each pass's moves into a
second field and could be written as each point's gather from its eight neighbors, whose sum order
is its own and the same on any thread, which would move its pinned hash once; that is for the review
to order. Tools moves to `1e1ec63` by `pin.py`, which printed that the pin moved from `4e922ea` by 2
commits with no fact new or changed and wrote the cheatsheet and the devlog again. The tests pass,
116 where there were 111.

The second of the three in the commit carrying this line, a normal map. Its tests came first and
failed for want of the type. `NormalMap.Of` writes the field's normal at every point as RGBA bytes,
X, Y and Z of the field's axes in red, green and blue from minus one at 0 to one at 255 and 255 in
alpha, a texel a point as the splat layers lie, across the threads a `BuildOptions` allows, and
`Update` writes a change's area again with the points beside it, as the splat map's does. Four tests
hold every texel decoding to its point's normal within a 255th, an update over a moved cone equal to
a whole map with nothing outside the grown rectangle touched, eight threads giving one's bytes, and
another field and an area past the field refused. The reading is
`2026-11-18-item-3-normal-map.webp`, the field at every point, at every 16th lit by its corners'
normals, a blur, and at every 16th lit by the map per pixel, the field's own detail with a coarse
outline alone, drawn by `build/reading.cs`, whose drawing takes a normal a pixel. The README's table
names the map. Tools' sheet composer moved to its own folder at Tools' head, so the sheet is
composed by the pinned `modules/Tools/scripts/sheet.py`. The tests pass, 120 where there were 116.

The thermal erosion's gather in the commit carrying this line. A test that one thread and eight give
the same bits could not fail first, the step running on one thread whatever the options, so the
failing test is a counted proxy, said as one: the rows a pass hands to the threads, which the
options count, none before the mend, with the same bits at one thread and at eight held beside it. A
pass reckons what leaves every point and the excess it is shared by, then each point gathers its
share from the eight about it in one order and gives up what leaves it, then the moves are added,
each half sharing its rows among the threads. The sums meet in another order than the moves sent
from each point did, so the pinned hashes of the five operations and of every step move once, and
every figure the tests quote reads as it did, the volume 12,565.270 after 1,600 passes, the axis's
rise 0.80053 and the slope 1.0824 times the talus. The pair,
`2026-11-18-item-3-thermal-gather.webp`, sent and gathered, differs by one 255th of a channel at
most, its difference white. At 4,097 a side thermal erosion takes 1.16 s on eight threads where it
takes 7.47 on one and a whole build 8.6 s where it takes 16.7, and it allocates 12 bytes a point
where it took 4, the two fields a gather reads, in `2026-11-18-item-3-thermal-gather.md`. The bench
held the exclusive lock for some four minutes after waiting ten with its waiting file standing, past
the three the review sets from today, and it runs a size at a time from here. The tests pass, 121.

The third of the three in the commit carrying this line, holes, the owner having given no word on
masks. Its tests came first and failed for want of the types. `Hole` is a step of a place and a
radius that marks the cells whose middles lie within it, keeping every height, and the field holds
them as `Heightfield.Holes`, a cell between four points a row at a time or nothing where it has
none, with `IsHole` and a copy that keeps them. A tile leaves out the triangles of a cell that holds
a hole's cell, at a coarse step every coarse cell over one, and keeps the shared indices where it
holds none; a ray passes through a hole; a rebuild that opens or closes a hole reaches its cells'
corners; and a recipe writes a hole by its kind. Seven tests hold the 25 cells of a hole of 3 m and
the heights kept, a tile's 25 cells of triangles left out and none over a hole with the others'
indices shared, a coarse tile leaving out the cell of 8 by 8 over a hole of one cell, a ray falling
through a hole and meeting the ground beside it, a rebuild's area of the hole's corners, the JSON,
and the refusals. Two of the tests' numbers were first worked by hand wrong, 28 cells and the rows
from 58, and read again from the circle before the code was written. The README names `Hole` and
gives `Heightfield.Holes` beside the heights for an engine's physics. The reading is
`2026-11-18-item-3-holes.webp`. The tests pass, 128 where there were 121.

**Handoff.** The module stands idle at the commit carrying this line, Tools pinned at `7704c84` by
`pin.py`, whose changed fact the test already holds, 128 tests passing. It holds a `Heightfield`
built from a `Recipe` of steps, stamps, picture stamps through `ILandscapePictures`, noise,
terraces, smoothing, thermal erosion gathered across threads, hydraulic erosion by droplets in
blocks, and holes, rebuilt from the first changed step by `LandscapeBuilder` with `BuildOptions`,
written and read as JSON; tiles with bounds, steps, skirts and a step's error; a ray onto the drawn
ground; a splat map and a normal map, each written again over a change; and placement by height,
steepness and a density map. Open with the owner: masks as plain data, strokes recorded as steps,
and the per-point erosion filter of the owner's Shadertoy pointer, whose code is under MPL-2.0 and a
port of which would be a derived file marked so, its cosine, sine and power the module's own for the
pinned hashes. A fresh session reads AGENTS.md, then REVIEW.md's head, its items and the last few
Replies, NORM.md's N 7.9 on the lock (an exclusive hold of three minutes at most, one size a run),
then README.md's Binding it in your engine and CHEATSHEET.md, and runs `python3 -I
modules/Tools/scripts/pin.py` before a commit that moves the pin and `commitcheck.py . --staged
--message=<file>` before every commit.

A mask as plain data in the commit carrying this line, the first hourly step. Its tests came first
and failed for want of the type. `Masked` wraps a step with the name of a picture of weights read
through `ILandscapePictures` and a rectangle, applies the step to a copy and takes each point's
change times its weight, the picture's share there and nothing outside, a weight of one or nothing
giving the step's height or the ground's to the bit, a hole the step opens kept where the weight at
its cell's middle is a half or more, and it is written as JSON by its kind with its step inside.
Three tests hold the weights of nothing, a half and one and the ground outside, the JSON, and the
refusals. No stroke and no editor; those stay the owner's. The reading is
`2026-11-18-item-3-masked.webp`. The tests pass, 131.

A density map as a mask in the commit carrying this line, the second hourly step. Its test came
first and failed for want of the member. `DensityMap.ToPicture` gives the map as a `HeightPicture`,
a texel a point, which an engine gives a `Masked` step by a name, so a mask over the field's whole
rectangle weighs each point by its own share, a splat material's weights among them, with no picture
file. One test holds a masked noise over a cone to the grass's share at every point to a
ten-thousandth. The tests pass, 132.

Short indices in the commit carrying this line, the third hourly step. Its test came first and
failed for want of the member. `LandscapeMesh.ShortIndices` gives a tile's indices as 16-bit numbers
where its corners number 65,536 or fewer, and nothing where they number more, made once for each
array of indices and kept beside it, so tiles sharing their indices share their short ones. One test
holds them equal to the indices, shared between two tiles, and nothing for a tile of 66,049 corners.
The tests pass, 133.

Quarter turns in the commit carrying this line, the fourth hourly step. Its tests came first and
failed for want of the parameters. `PictureStamp` and `Masked` take `Turns`, from nothing to three
quarter turns of their picture within the rectangle, a quarter taking the picture's first row, along
X, to run along Z at the rectangle's greatest X, by reading the picture at another place and with no
sine or cosine, so a recipe of no turn builds its pinned bits as before. Five tests hold a stamp
turned a quarter and a half equal to the stamps of pictures turned by hand, three turns a half turn
of a quarter, a mask turned as a stamp is, and the refusals and the JSON. The tests pass, 138.

The repositories' new names in the commit carrying this line. Tools moves to `13ca744` by `pin.py`,
which named no fact new or changed, the Tools submodule's address is `EggyStudio/3DEngine.Tools`,
and the README's link row and its submodule command name `EggyStudio/3DEngine.Landscape`, no address
of a module's old name left outside the review's files. The tests pass, 138.

Strokes in the commit carrying this line, item 5 of Now. Its tests came first and failed for want
of the types. `Stroke` is a step of the recipe like a stamp, a path of points in the field's plane
with a radius, a falloff and a strength, which raises the ground, lowers it, presses it to a height
or draws it toward its own blur by `StrokeEffect`, each point weighed by its distance from the
nearest part of the path so a path that crosses itself touches a point once, and written and read as
JSON by its kind `stroke`, rebuilt from the first changed step by the builder. The module gives the
step and its application alone, no editor and no input. Tests hold the four kinds on a flat field,
the JSON and its refusals, a stroke across a tile's edge with the skirt and the error after it, the
bits at one thread and at eight, and the hash `11682726082175435499` pinned from a Linux read. The
reading is `2026-11-30-item-5-strokes.webp`, a field before and after one stroke of each kind. The
tests pass, 162.

Item 6's first commit, the selection on the CPU, in the commit carrying this line. Its tests came
first and failed for want of the types. `LandscapeLod` takes a field, the screen error a host names
in pixels and the pixels a meter spans at a meter's distance, so the module takes no tangent, and
gives the nodes to draw for an eye as a quadtree whose leaves are the tiles and whose levels lay the
same grid over twice the width, each node with its level, box, error, morph start and end, and the
`LandscapeEdges` that meet a coarser neighbor. A level's range is the greater of the distance at
which the next level's error shows as the screen error and the one before it grown by twice a node's
diagonal, which keeps a neighbor within a level and puts a corner on a shared edge at the coarser
grid by the distance alone. `LandscapeFrustum` drops the nodes outside a host's planes or its
view-projection matrix, and the flags come from the structure, so a dropped node still tells its
neighbors. Tests hold the cover exactly once, the level rule, the flags, a node's corners at its
range's end the parent's to the bit, no edge open at sixty-five samples at forty-one eyes, the count
against the screen error, the culling, the refusals and the hash `8534686779075712516` pinned from a
Linux read. The morph is the test host's in this commit, and `LandscapeLod.Morph` follows in the
second. The tests pass, 180.

Item 6's second commit, the morph, in the commit carrying this line. Its tests came first and
failed for want of the function. `LandscapeLod.Morph` is one static function of a place along one
axis in the field's grid, the node's level and the distance, the node's morph start and its end,
which a host calls for the column and again for the row with the one distance and reads the height
at by interpolating between the four points about the two. An odd corner of the node's grid moves
to the even one before it by the step times the share of the range the distance has covered, so an
even corner never moves, a corner at the range's end is the parent's to the bit, and the coarsest
level, whose range is infinite, never moves. The distance is read as that of the corner's own point
of the field before it moves, since the moved place depends on it. The function's five lines stand
in the README in C# and in Slang beside each other, and a test holds the C# to the library's text
line for line. The test host's corners come from it, and the selection's hash is the same. The
reading is `2026-11-30-item-6-lod.webp`, the field at three eye heights colored by level from
above and from the side, and below them every triangle's edges where two levels meet. The tests
pass, 185.

Item 6's third commit, the tile fitting, in the commit carrying this line. Its tests came first and
failed for want of the members. Every node of every level has the same grid of corners, so one index
array serves each level, and `LandscapeLod.Indices` gives it for a set of the field's outer edges
the node lies on, which `LandscapeLod.Outer` reads from the node's place, a node cut short of a
power of two at the far edge included. A skirt hangs only along those edges, `Corners` counts the
vertices the grid and its skirts then need, and the arrays are the ones `LandscapeGeometry.Tile`
builds for a tile with its skirt all round. `LandscapeLod.Skirt` is the depth to lower them, twice
the greatest error any node carries and a millimeter, which a test holds to reach below the
greatest gap two nodes of different levels leave. The bounds and the error a node carries were in
the first commit. Tests hold the grid alone when no edge is outer, a skirt triangle on an outer edge
and on no other, nine of the sixteen sets met over the nodes, the refusals by name and the hash
`822158455524677509` of every set's indices pinned from a Linux read. The bench adds the cost line,
the levels reckoned at 4,097 points a side in 863 ms, 51.4 ns and 0.96 bytes a point, and the
selection over ten eyes at 8 pixels of error and a focal length of 935 pixels, 2,950 nodes of 7
levels a frame in 65.3 microseconds. The reading is `2026-11-30-item-6-lod-band.webp`, a strip
across a boundary of two levels from above with each corner the morph moved drawn where it is put
and a ring where it would stand, which shows the corners near the eye on their rings and those at
the boundary on the coarser grid's. The tests pass, 194.

Items 7 and 8, read against the tree. Item 7 stands as done since `9c9e44c`, the thermal pass taking
the eight neighbors with the octagon its limit and the pinned hash moved on purpose, and the
reading line of this commit closes it. Item 8 is done. A `SplatRule` and a `PlacementRule` take two
more ranges, curvature and flow, each with a blend, and weigh as the product of one smooth share a
range, an open range giving a share of one so that every rule written before weighs as it did.
`Heightfield.Curvature` is the sum of the second differences along X and along Z over the spacing
squared, positive in a hollow and negative on a ridge, an axis at the edge counting as nothing, and
reads bilinear at a place. The hydraulic erosion gives an `ErosionTrace` when a `BuildOptions` asks
by `KeepErosion`, through `HydraulicErosion.Erode` or the builder's `Erosion`, the water that passed
each point over the field's mean, so that 1 is average, and the meters of sediment laid. A rebuild
keeps the traces of the steps before the first changed one. A rule that reads flow given no trace,
or one of another size, is refused by the name `trace`. The heights and the random stream do not
move, and the pinned droplet hash `17289324050643138123` holds. The reading is
`2026-12-02-item-8-curve-flow.webp`, the eroded ground with a blue material where the flow is over
1.7 times the mean, which lies in the hollows between the hills and down the valley, and the
placement picture with trees kept off ground curving under -0.01, which thins the plateau's top and
the crater's rim. The flow gathers where droplets run slowly on flat ground rather than in the
steep channels, so a rule for channel floors needs flow with a steepness range as well. The tests
pass, 210.

Item 9, read against the tree. `Scatter.Places` gives the places of a rectangle, one in each square
cell of a grid, moved off the cell's middle by half of what the cell has over a least spacing, so
that no two places stand nearer than that spacing and no place looks at another. A place hangs on
the seed and its own cell alone, mixed by SplitMix64's steps into the module's `Pcg`, so a part of
a rectangle gives the places the whole would have given it, and the pinned hash
`15316634526610462755` is read on Linux. `Placement.Keep` takes the places as a sequence, and a
least and a greatest size, and gives each kept place a size and a yaw drawn from a stream of its
seed that the chance's draw does not share, so a place's size does not hang on how close its chance
was. A `Planted` carries both, one and nothing by default, so every call written before keeps
its values. The reading is `2026-12-02-item-9-forest.webp`, which shows from above, and then at
forty meters across, the hash's trees clumped and touching at one size beside the scattered trees
standing clear of each other at sizes from 0.5 to 1.8. The tests pass, 219.

Item 10, read against the tree. `River` and `Road` are steps over a shared `Bed`, a path of points
with a width and a bank. The floor at each point of the path is worked out once from the ground the
steps before left there, before any cell is changed, so the result does not hang on the order the
cells are visited in. A river's floor is the lower of the floor before it and the ground less its
depth, so it never rises along the path and deepens into a rise. A road's floor starts at the
ground and then follows it within a grade, a rise or fall of the grade times the distance to the
point before, so it cuts and fills where the ground is steeper. A cell within half the width of the
path takes the floor, found between the two points of the nearest part, and past that the ground
comes back over the bank by Hermite's smooth step. The distance code `Stroke` held moved to an
internal `PathReach` that the beds share, and also gives the place along the path, so the strokes'
tests pass as they did. The reading is `2026-12-02-item-10-beds.webp`, noise and a cone with a
river cut across the noise and a road across the cone's flank, from the side and from above with a
line each meter, laid out as the strokes picture was. The pinned hash `8190973814105538584` is read
on Linux. The tests pass, 235.

Item 11, read against the tree. A tile is a window of the whole field. `Recipe.BuildTile` builds
the square of cells a column and a row name, with the row it shares with its neighbor, and
`Recipe.BuildWindow` any rectangle, each giving a `LandscapeTile` of an ordinary field about its own
middle, where it lies in the whole's columns and rows and where its middle lies in meters. A
window is built with a margin about it, the sum of what its steps reach, a smoothing its passes, a
thermal erosion twice its passes, a smooth stroke one and every other step none, and then cut. The
steps place themselves by the whole's frame, which a window's field carries, so a stamp, a stroke
and a path find the same cells with the same float operations the whole's build does, and an error
from the margin's clamped edge travels inward no farther than the sum, so the cut is exact. A
hydraulic erosion's droplets, a river's and a road's floor depend on the whole field, so a recipe
with one of them refuses a window with an `InvalidOperationException` naming the step, and
`Recipe.CanTile` says so beforehand. That is a choice to read, since the item asks for erosion
among the steps a world streams; a tiled erosion needs its droplets run in a fixed order over the
whole field or an erosion that does not carry far, which the module does not have. A tile's heights
agree to the bit, its normals at its own edge are one-sided, which the remarks of `LandscapeTile`
say, a window a point wider being the way out. The test builds 4,097 by 4,097 whole and as 16
tiles of 1,024 cells and compares 16,810,000 heights, with a theory of windows anywhere on a field
with a spacing off one. The reading is `2026-12-02-item-11-tiles.webp`, a field built whole, put
together from 16 tiles with the seams in red, and 48 m where four tiles meet with a line each
0.25 m, the lines running across the seams, with 67,600 heights compared and none differing. The
tests pass, 257.

Item 12, read against the tree. Done, ported from the source pasted into the session, the Shadertoy
source (wXcfWn), read with the Read tool alone and never run, into one file,
`Landscape/RidgeErosion.cs`, and registered as the step `ridgeErosion`, its seven properties Scale,
Strength, Octaves, Seed, Stripes, Gain and Lacunarity. The file carries the post's name and address,
the Shadertoy address, the MPL-2.0 notice and what it took and left, the hash, the `ridges` function
with its weight, phase and derivatives, and the turning of the slope a quarter turn for each octave
with what an octave adds fed back into the slope the next one turns. It leaves the shader's gradient
noise and height map, which the module's Noise step and the recipe stand in for, its lighting and
its animation, and the slope the ridges follow is read from the heights the recipe has built so far
by central differences, not from a noise's derivatives. The step reads one point away, so its Reach
is 1 and a recipe of it builds in tiles, which `TileTests` holds with the step in its list.

The license line is not read whole. The paste has no header, no author and no license line, the
post's text I have only through a summary, and the file's header states no copyright year for that
reason. That the paste is runevision's shader rests on the word given with it and item 12's, and its
structure (nine cells, a curl fed back, no Phacelle) differs from the third-party port I had first
read, so the post's license line is read before the push and the header's wording changes if needed.
The README's table has the row, naming the file, the paste and the post.

The paste has no power function, so none is written. Its cosine and sine are the only calls the
determinism rule refuses, and they are polynomials in turns, folded to a quarter turn for the sine
(odd, degree 9) and to a half turn for the cosine (even, degree 10 in the square), Chebyshev
interpolations whose fit error is 6.7e-9 and 2.2e-10. Against `Math.Sin` and `Math.Cos` over up to
100 turns each way the measured error is 1.4e-7 for the sine and 1.3e-7 for the cosine, the float's
own step at that size, and a test holds both under 2e-7. The hash is integers only, with its
conversion and division exact, so the heights are the same to the bit on every system, pinned in
the tests as one recipe's hash and two hash tuples, and equal on one thread and on eight.

One trait of the shader is kept and not mended, because the ridges are positive weights with a
cosine, so flat ground rises by about pi over three, 1.05, of a Strength an octave, and by less on a
slope where the stripes cancel. The remarks say so and a test holds the steep ground to rising less
than the flat. A recipe that must keep its heights sets a stamp below the step.

The reading is `2026-12-03-item-12-ridges.webp`, the droplets recipe's noise and two hills on 193
by 193 points before and after three octaves of 12 m and 0.8 m, from above and from the corner
(`build/reading.cs`, `ridges-before` and `ridges-after`). The stripes run down both hills'
slopes, which is the shader's design, and over the flat ground they are short and rough. The build
holds at no warnings and the tests pass, 270, the width, README, cheatsheet and JSON tests having
been brought up to the new type, the recipe's pinned hash moving only for the added step.
