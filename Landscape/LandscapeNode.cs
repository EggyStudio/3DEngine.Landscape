using System.Numerics;

namespace Landscape;

/// <summary>
/// A square of the field a <see cref="LandscapeLod"/> selection gives to draw, one grid of
/// <c>tileCells</c> cells a side laid over <c>2^Level</c> tiles of the field.
/// </summary>
/// <param name="Level">
/// How coarse the node is, from zero for a tile drawn at every point up, each level laying the same
/// grid over twice the width.
/// </param>
/// <param name="Column">The node's column among the nodes of its level, from zero along X.</param>
/// <param name="Row">The node's row among the nodes of its level, from zero along Z.</param>
/// <param name="FirstColumn">The column of the field's points the node's grid starts at.</param>
/// <param name="FirstRow">The row of the field's points the node's grid starts at.</param>
/// <param name="Low">
/// The least corner of the box that holds every point of the field the node covers, in the field's
/// axes about its middle, with its height in Y.
/// </param>
/// <param name="High">The greatest corner of that box.</param>
/// <param name="Error">
/// The most in meters the node's grid at its own level stands off the field's points it covers.
/// </param>
/// <param name="MorphStart">
/// The distance from the eye in meters at which a corner of the node begins to move toward the
/// coarser level's grid, infinite for a node of the coarsest level, which never moves.
/// </param>
/// <param name="MorphEnd">
/// The distance in meters at which a corner has reached the coarser level's grid, the end of the
/// level's range, infinite for a node of the coarsest level.
/// </param>
/// <param name="Coarser">
/// The edges whose neighbor across them is drawn a level coarser, along which a corner that moves
/// to the coarser grid is the neighbor's own.
/// </param>
/// <remarks>
/// A node's grid has a corner every <see cref="Step"/> points from its first, and a node at the
/// field's far edge, where the field's tiles are not a whole power of two across, has corners past
/// the last point, which a host holds at the last point so that they cover no ground.
/// </remarks>
public readonly record struct LandscapeNode(
    int Level,
    int Column,
    int Row,
    int FirstColumn,
    int FirstRow,
    Vector3 Low,
    Vector3 High,
    float Error,
    float MorphStart,
    float MorphEnd,
    LandscapeEdges Coarser)
{
    /// <summary>How many of the field's points a cell of the node's grid spans.</summary>
    public int Step => 1 << Level;
}
