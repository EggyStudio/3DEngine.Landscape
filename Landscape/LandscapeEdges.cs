namespace Landscape;

/// <summary>Which of a node's four edges a selection of <see cref="LandscapeLod"/> names.</summary>
[Flags]
public enum LandscapeEdges
{
    /// <summary>No edge.</summary>
    None = 0,

    /// <summary>The edge at the node's least X, along Z.</summary>
    LeastX = 1,

    /// <summary>The edge at the node's greatest X, along Z.</summary>
    GreatestX = 2,

    /// <summary>The edge at the node's least Z, along X.</summary>
    LeastZ = 4,

    /// <summary>The edge at the node's greatest Z, along X.</summary>
    GreatestZ = 8,
}
