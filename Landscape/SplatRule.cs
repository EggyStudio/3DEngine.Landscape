namespace Landscape;

/// <summary>
/// Where a material of a splat map lies, a range of height, of steepness, of curvature and of flow,
/// each with a width beyond it over which the material gives way.
/// </summary>
/// <remarks>
/// <para>
/// A material's weight at a point is its height's share times its steepness's share times its
/// curvature's share times its flow's share. A share is one inside its range and falls by Hermite's
/// smooth step to nothing over its blend beyond either end, a blend of nothing ending it at once.
/// An end of infinity leaves the range open on that side, and a range left open is one everywhere,
/// so a rule that names only height and steepness weighs as it did before curvature and flow.
/// </para>
/// <para>
/// Curvature is <see cref="Heightfield.Curvature(int, int)"/>, above nothing in a hollow and below
/// it on a ridge, so sand in the hollows is a least curvature above nothing and bare rock on the
/// ridges a most curvature below it. Flow is the droplets' traffic an <see cref="ErosionTrace"/>
/// holds, one for the field's mean, so the floors of channels are a least flow of several.
/// </para>
/// </remarks>
public sealed record SplatRule
{
    /// <summary>A material's rule.</summary>
    /// <param name="material">The material's name, which an engine draws the material by.</param>
    /// <param name="lowest">The lowest height in meters it covers whole.</param>
    /// <param name="highest">
    /// The highest height in meters it covers whole, at or above the lowest.
    /// </param>
    /// <param name="heightBlend">How many meters beyond either height it gives way over.</param>
    /// <param name="leastSteep">
    /// The least steepness it covers whole, as <see cref="Heightfield.Steepness(int, int)"/> gives
    /// a rise over a run.
    /// </param>
    /// <param name="mostSteep">The most steepness it covers whole, at or above the least.</param>
    /// <param name="steepBlend">How far in steepness beyond either end it gives way over.</param>
    /// <param name="leastCurve">
    /// The least curvature it covers whole, as <see cref="Heightfield.Curvature(int, int)"/> gives
    /// it, above nothing in a hollow.
    /// </param>
    /// <param name="mostCurve">The most curvature it covers whole, at or above the least.</param>
    /// <param name="curveBlend">How far in curvature beyond either end it gives way over.</param>
    /// <param name="leastFlow">
    /// The least flow it covers whole, the droplets' traffic over the field's mean, from nothing.
    /// </param>
    /// <param name="mostFlow">The most flow it covers whole, at or above the least.</param>
    /// <param name="flowBlend">How far in flow beyond either end it gives way over.</param>
    /// <exception cref="ArgumentException">The material has no name.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A range runs downward or is a NaN, or a blend is below nothing or not finite.
    /// </exception>
    public SplatRule(
        string material,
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
        ArgumentException.ThrowIfNullOrWhiteSpace(material);
        if (!(lowest <= highest)) throw new ArgumentOutOfRangeException(nameof(highest), highest, $"A rule's highest height is at or above its lowest, {lowest}.");
        if (!(leastSteep <= mostSteep)) throw new ArgumentOutOfRangeException(nameof(mostSteep), mostSteep, $"A rule's most steepness is at or above its least, {leastSteep}.");
        if (!(heightBlend >= 0f) || !float.IsFinite(heightBlend)) throw new ArgumentOutOfRangeException(nameof(heightBlend), heightBlend, "A blend is a finite number at or above nothing.");
        if (!(steepBlend >= 0f) || !float.IsFinite(steepBlend)) throw new ArgumentOutOfRangeException(nameof(steepBlend), steepBlend, "A blend is a finite number at or above nothing.");
        if (!(leastCurve <= mostCurve)) throw new ArgumentOutOfRangeException(nameof(mostCurve), mostCurve, $"A rule's most curvature is at or above its least, {leastCurve}.");
        if (!(curveBlend >= 0f) || !float.IsFinite(curveBlend)) throw new ArgumentOutOfRangeException(nameof(curveBlend), curveBlend, "A blend is a finite number at or above nothing.");
        if (!(leastFlow >= 0f)) throw new ArgumentOutOfRangeException(nameof(leastFlow), leastFlow, "A rule's least flow is nothing or more.");
        if (!(leastFlow <= mostFlow)) throw new ArgumentOutOfRangeException(nameof(mostFlow), mostFlow, $"A rule's most flow is at or above its least, {leastFlow}.");
        if (!(flowBlend >= 0f) || !float.IsFinite(flowBlend)) throw new ArgumentOutOfRangeException(nameof(flowBlend), flowBlend, "A blend is a finite number at or above nothing.");
        (Material, Lowest, Highest, HeightBlend, LeastSteep, MostSteep, SteepBlend) = (material, lowest, highest, heightBlend, leastSteep, mostSteep, steepBlend);
        (LeastCurve, MostCurve, CurveBlend, LeastFlow, MostFlow, FlowBlend) = (leastCurve, mostCurve, curveBlend, leastFlow, mostFlow, flowBlend);
    }

    /// <summary>The material's name, which an engine draws the material by.</summary>
    public string Material { get; }

    /// <summary>The lowest height in meters it covers whole.</summary>
    public float Lowest { get; }

    /// <summary>The highest height in meters it covers whole.</summary>
    public float Highest { get; }

    /// <summary>How many meters beyond either height it gives way over.</summary>
    public float HeightBlend { get; }

    /// <summary>The least steepness it covers whole, a rise over a run.</summary>
    public float LeastSteep { get; }

    /// <summary>The most steepness it covers whole, a rise over a run.</summary>
    public float MostSteep { get; }

    /// <summary>How far in steepness beyond either end it gives way over.</summary>
    public float SteepBlend { get; }

    /// <summary>The least curvature it covers whole, above nothing in a hollow.</summary>
    public float LeastCurve { get; }

    /// <summary>The most curvature it covers whole.</summary>
    public float MostCurve { get; }

    /// <summary>How far in curvature beyond either end it gives way over.</summary>
    public float CurveBlend { get; }

    /// <summary>The least flow it covers whole, the droplets' traffic over the mean.</summary>
    public float LeastFlow { get; }

    /// <summary>The most flow it covers whole.</summary>
    public float MostFlow { get; }

    /// <summary>How far in flow beyond either end it gives way over.</summary>
    public float FlowBlend { get; }

    /// <summary>
    /// Whether the rule names a range of flow, which a map made from it needs an erosion's trace
    /// to weigh.
    /// </summary>
    public bool UsesFlow => LeastFlow > 0f || MostFlow < float.PositiveInfinity;

    /// <summary>
    /// The material's weight before the weights are brought to one, from nothing to one, on level
    /// ground with no flow.
    /// </summary>
    /// <param name="height">The ground's height in meters.</param>
    /// <param name="steepness">The ground's steepness, a rise over a run.</param>
    public float Weight(float height, float steepness) => Weight(height, steepness, 0f, 0f);

    /// <summary>
    /// The material's weight before the weights are brought to one, from nothing to one.
    /// </summary>
    /// <param name="height">The ground's height in meters.</param>
    /// <param name="steepness">The ground's steepness, a rise over a run.</param>
    /// <param name="curvature">The ground's curvature, above nothing in a hollow.</param>
    /// <param name="flow">The droplets' traffic there over the field's mean.</param>
    public float Weight(float height, float steepness, float curvature, float flow) =>
        Share(height, Lowest, Highest, HeightBlend)
        * Share(steepness, LeastSteep, MostSteep, SteepBlend)
        * Share(curvature, LeastCurve, MostCurve, CurveBlend)
        * Share(flow, LeastFlow, MostFlow, FlowBlend);

    private static float Share(float value, float low, float high, float blend)
    {
        if (value >= low && value <= high) return 1f;
        if (blend == 0f) return 0f;
        var beyond = value < low ? low - value : value - high;
        if (beyond >= blend) return 0f;
        var t = 1f - beyond / blend;
        return t * t * (3f - 2f * t);
    }
}
