using System.Numerics;

namespace Landscape;

/// <summary>
/// The planes of a view a host passes to <see cref="LandscapeLod"/>, which leaves out the nodes
/// whose boxes lie wholly outside any one of them.
/// </summary>
/// <remarks>
/// The module holds no camera, so a host gives the planes, in the field's axes about its middle,
/// each with its normal toward the inside, or its view and projection matrices, which
/// <see cref="FromViewProjection"/> reads the planes from. A box that touches the frustum's corner
/// regions without touching the frustum is kept, as in every plane test of boxes, so a node is
/// never dropped that a view could see.
/// </remarks>
public sealed class LandscapeFrustum
{
    private readonly Plane[] _planes;

    /// <summary>A frustum of planes whose normals point toward the inside.</summary>
    /// <param name="planes">The planes, of any scale.</param>
    /// <exception cref="ArgumentNullException">The planes are null.</exception>
    /// <exception cref="ArgumentException">
    /// A plane has a number that is not finite or a normal of no length.
    /// </exception>
    public LandscapeFrustum(IReadOnlyList<Plane> planes)
    {
        ArgumentNullException.ThrowIfNull(planes);
        _planes = [.. planes];
        foreach (var plane in _planes)
        {
            if (!float.IsFinite(plane.Normal.X + plane.Normal.Y + plane.Normal.Z + plane.D)
                || (plane.Normal.X == 0f && plane.Normal.Y == 0f && plane.Normal.Z == 0f))
                throw new ArgumentException("A frustum's planes are finite and have a normal.", nameof(planes));
        }
    }

    /// <summary>The planes, their normals toward the inside.</summary>
    public IReadOnlyList<Plane> Planes => _planes;

    /// <summary>The six planes of the view a view-projection matrix gives.</summary>
    /// <param name="viewProjection">
    /// The matrix that takes a place in the field's axes to the clip space, a row vector times the
    /// matrix as <see cref="Matrix4x4"/> has it.
    /// </param>
    /// <param name="depthZeroToOne">
    /// Whether the clip space's depth runs from zero at the near plane to one at the far, as
    /// <see cref="Matrix4x4.CreatePerspectiveFieldOfView"/> gives, and not from minus one.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The matrix holds a number that is not finite.
    /// </exception>
    public static LandscapeFrustum FromViewProjection(Matrix4x4 viewProjection, bool depthZeroToOne = true)
    {
        var m = viewProjection;
        static Plane Of(float a, float b, float c, float d) => new(a, b, c, d);
        return new LandscapeFrustum(
        [
            Of(m.M14 + m.M11, m.M24 + m.M21, m.M34 + m.M31, m.M44 + m.M41),
            Of(m.M14 - m.M11, m.M24 - m.M21, m.M34 - m.M31, m.M44 - m.M41),
            Of(m.M14 + m.M12, m.M24 + m.M22, m.M34 + m.M32, m.M44 + m.M42),
            Of(m.M14 - m.M12, m.M24 - m.M22, m.M34 - m.M32, m.M44 - m.M42),
            depthZeroToOne
                ? Of(m.M13, m.M23, m.M33, m.M43)
                : Of(m.M14 + m.M13, m.M24 + m.M23, m.M34 + m.M33, m.M44 + m.M43),
            Of(m.M14 - m.M13, m.M24 - m.M23, m.M34 - m.M33, m.M44 - m.M43),
        ]);
    }

    /// <summary>Whether a box lies at least partly inside every plane.</summary>
    /// <param name="low">The box's least corner.</param>
    /// <param name="high">The box's greatest corner.</param>
    public bool Intersects(Vector3 low, Vector3 high)
    {
        foreach (var plane in _planes)
        {
            var n = plane.Normal;

            // The box's corner farthest along the normal, which is inside whenever any is.
            var x = n.X >= 0f ? high.X : low.X;
            var y = n.Y >= 0f ? high.Y : low.Y;
            var z = n.Z >= 0f ? high.Z : low.Z;
            if (n.X * x + n.Y * y + n.Z * z + plane.D < 0f) return false;
        }

        return true;
    }
}
