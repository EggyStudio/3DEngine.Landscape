using System.Numerics;

namespace Landscape;

/// <summary>
/// A window of the field a recipe describes, built alone, whose points are the points the whole
/// field has there to the bit, for a host that streams a world a tile at a time.
/// </summary>
/// <param name="Field">
/// The window's heights as a field of its own, about its own middle, so that everything the module
/// does with a field, a mesh, a normal map, a splat map or a placement, does it with a tile.
/// </param>
/// <param name="FirstColumn">The column of the whole field the window's first point is.</param>
/// <param name="FirstRow">The row of the whole field the window's first point is.</param>
/// <param name="Center">
/// Where the window's middle lies across the whole field's ground, X in X and Z in Y, about the
/// whole field's middle, which is where a host puts the tile in its world.
/// </param>
/// <remarks>
/// Two tiles that are beside each other share the row or the column of points between them, each
/// holding it with the same heights, so a mesh of one meets a mesh of the other with no gap. A
/// point's normal at a tile's edge is taken from the points on its own side alone, where the whole
/// field's is taken across, so a host that draws a tile with the whole's normals builds a window a
/// point wider on every side the tile has a neighbor on and draws its inside.
/// </remarks>
public sealed record LandscapeTile(Heightfield Field, int FirstColumn, int FirstRow, Vector2 Center);
