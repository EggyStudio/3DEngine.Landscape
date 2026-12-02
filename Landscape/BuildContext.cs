namespace Landscape;

// What a step is built with, the engine's pictures and the build's options, and where a
// hydraulic erosion leaves its trace for the builder to keep.
internal sealed record BuildContext(ILandscapePictures? Pictures, BuildOptions Options)
{
    public static BuildContext Alone { get; } = new(null, BuildOptions.Default);

    // The trace of the erosion the step applied, or none, which the builder reads and clears
    // after each step.
    public ErosionTrace? Erosion { get; set; }
}
