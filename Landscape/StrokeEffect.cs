namespace Landscape;

/// <summary>What a <see cref="Stroke"/> does to the ground its path passes over.</summary>
/// <remarks>Each effect changes the points within the stroke's radius of its path alone.</remarks>
public enum StrokeEffect
{
    /// <summary>
    /// The ground rises by the stroke's strength in meters where the weight is whole.
    /// </summary>
    Raise,

    /// <summary>
    /// The ground sinks by the stroke's strength in meters where the weight is whole.
    /// </summary>
    Lower,

    /// <summary>
    /// The ground is drawn toward the stroke's height by the share its strength and weight give, so
    /// the path stands at the height and its edge keeps the ground's, as a level for a building is
    /// laid.
    /// </summary>
    Flatten,

    /// <summary>
    /// The ground is drawn toward its own blur, the one a <see cref="Smoothing"/> pass makes, by
    /// the share its strength and weight give.
    /// </summary>
    Smooth,
}
