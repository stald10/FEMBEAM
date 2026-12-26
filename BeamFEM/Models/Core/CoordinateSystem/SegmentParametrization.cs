using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Telma;
using Telma.Extensions;

namespace BeamFEM.Models.Core.CoordinateSystem;


public sealed class SegmentTriangleParametrization<TSource>(TSource a, TSource b, TSource c) :
    ICoordinateTransform<TSource, Vector2D>
    where TSource : struct, IVectorBase<TSource>
{
    public static bool IsLinear => true;

    private readonly TSource _e1 = b - a;
    private readonly TSource _e2 = c - a;

    private readonly Lazy<(double Area, double InvG00, double InvG01, double InvG11, InverseSegmentTriangleJacobyMatrix<TSource> J)> _cache = new(() =>
    {
        var e1 = b - a;
        var e2 = c - a;
        double g00 = e1 * e1;
        double g01 = e1 * e2;
        double g11 = e2 * e2;

        double detG = g00 * g11 - g01 * g01;
        double area = Math.Sqrt(Math.Max(0.0, detG));
        double inv00 = g11 / detG;
        double inv01 = -g01 / detG;
        double inv11 = g00 / detG;

        return (area, inv00, inv01, inv11, new InverseSegmentTriangleJacobyMatrix<TSource>(e1, e2, inv00, inv01, inv11, area));
    });

    public Vector2D Transform(TSource sourcePoint)
    {
        var (_, inv00, inv01, inv11, _) = _cache.Value;
        var delta = sourcePoint - a;
        double d1 = delta * _e1;
        double d2 = delta * _e2;

        return new(inv00 * d1 + inv01 * d2, inv01 * d1 + inv11 * d2);
    }

    public TSource InverseTransform(Vector2D targetPoint)
    {
        var (xi, eta) = targetPoint;
        return a + _e1 * xi + _e2 * eta;
    }

    public double Jacobian(Vector2D targetPoint) => _cache.Value.Area;

    public IJacobyMatrix<Vector2D, TSource> InverseJacoby() => _cache.Value.J;
}


public sealed class SegmentParametrization<TSource>(TSource a, TSource b) :
    ICoordinateTransform<TSource, Vector1D>
    where TSource : struct, IVectorBase<TSource>
{
    public static bool IsLinear => true;
    private readonly InverseSegmentJacobyMatrix<TSource> _j = new(b - a);
    public TSource Origin { get; } = a;
    public TSource Offset => _j.Offset;


    public Vector1D Transform(TSource sourcePoint)
        => ((sourcePoint - Origin) * Offset) / Offset.NormSqr;

    public TSource InverseTransform(Vector1D targetPoint)
        => Origin + Offset * targetPoint;

    public double Jacobian(Vector1D targetPoint) => Offset.Norm;

    public IJacobyMatrix<Vector1D, TSource> InverseJacoby()
        => _j;
}

public sealed record InverseSegmentTriangleJacobyMatrix<TSource>(
    TSource A,
    TSource B,
    double InvG00,
    double InvG01,
    double InvG11,
    double Area
    ) : IJacobyMatrix<Vector2D, TSource> where TSource : struct, IVectorBase<TSource>
{
    public static bool IsConstant => true;

    public double this[int i, int j]
    {
        get
        {
            Debug.Assert(0 <= i && i < 2);
            Debug.Assert(0 <= j && j < TSource.Dimensions);

            double e1j = A.AsSpan()[j];
            double e2j = B.AsSpan()[j];

            return i == 0
                ? InvG00 * e1j + InvG01 * e2j
                : InvG01 * e1j + InvG11 * e2j;
        }
    }

    public double this[int i, int j, Vector2D _] => this[i, j];
    public double Det(Vector2D _) => 1.0 / Area;
}

public sealed record InverseSegmentJacobyMatrix<TSource>(
    TSource Offset
) : IJacobyMatrix<Vector1D, TSource>
    where TSource : struct, IVectorBase<TSource>
{
    public static bool IsConstant => true;
    public double this[int i, int j]
    {
        get
        {
            Debug.Assert(0 <= i && i < IJacobyMatrix<Vector1D, TSource>.Rows);
            Debug.Assert(0 <= j && j < IJacobyMatrix<Vector1D, TSource>.Columns);
            return Offset.AsSpan()[j];
        }
    }
    public double this[int i, int j, Vector1D _] => this[i, j];
    public double Det(Vector1D _) => 1.0 / Offset.Norm;
}