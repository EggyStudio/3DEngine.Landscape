namespace Landscape;

/// <summary>
/// Where a kind of plant may stand, a range of height, of steepness, of curvature and of flow, each
/// with a width beyond it over which the plant thins out, as a <see cref="SplatRule"/> gives a
/// material's.
/// </summary>
/// <remarks>
/// A place's chance is its height's share times its steepness's share times its curvature's share
/// times its flow's share times the density map's share there. A share is one inside its range and
/// falls by Hermite's smooth step to nothing over its blend beyond either end, and a range left
/// open is one everywhere, so a plant kept off ridges is a least curvature of nothing or a little
/// below it.
/// </remarks>
public sealed record PlacementRule
{
    private readonly SplatRule _ranges;

    /// <summary>A plant's rule.</summary>
    /// <param name="lowest">The lowest height in meters it grows at whole.</param>
    /// <param name="highest">
    /// The highest height in meters it grows at whole, at or above the lowest.
    /// </param>
    /// <param name="heightBlend">How many meters beyond either height it thins out over.</param>
    /// <param name="leastSteep">The least steepness it grows on whole, a rise over a run.</param>
    /// <param name="mostSteep">The most steepness it grows on whole, at or above the least.</param>
    /// <param name="steepBlend">How far in steepness beyond either end it thins out over.</param>
    /// <param name="leastCurve">
    /// The least curvature it grows at whole, above nothing in a hollow and below it on a ridge.
    /// </param>
    /// <param name="mostCurve">The most curvature it grows at whole, at or above the least.</param>
    /// <param name="curveBlend">How far in curvature beyond either end it thins out over.</param>
    /// <param name="leastFlow">
    /// The least flow it grows at whole, the droplets' traffic over the field's mean.
    /// </param>
    /// <param name="mostFlow">The most flow it grows at whole, at or above the least.</param>
    /// <param name="flowBlend">How far in flow beyond either end it thins out over.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A range runs downward or is a NaN, or a blend is below nothing or not finite.
    /// </exception>
    public PlacementRule(
        float lowest = float.NegativeInfinity,
        float highest = float.PositiveInfinity,
        float heightBlend = 0f,
        float leastSteep = 0f,
        float mostSteep = float.PositiveInfinity,
        float steepBlend = 0f,
        float leastCurve = float.NegativeInfinity,
        float mostCurve = float.PositiveInfinity,
        float curveBlend = 0f,
        float leastFlow = 0f,
        float mostFlow = float.PositiveInfinity,
        float flowBlend = 0f)
    {
        _ranges = new SplatRule("plant", lowest, highest, heightBlend, leastSteep, mostSteep, steepBlend, leastCurve, mostCurve, curveBlend, leastFlow, mostFlow, flowBlend);
    }

    /// <summary>The lowest height in meters it grows at whole.</summary>
    public float Lowest => _ranges.Lowest;

    /// <summary>The highest height in meters it grows at whole.</summary>
    public float Highest => _ranges.Highest;

    /// <summary>How many meters beyond either height it thins out over.</summary>
    public float HeightBlend => _ranges.HeightBlend;

    /// <summary>The least steepness it grows on whole.</summary>
    public float LeastSteep => _ranges.LeastSteep;

    /// <summary>The most steepness it grows on whole.</summary>
    public float MostSteep => _ranges.MostSteep;

    /// <summary>How far in steepness beyond either end it thins out over.</summary>
    public float SteepBlend => _ranges.SteepBlend;

    /// <summary>The least curvature it grows at whole.</summary>
    public float LeastCurve => _ranges.LeastCurve;

    /// <summary>The most curvature it grows at whole.</summary>
    public float MostCurve => _ranges.MostCurve;

    /// <summary>How far in curvature beyond either end it thins out over.</summary>
    public float CurveBlend => _ranges.CurveBlend;

    /// <summary>The least flow it grows at whole.</summary>
    public float LeastFlow => _ranges.LeastFlow;

    /// <summary>The most flow it grows at whole.</summary>
    public float MostFlow => _ranges.MostFlow;

    /// <summary>How far in flow beyond either end it thins out over.</summary>
    public float FlowBlend => _ranges.FlowBlend;

    /// <summary>Whether the rule names a range of flow, which a trace is needed to weigh.</summary>
    public bool UsesFlow => _ranges.UsesFlow;

    /// <summary>
    /// The chance from the ranges alone, before the density map's share, on level ground with no
    /// flow.
    /// </summary>
    /// <param name="height">The ground's height in meters.</param>
    /// <param name="steepness">The ground's steepness, a rise over a run.</param>
    public float Chance(float height, float steepness) => _ranges.Weight(height, steepness);

    /// <summary>The chance from the ranges alone, before the density map's share.</summary>
    /// <param name="height">The ground's height in meters.</param>
    /// <param name="steepness">The ground's steepness, a rise over a run.</param>
    /// <param name="curvature">The ground's curvature, above nothing in a hollow.</param>
    /// <param name="flow">The droplets' traffic there over the field's mean.</param>
    public float Chance(float height, float steepness, float curvature, float flow) =>
        _ranges.Weight(height, steepness, curvature, flow);

    /// <summary>Whether two rules hold the same ranges and blends.</summary>
    /// <param name="other">The other rule.</param>
    public bool Equals(PlacementRule? other) => other is not null && _ranges.Equals(other._ranges);

    /// <summary>A hash of the ranges and blends, equal for equal rules.</summary>
    public override int GetHashCode() => _ranges.GetHashCode();
}
