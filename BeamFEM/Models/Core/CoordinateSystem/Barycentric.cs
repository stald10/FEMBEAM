using System;
using System.Collections.Generic;
using System.Text;
using Telma;

namespace BeamFEM.Models.Core.CoordinateSystem;

public sealed record BarycentricCoordinateSystem : ICoordinateTransform<Vector2D, Vector2D>
{
    public Vector2D A { get; }
    public Vector2D B { get; }
    public Vector2D C { get; }

    public readonly ConstantJacobyMatrix2X2 J;

    private readonly Lazy<ConstantJacobyMatrix2X2> _invJ;

    public static bool IsLinear => true;

    public BarycentricCoordinateSystem(Vector2D a, Vector2D b, Vector2D c)
    {
        A = a; B = b; C = c;
        J = new(new[,] {
            {B.X - A.X, C.X - A.X},
            {B.Y - A.Y, C.Y - A.Y}
        });
        _invJ = new(() => J.Inverse());
    }

    public Vector2D Transform(Vector2D sourcePoint)
    {
        var invJ = _invJ.Value;
        var delta = sourcePoint - A;
        return invJ * delta;
    }

    public Vector2D InverseTransform(Vector2D targetPoint)
    {
        (var xi, var eta) = targetPoint;
        return A * (1 - xi - eta) + B * xi + C * eta;
    }

    public double Jacobian(Vector2D targetPoint) => J.Det(targetPoint);
    public IJacobyMatrix<Vector2D, Vector2D> InverseJacoby() => _invJ.Value;
}

public sealed record BarycentricCoordinateSystem3D : ICoordinateTransform<Vector3D, Vector3D> 
{
    public Vector3D A { get; }
    public Vector3D B { get; }
    public Vector3D C { get; }
    public Vector3D D { get; }

    public readonly ConstantJacobyMatrix3X3 J;
    private readonly Lazy<ConstantJacobyMatrix3X3> _invJ;

    public static bool IsLinear => true;

    public BarycentricCoordinateSystem3D(Vector3D a, Vector3D b, Vector3D c, Vector3D d) 
    {
        A = a; B = b; C = c; D = d;
        J = new(new[,] 
        {
            { B.X - A.X, C.X - A.X, D.X - A.X},
            { B.Y - A.Y, C.Y - A.Y, D.Y - A.Y},
            { B.Z - A.Z, C.Z - A.Z, D.Z - A.Z}
        });
        _invJ = new(() => J.Inverse());
    }

    public Vector3D Transform(Vector3D sourcePoint) 
    {
        var invJ = _invJ.Value;
        var delta = sourcePoint - A;
        return invJ * delta;
    }

    public Vector3D InverseTransform(Vector3D targetPoint) 
    {
        (var xi, var eta, var mu) = targetPoint;
        return A * (1 - xi - eta - mu) + B * xi + C * eta + D * mu;
    }


    public double Jacobian(Vector3D targetPoint) => J.Det(targetPoint);
    public IJacobyMatrix<Vector3D, Vector3D> InverseJacoby() => _invJ.Value;
}