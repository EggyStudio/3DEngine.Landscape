// This file ports a shader published by Rune Skovbo Johansen (runevision) on 2026-03-30 with his
// post "Fast and Gorgeous Erosion Filter", at
// https://blog.runevision.com/2026/03/fast-and-gorgeous-erosion-filter.html, and on Shadertoy
// as https://www.shadertoy.com/view/wXcfWn, under the Mozilla Public License, v. 2.0.
//
// This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0. If a copy
// of the MPL was not distributed with this file, You can obtain one at
// https://mozilla.org/MPL/2.0/.
//
// The file takes the shader's integer hash, its ridges function with the weight, the phase and the
// derivatives it gives, and its way of laying the ridges down the slope by turning the slope a
// quarter turn for each octave and feeding what the octave adds back into the slope the next
// octave turns. It leaves the shader's gradient noise and height map, which the module's Noise
// step and the recipe's other steps stand in for, its lighting and its animation. The arithmetic
// differs in two places. The shader's cosine and sine are the polynomials below, so the heights
// are the same to the bit on every system, and the slope the ridges follow is read from the
// heights a recipe has built so far and not from a noise's derivatives.

namespace Landscape;

/// <summary>
/// Ridges laid down the slope of the ground by octaves, the gullies and runnels a slope shows
/// where water has run down it, found from the ground's slope alone.
/// </summary>
/// <remarks>
/// <para>
/// Each octave sums a ridge about a point of each of the nine cells around a point of the field,
/// the ridge's stripes running down the slope, their phase changing across it, as close as the
/// slope is steep. The next octave turns the slope the heights have by then, with what the ridges
/// added to it, so the finer ridges follow the coarser ones. Nothing is carried from point to
/// point, so the step has no order and no flow to follow, it costs a point the same on any
/// ground, and it reads one point away, so a recipe of it builds in tiles.
/// </para>
/// <para>
/// The ridges are a sum of positive weights and a cosine, so they raise the ground by a little more
/// than one <see cref="Strength"/> an octave where it is flat, and by less where the stripes are
/// tighter and cancel. A recipe that must keep its heights sets a stamp below the step to make up
/// for it.
/// </para>
/// <para>
/// The step follows Rune Skovbo Johansen's erosion filter of 2026, from the shader he published
/// with it under the Mozilla Public License, v. 2.0, and this file is under that license. The
/// shader's cosine and sine are polynomials of the angle in turns, since the system's are each C
/// runtime's to round. Its hash is integers alone, and its other operations are the field's own
/// arithmetic.
/// </para>
/// </remarks>
public sealed record RidgeErosion : LandscapeStep
{
    /// <summary>Ridges of a size at a strength, over a count of octaves.</summary>
    /// <param name="scale">The width of the first octave's cells in meters, above nothing.</param>
    /// <param name="strength">
    /// How high the first octave's ridges stand in meters, above nothing.
    /// </param>
    /// <param name="octaves">How many octaves, from one to 16.</param>
    /// <param name="seed">Which ridges, the same seed giving the same ones.</param>
    /// <param name="stripes">
    /// How many stripes a cell holds across a slope of one, from nothing to 64.
    /// </param>
    /// <param name="gain">
    /// How much of an octave's height the next keeps, above nothing and at most one.
    /// </param>
    /// <param name="lacunarity">
    /// How many times narrower each octave's cells are than the one before's, from one to four.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A number is out of the range its parameter gives.
    /// </exception>
    public RidgeErosion(float scale, float strength, int octaves = 4, int seed = 0, float stripes = 2f, float gain = 0.5f, float lacunarity = 2f)
    {
        Scale = scale;
        Strength = strength;
        Octaves = octaves;
        Seed = seed;
        Stripes = stripes;
        Gain = gain;
        Lacunarity = lacunarity;
    }

    /// <summary>The width of the first octave's cells in meters.</summary>
    public float Scale
    {
        get;
        init => field = value > 0f && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Scale), value, "A ridge erosion's scale is a finite number of meters above nothing.");
    }

    /// <summary>How high the first octave's ridges stand in meters.</summary>
    public float Strength
    {
        get;
        init => field = value > 0f && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(Strength), value, "A ridge erosion's strength is a finite number of meters above nothing.");
    }

    /// <summary>How many octaves, from one to 16.</summary>
    public int Octaves
    {
        get;
        init => field = value is >= 1 and <= 16 ? value : throw new ArgumentOutOfRangeException(nameof(Octaves), value, "A ridge erosion takes from one to 16 octaves.");
    }

    /// <summary>Which ridges, the same seed giving the same ones.</summary>
    public int Seed { get; init; }

    /// <summary>How many stripes a cell holds across a slope of one.</summary>
    public float Stripes
    {
        get;
        init => field = value is >= 0f and <= 64f ? value : throw new ArgumentOutOfRangeException(nameof(Stripes), value, "A ridge erosion's stripes are from nothing to 64 a cell.");
    }

    /// <summary>How much of an octave's height the next keeps.</summary>
    public float Gain
    {
        get;
        init => field = value is > 0f and <= 1f ? value : throw new ArgumentOutOfRangeException(nameof(Gain), value, "A gain is above nothing and at most one.");
    }

    /// <summary>How many times narrower each octave's cells are than the one before's.</summary>
    public float Lacunarity
    {
        get;
        init => field = value is >= 1f and <= 4f ? value : throw new ArgumentOutOfRangeException(nameof(Lacunarity), value, "A lacunarity is from one to four.");
    }

    // The slope is read from the point on either side of a point along each axis, and the ridges
    // are found from the point's own place, so a point reads one point away.
    internal override int? Reach => 1;

    internal override void Apply(Heightfield field, BuildContext context)
    {
        var (columns, rows, heights, spacing) = (field.Columns, field.Rows, field.Heights, field.Spacing);

        // The slope of the heights as they stand, from a copy, so that a point's change never
        // reaches the slope another reads and the rows run in any order.
        var before = (float[])heights.Clone();
        var seed = unchecked((uint)Seed);
        context.Options.Rows(0, rows - 1, row =>
        {
            var (above, below) = (Math.Max(row - 1, 0), Math.Min(row + 1, rows - 1));
            for (var column = 0; column < columns; column++)
            {
                var (left, right) = (Math.Max(column - 1, 0), Math.Min(column + 1, columns - 1));
                var slopeX = (before[row * columns + right] - before[row * columns + left]) / ((right - left) * spacing);
                var slopeZ = (before[below * columns + column] - before[above * columns + column]) / ((below - above) * spacing);
                var place = field.Place(column, row);
                var (height, amplitude, frequency) = (0f, Strength, 1f);
                for (var octave = 0; octave < Octaves; octave++)
                {
                    // The slope turned a quarter turn, so the stripes' phase changes across the
                    // slope and the stripes run down it.
                    var curlX = slopeZ * Stripes;
                    var curlZ = -slopeX * Stripes;
                    var scale = Scale / frequency;
                    var (value, dx, dz) = Ridges(place.X / scale, place.Y / scale, curlX, curlZ, seed);
                    height += value * amplitude;

                    // The octave's own slope joins the ground's, the cell's width taking it from
                    // a change a cell to one a meter.
                    slopeX += dx * amplitude / scale;
                    slopeZ += dz * amplitude / scale;
                    amplitude *= Gain;
                    frequency *= Lacunarity;
                }

                heights[row * columns + column] += height;
            }
        });
    }

    // The sum of the ridges of the nine cells about a position, in cells, and its derivatives
    // along each axis, the curl being the slope turned a quarter turn, along which the phase
    // changes. The weight of a cell is the square of one less the squared distance from its point,
    // a falloff like a smooth step's of the distance from the squared distance alone, whose
    // derivative is four times the distance, and the cosine of the stripes' phase rides on it.
    private static (float Value, float DX, float DZ) Ridges(float x, float z, float curlX, float curlZ, uint seed)
    {
        var (floorX, floorZ) = (MathF.Floor(x), MathF.Floor(z));
        var (fractX, fractZ) = (x - floorX, z - floorZ);
        var (cellX, cellZ) = ((int)floorX, (int)floorZ);
        var (value, dx, dz) = (0f, 0f, 0f);
        for (var j = -1; j <= 1; j++)
        {
            for (var i = -1; i <= 1; i++)
            {
                var (hashX, hashZ) = Hash(cellX + i, cellZ + j, seed);
                var (randomX, randomZ) = (i - fractX + hashX, j - fractZ + hashZ);
                var around = 1f - (randomX * randomX + randomZ * randomZ);
                if (!(around > 0f)) continue;

                var weight = around * around;
                var (weightX, weightZ) = (4f * randomX * around, 4f * randomZ * around);
                var turns = randomX * curlX + randomZ * curlZ;
                var (cosine, sine) = (CosTurns(turns), SinTurns(turns));
                value += cosine * weight;
                dx += cosine * weightX + 6.28318530717f * sine * weight * curlX;
                dz += cosine * weightZ + 6.28318530717f * sine * weight * curlZ;
            }
        }

        return (value, dx, dz);
    }

    // The shader's hash of a cell and a seed, a mix of xor and shift and multiply on unsigned
    // integers that wrap, which every system does alike, then the low 28 bits of two of the three
    // over their largest value, for a point of the cell, each from nothing to one.
    internal static (float X, float Z) Hash(int cellX, int cellZ, uint seed)
    {
        unchecked
        {
            uint x = (uint)cellX, y = (uint)cellZ, z = seed;
            x = (x ^ (x >> 17)) * 0xed5ad4bbU;
            y = (y ^ (y >> 17)) * 0xed5ad4bbU;
            z = (z ^ (z >> 17)) * 0xed5ad4bbU;
            x = (x ^ (x >> 11)) * 0xac4c1b51U;
            y = (y ^ (y >> 11)) * 0xac4c1b51U;
            z = (z ^ (z >> 11)) * 0xac4c1b51U;
            x = (x ^ (x >> 15)) * 0x31848babU;
            y = (y ^ (y >> 15)) * 0x31848babU;
            z = (z ^ (z >> 15)) * 0x31848babU;
            x ^= x >> 14;
            y ^= y >> 14;
            z ^= z >> 14;

            for (var round = 0; round < 4; round++)
            {
                (x, y, z) = (((x >> 8) ^ y) * 0x41C64E6DU, ((y >> 8) ^ z) * 0x41C64E6DU, ((z >> 8) ^ x) * 0x41C64E6DU);
            }

            (x, y) = (x ^ y ^ seed, y ^ z ^ seed);
            return ((x & 0x0fffffffU) / (float)0x0fffffff, (y & 0x0fffffffU) / (float)0x0fffffff);
        }
    }

    // The sine of an angle in turns, an odd polynomial of the ninth degree found by Chebyshev
    // interpolation on the quarter turn either side of nothing, to which the turns are folded,
    // with a largest error of 6.7e-9 there, below the float's own step at one.
    internal static float SinTurns(float turns)
    {
        var folded = turns - MathF.Floor(turns + 0.5f);
        if (folded > 0.25f) folded = 0.5f - folded;
        else if (folded < -0.25f) folded = -0.5f - folded;
        var square = folded * folded;
        return folded * (6.283185280154406f + square * (-41.34168061334649f + square * (81.60247636892414f + square * (-76.58117264428098f + square * 39.7598270855719f))));
    }

    // The cosine of an angle in turns, an even polynomial of the tenth degree found the same way
    // on the quarter turn, to which the turns are folded about nothing and the half turn, the
    // cosine changing its sign past the quarter, with a largest error of 2.2e-10 there. It is not
    // the sine a quarter turn on, whose sum would lose the float's low places at large turns.
    internal static float CosTurns(float turns)
    {
        var folded = MathF.Abs(turns - MathF.Floor(turns + 0.5f));
        var sign = 1f;
        if (folded > 0.25f)
        {
            folded = 0.5f - folded;
            sign = -1f;
        }

        var square = folded * folded;
        return sign * (0.9999999997791539f + square * (-19.739208547715712f + square * (64.93934647620202f + square * (-85.453564760667f + square * (60.143889554941296f + square * -24.98143443670416f)))));
    }
}
