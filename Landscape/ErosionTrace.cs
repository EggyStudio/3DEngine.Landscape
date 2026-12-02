using System.Numerics;

namespace Landscape;

/// <summary>
/// Where the droplets of a <see cref="HydraulicErosion"/> ran and where they laid their sediment
/// down, a value at each point of the field.
/// </summary>
/// <remarks>
/// <para>
/// Flow is the water that passed a point, each droplet giving the water it still carried to the
/// four points about it at each step by their bilinear shares, and is given over the field's mean,
/// so one is the traffic an average point saw, and the floors of channels lie at several. Deposit
/// is the meters of sediment laid on a point over the whole run, the fans at the feet of slopes
/// and the bars of channels. A droplet that left over the field's edge adds nothing past it.
/// </para>
/// <para>
/// The trace reads what the droplets did and changes nothing of them, so a field is eroded to the
/// same bits with a trace kept as without one. A flow range in a <see cref="SplatRule"/> or a
/// <see cref="PlacementRule"/> reads it, which is why those need one.
/// </para>
/// </remarks>
public sealed class ErosionTrace
{
    private readonly float[] _flow;
    private readonly float[] _deposit;

    internal ErosionTrace(int columns, int rows, float[] traffic, float[] deposit)
    {
        (Columns, Rows, _deposit) = (columns, rows, deposit);
        var total = 0.0;
        foreach (var water in traffic) total += water;
        var mean = (float)(total / traffic.Length);
        _flow = mean > 0f ? [.. traffic.Select(water => water / mean)] : traffic;
    }

    /// <summary>How many points a row has along X, the field's.</summary>
    public int Columns { get; }

    /// <summary>How many rows of points there are along Z, the field's.</summary>
    public int Rows { get; }

    /// <summary>
    /// The flow at a point, the water that passed it over the field's mean, nothing where none did.
    /// </summary>
    /// <param name="column">The point's column, from zero along X.</param>
    /// <param name="row">The point's row, from zero along Z.</param>
    public float Flow(int column, int row) => _flow[Index(column, row)];

    /// <summary>The meters of sediment laid on a point over the run.</summary>
    /// <param name="column">The point's column, from zero along X.</param>
    /// <param name="row">The point's row, from zero along Z.</param>
    public float Deposit(int column, int row) => _deposit[Index(column, row)];

    /// <summary>The flow at a place over a field of the trace's size, bilinear.</summary>
    /// <param name="field">The field the trace is of, which gives where its points lie.</param>
    /// <param name="place">
    /// The place across the ground, X in X and Z in Y, about the field's middle.
    /// </param>
    /// <exception cref="ArgumentException">The field is not of the trace's size.</exception>
    public float Flow(Heightfield field, Vector2 place) => Blend(_flow, field, place);

    /// <summary>
    /// The meters of sediment at a place over a field of the trace's size, bilinear between points.
    /// </summary>
    /// <param name="field">The field the trace is of, which gives where its points lie.</param>
    /// <param name="place">
    /// The place across the ground, X in X and Z in Y, about the field's middle.
    /// </param>
    /// <exception cref="ArgumentException">The field is not of the trace's size.</exception>
    public float Deposit(Heightfield field, Vector2 place) => Blend(_deposit, field, place);

    private int Index(int column, int row)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)column, (uint)Columns, nameof(column));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)row, (uint)Rows, nameof(row));
        return row * Columns + column;
    }

    private float Blend(float[] values, Heightfield field, Vector2 place)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (field.Columns != Columns || field.Rows != Rows) throw new ArgumentException($"The trace is of {Columns} by {Rows} points and the field of {field.Columns} by {field.Rows}.", nameof(field));
        var x = Math.Clamp(place.X / field.Spacing + (Columns - 1) * 0.5f, 0f, Columns - 1);
        var z = Math.Clamp(place.Y / field.Spacing + (Rows - 1) * 0.5f, 0f, Rows - 1);
        var (column, row) = (Math.Min((int)x, Columns - 2), Math.Min((int)z, Rows - 2));
        var (across, along) = (x - column, z - row);
        float At(int c, int r) => values[r * Columns + c];
        var near = At(column, row) + (At(column + 1, row) - At(column, row)) * across;
        var far = At(column, row + 1) + (At(column + 1, row + 1) - At(column, row + 1)) * across;
        return near + (far - near) * along;
    }
}
