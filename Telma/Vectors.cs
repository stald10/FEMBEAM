using System.Diagnostics;
using System.Runtime.CompilerServices;
using Telma.Extensions;

namespace Telma;

public enum AngleMeasureUnits { Radians = 0, Degrees = 1 };

public readonly struct Vector1D(double x) : IVectorBase<Vector1D>
{
    public static int Dimensions => 1;
    public static Vector1D Zero { get; } = new(0);
    public static Vector1D XAxis { get; } = new(1);
    public static Vector1D[] Axes { get; } = [XAxis];

    public double X { get; } = x;

    public double Norm => X;
    public double NormSqr => X * X;
    public double MaxNorm => X;
    public Vector1D Round(int digits) => Math.Round(X, digits);

    public Vector1D As1D() => this;
    public Vector2D As2D() => new(X, 0);
    public Vector3D As3D() => new(X, 0, 0);

    public double this[int i] => i switch
    {
        0 => X,
        _ => throw new IndexOutOfRangeException($"Index i = {i}, out of range 0..={Dimensions - 1}")
    };

    public Vector1D WithComponent(int i, double value) => i switch
    {
        0 => value,
        _ => throw new IndexOutOfRangeException($"Index i = {i}, out of range 0..={Dimensions - 1}")
    };

    public bool Equals(Vector1D b) => X == b.X;
    public override bool Equals(object? obj) => obj is Vector1D vec && Equals(vec);
    public override int GetHashCode() => X.GetHashCode();

    #region Constructors
    public static Vector1D FromSpan(ReadOnlySpan<double> span)
    {
        Debug.Assert(span.Length == Dimensions);
        return span[0];
    }
    #endregion

    #region Static operators
    public static implicit operator Vector1D(double v) => new(v);
    public static implicit operator double(Vector1D v) => v.X;
    public static Vector1D operator -(Vector1D a) => -a.X;
    public static Vector1D operator +(Vector1D a, Vector1D b) => a.X + b.X;
    public static Vector1D operator -(Vector1D a, Vector1D b) => a.X - b.X;
    public static Vector1D operator *(Vector1D a, double v) => a.X * v;
    public static double operator *(Vector1D a, Vector1D b) => a.X * b.X;
    public static Vector1D operator /(Vector1D a, double v) => a.X / v;
    public static bool operator ==(Vector1D a, Vector1D b) => a.X == b.X;
    public static bool operator !=(Vector1D a, Vector1D b) => a.X != b.X;

    public static bool operator >(Vector1D a, Vector1D b) => a.X > b.X;
    public static bool operator >=(Vector1D a, Vector1D b) => a.X >= b.X;
    public static bool operator <(Vector1D a, Vector1D b) => a.X < b.X;
    public static bool operator <=(Vector1D a, Vector1D b) => a.X <= b.X;

    public static Vector1D Min(Vector1D a, Vector1D b) => Math.Min(a.X, b.X);
    public static Vector1D Max(Vector1D a, Vector1D b) => Math.Max(a.X, b.X);
    #endregion
}

public readonly struct Vector2D(double x, double y) : IVectorBase<Vector2D>
{
    public static int Dimensions => 2;
    public static Vector2D Zero { get; } = new(0, 0);
    public static Vector2D XAxis { get; } = new(1, 0);
    public static Vector2D YAxis { get; } = new(0, 1);
    public static Vector2D[] Axes { get; } = [XAxis, YAxis];

    public double X { get; } = x;
    public double Y { get; } = y;

    public double Norm => Math.Sqrt(NormSqr);
    public double NormSqr => X * X + Y * Y;
    public double MaxNorm => Math.Max(Math.Abs(X), Math.Abs(Y));
    public Vector2D Round(int digits) => new(Math.Round(X, digits), Math.Round(Y, digits));

    public Vector1D As1D() => X;
    public Vector2D As2D() => this;
    public Vector3D As3D() => new(X, Y, 0);

    public double this[int i] => i switch
    {
        0 => X,
        1 => Y,
        _ => throw new IndexOutOfRangeException($"Index i = {i}, out of range 0..={Dimensions - 1}")
    };

    public Vector2D WithComponent(int i, double value) => i switch
    {
        0 => new(value, Y),
        1 => new(X, value),
        _ => throw new IndexOutOfRangeException($"Index i = {i}, out of range 0..={Dimensions - 1}")
    };

    public double Cross(Vector2D other) => X * other.Y - Y * other.X;

    public bool Equals(Vector2D b) => X == b.X && Y == b.Y;
    public override bool Equals(object? obj) => obj is Vector2D vec && Equals(vec);
    public override int GetHashCode() => HashCode.Combine(X, Y);

    public void Deconstruct(out double x, out double y) => (x, y) = (X, Y);

    #region Constructors
    public static Vector2D FromSpan(ReadOnlySpan<double> span)
    {
        Debug.Assert(span.Length == Dimensions);
        return new(span[0], span[1]);
    }
    #endregion

    #region Parsing
    public override string ToString() => $"Vec({X}, {Y})";

    public static bool TryParse(string line, out Vector2D res)
    {
        double x, y;
        var words = line.Split([' ', '\t', ',', '>', '<', '(', ')'], StringSplitOptions.RemoveEmptyEntries);
        if (words[0] == "Vec")
        {
            if (words.Length != 3 || !double.TryParse(words[1], out x) || !double.TryParse(words[2], out y))
            {
                res = Zero;
                return false;
            }
            else { res = new Vector2D(x, y); return true; }
        }
        if (words.Length != 2 || !double.TryParse(words[0], out x) || !double.TryParse(words[1], out y))
        {
            res = Zero;
            return false;
        }
        else { res = new Vector2D(x, y); return true; }
    }

    public static Vector2D Parse(string line)
    {
        if (!TryParse(line, out Vector2D res))
            throw new FormatException($"Can't parse Vector2D from {line}");
        return res;
    }
    #endregion

    #region Static operators
    public static Vector2D operator -(Vector2D a) => new(-a.X, -a.Y);
    public static Vector2D operator +(Vector2D a, Vector2D b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector2D operator -(Vector2D a, Vector2D b) => new(a.X - b.X, a.Y - b.Y);
    public static Vector2D operator /(Vector2D a, double v) => new(a.X / v, a.Y / v);
    public static Vector2D operator *(Vector2D a, double v) => new(a.X * v, a.Y * v);
    public static Vector2D operator *(double v, Vector2D a) => new(v * a.X, v * a.Y);
    public static double operator *(Vector2D a, Vector2D b) => a.X * b.X + a.Y * b.Y;
    public static bool operator ==(Vector2D a, Vector2D b) => a.X == b.X && a.Y == b.Y;
    public static bool operator !=(Vector2D a, Vector2D b) => a.X != b.X || a.Y != b.Y;

    public static bool operator >(Vector2D a, Vector2D b) => a.X > b.X && a.Y > b.Y;
    public static bool operator >=(Vector2D a, Vector2D b) => a.X >= b.X && a.Y >= b.Y;
    public static bool operator <(Vector2D a, Vector2D b) => b > a;
    public static bool operator <=(Vector2D a, Vector2D b) => b >= a;

    public static Vector2D Min(Vector2D a, Vector2D b) => new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y));
    public static Vector2D Max(Vector2D a, Vector2D b) => new(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
    #endregion
}

public readonly struct Vector20D(
    double x1, double x2,
    double x3, double x4,
    double x5, double x6,
    double x7, double x8,
    double x9, double x10,
    double x11, double x12,
    double x13, double x14,
    double x15, double x16,
    double x17, double x18,
    double x19, double x20) : IVectorBase<Vector20D>
{
    public double this[int i] => i switch
        {
                0 => X1,
                1 => X2,
                2 => X3,
                3 => X4,
                4 => X5,
                5 => X6,
                6 => X7,
                7 => X8,
                8 => X9,
                9 => X10,
                10 => X11,
                11 => X12,
                12 => X13,
                13 => X14,
                14 => X15,
                15 => X16,
                16 => X17,
                17 => X18,
                18 => X19,
                19 => X20,
                _ => throw new IndexOutOfRangeException($"Index i = {i}, out of range 0..={Dimensions - 1}")
        };

    public static int Dimensions => 20;

    public static Vector20D Zero { get; } = new(0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0);

    public static Vector20D X1Axis { get; } = new(1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X2Axis { get; } = new(0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X3Axis { get; } = new(0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X4Axis { get; } = new(0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X5Axis { get; } = new(0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X6Axis { get; } = new(0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X7Axis { get; } = new(0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X8Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X9Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X10Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X11Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X12Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X13Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0);
    public static Vector20D X14Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0);
    public static Vector20D X15Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0);
    public static Vector20D X16Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0);
    public static Vector20D X17Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0);
    public static Vector20D X18Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0);
    public static Vector20D X19Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0);
    public static Vector20D X20Axis { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1);

    public static Vector20D[] Axes { get; } = [
                X1Axis, X2Axis, X3Axis, X4Axis, X5Axis,
                X6Axis, X7Axis, X8Axis, X9Axis, X10Axis,
                X11Axis, X12Axis, X13Axis, X14Axis, X15Axis,
                X16Axis, X17Axis, X18Axis, X19Axis, X20Axis];

    public double X1 { get; } = x1;
    public double X2 { get; } = x2;
    public double X3 { get; } = x3;
    public double X4 { get; } = x4;
    public double X5 { get; } = x5;
    public double X6 { get; } = x6;
    public double X7 { get; } = x7;
    public double X8 { get; } = x8;
    public double X9 { get; } = x9;
    public double X10 { get; } = x10;
    public double X11 { get; } = x11;
    public double X12 { get; } = x12;
    public double X13 { get; } = x13;
    public double X14 { get; } = x14;
    public double X15 { get; } = x15;
    public double X16 { get; } = x16;
    public double X17 { get; } = x17;
    public double X18 { get; } = x18;
    public double X19 { get; } = x19;
    public double X20 { get; } = x20;



    public double Norm => Math.Sqrt(NormSqr);

    public double NormSqr => X1*X1  +   X2*X2 +   X3*X3 * X4*X4 + 
                             X5*X5  +   X6*X6 +   X7*X7 + X8*X8 +
                             X9*X9  + X10*X10 + X11*X11 + X12*X12 +
                             X13 * X13 + X14*X14 + X15*X15 + X16*X16 + 
                             X17*X17 + X18*X18 + X19*X19 + X20*X20; 

    public double MaxNorm => 0;

    public static Vector20D FromSpan(ReadOnlySpan<double> span)
    {
        Debug.Assert(span.Length == Dimensions);
        return new(span[0], span[1], span[2], span[3], span[4], span[5], span[6], span[7], span[8], span[9], span[10],
                   span[11], span[12], span[13], span[14], span[15], span[16], span[17], span[18], span[19]);
    }

    public Vector1D As1D() => X1;

    public Vector2D As2D() => new(X1, X2);

    public Vector3D As3D() => new(X1, X2,X3);

    public Vector20D Round(int digits) => new(
        Math.Round(X1, digits), 
        Math.Round(X2, digits), 
        Math.Round(X3, digits),
        Math.Round(X4, digits),
        Math.Round(X5, digits),
        Math.Round(X6, digits),
        Math.Round(X7, digits),
        Math.Round(X8, digits),
        Math.Round(X9, digits),
        Math.Round(X10, digits),
        Math.Round(X11, digits),
        Math.Round(X12, digits),
        Math.Round(X13, digits),
        Math.Round(X14, digits),
        Math.Round(X15, digits),
        Math.Round(X16, digits),
        Math.Round(X17, digits),
        Math.Round(X18, digits),
        Math.Round(X19, digits),
        Math.Round(X20, digits)
        );

    public Vector20D WithComponent(int i, double value) => i switch
    {
        0 =>    new(value, X2, X3,X4,X5,X6,X7,X8,X9,X10,X11,X12,X13,X14,X15,X16,X17,X18,X19,X20),
        1 =>    new(X1, value, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        2 =>    new(X1, X2, value, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        3 =>    new(X1, X2, X3, value, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        4 =>    new(X1, X2, X3, X4, value, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        5 =>    new(X1, X2, X3, X4, X5, value, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        6 =>    new(X1, X2, X3, X4, X5, X6, value, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        7 =>    new(X1, X2, X3, X4, X5, X6, X7, value, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        8 =>    new(X1, X2, X3, X4, X5, X6, X7, X8, value, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        9 =>    new(X1, X2, X3, X4, X5, X6, X7, X8, X9, value, X11, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        10 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, value, X12, X13, X14, X15, X16, X17, X18, X19, X20),
        11 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, value, X13, X14, X15, X16, X17, X18, X19, X20),
        12 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, value, X14, X15, X16, X17, X18, X19, X20),
        13 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, value, X15, X16, X17, X18, X19, X20),
        14 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, value, X16, X17, X18, X19, X20),
        15 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, value, X17, X18, X19, X20),
        16 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, value, X18, X19, X20),
        17 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, value, X19, X20),
        18 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, value, X20),
        19 =>   new(X1, X2, X3, X4, X5, X6, X7, X8, X9, X10, X11, X12, X13, X14, X15, X16, X17, X18, X19, value),
        _ => throw new IndexOutOfRangeException($"Index i = {i}, out of range 0..={Dimensions - 1}")
    };

    #region Static operators
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D operator -(Vector20D a) => new(-a.X1, -a.X2, -a.X3, -a.X4, -a.X5,-a.X6, -a.X7, -a.X8, -a.X9, -a.X10, -a.X11, -a.X12, -a.X13,-a.X14,-a.X15,-a.X16,-a.X17,-a.X18, -a.X19,-a.X20);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D operator +(Vector20D a) => a;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double operator *(Vector20D a, Vector20D b) => a.X1 * b.X1 + a.X2 * b.X2 + a.X3 * b.X3 + a.X4*b.X4 + a.X5*b.X5 + 
                                                                 a.X6*b.X6 + a.X7 * b.X7 +   a.X8*b.X8   + a.X9*b.X9 + a.X10*b.X10 +
                                                                 a.X11*b.X11 + a.X12*b.X12 + a.X13*b.X13 + a.X14*b.X14 + a.X15 * b.X15 + 
                                                                 a.X16*b.X16 + a.X17 *b.X17 + a.X18*b.X18 + a.X19*b.X19 + a.X20*b.X20;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D operator *(double a, Vector20D b) => new(
        a * b.X1, 
        a * b.X2, 
        a * b.X3,
        a * b.X4,
        a * b.X5,
        a * b.X6,
        a * b.X7,
        a * b.X8,
        a * b.X9,
        a * b.X10,
        a * b.X11,
        a * b.X12,
        a * b.X13,
        a * b.X14,
        a * b.X15,
        a * b.X16,
        a * b.X17,
        a * b.X18,
        a * b.X19,
        a * b.X20
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D operator *(Vector20D b, double a) => new(
        a * b.X1,
        a * b.X2,
        a * b.X3,
        a * b.X4,
        a * b.X5,
        a * b.X6,
        a * b.X7,
        a * b.X8,
        a * b.X9,
        a * b.X10,
        a * b.X11,
        a * b.X12,
        a * b.X13,
        a * b.X14,
        a * b.X15,
        a * b.X16,
        a * b.X17,
        a * b.X18,
        a * b.X19,
        a * b.X20
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D operator /(Vector20D a, double v) => new(
        a.X1 / v,
        a.X2 / v,
        a.X3 / v,
        a.X4 / v,
        a.X5 / v,
        a.X6 / v,
        a.X7 / v,
        a.X8 / v,
        a.X9 / v,
        a.X10 / v,
        a.X11 / v,
        a.X12 / v,
        a.X13 / v,
        a.X14 / v,
        a.X15 / v,
        a.X16 / v,
        a.X17 / v,
        a.X18 / v,
        a.X19 / v,
        a.X20 / v
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D operator +(Vector20D a, Vector20D b) => new(
        a.X1 + b.X1 ,
        a.X2 + b.X2 ,
        a.X3 + b.X3 ,
        a.X4 + b.X4 ,
        a.X5 + b.X5 ,
        a.X6 + b.X6 ,
        a.X7 + b.X7 ,
        a.X8 + b.X8 ,
        a.X9 + b.X9 ,
        a.X10 +b.X10,
        a.X11 +b.X11,
        a.X12 +b.X12,
        a.X13 +b.X13,
        a.X14 +b.X14,
        a.X15 +b.X15,
        a.X16 +b.X16,
        a.X17 +b.X17,
        a.X18 +b.X18,
        a.X19 +b.X19,
        a.X20 +b.X20
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D operator -(Vector20D a, Vector20D b) => new(
        a.X1  - b.X1,
        a.X2  - b.X2,
        a.X3  - b.X3,
        a.X4  - b.X4,
        a.X5  - b.X5,
        a.X6  - b.X6,
        a.X7  - b.X7,
        a.X8  - b.X8,
        a.X9  - b.X9,
        a.X10 - b.X10,
        a.X11 - b.X11,
        a.X12 - b.X12,
        a.X13 - b.X13,
        a.X14 - b.X14,
        a.X15 - b.X15,
        a.X16 - b.X16,
        a.X17 - b.X17,
        a.X18 - b.X18,
        a.X19 - b.X19,
        a.X20 - b.X20
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Vector20D a, Vector20D b) => 
        a.X1 == b.X1 && 
        a.X2 == b.X2 && 
        a.X3 == b.X3 &&
        a.X4 == b.X4 &&
        a.X5 == b.X5 &&
        a.X6 == b.X6 &&
        a.X7 == b.X7 &&
        a.X8 == b.X8 &&
        a.X9 == b.X9 &&
        a.X10 == b.X10 &&
        a.X11 == b.X11 &&
        a.X12 == b.X12 &&
        a.X13 == b.X13 &&
        a.X14 == b.X14 &&
        a.X15 == b.X15 &&
        a.X16 == b.X16 &&
        a.X17 == b.X17 &&
        a.X18 == b.X18 &&
        a.X19 == b.X19 &&
        a.X20 == b.X20;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(Vector20D a, Vector20D b) => 
        a.X1 != b.X1 || 
        a.X2 != b.X2 || 
        a.X3 != b.X3 ||
        a.X4 != b.X4 ||
        a.X5 != b.X5 ||
        a.X6 != b.X6 ||
        a.X7 != b.X7 ||
        a.X8 != b.X8 ||
        a.X9 != b.X9 ||
        a.X10 != b.X10 ||
        a.X11 != b.X11 ||
        a.X12 != b.X12 ||
        a.X13 != b.X13 ||
        a.X14 != b.X14 ||
        a.X15 != b.X15 ||
        a.X16 != b.X16 ||
        a.X17 != b.X17 ||
        a.X18 != b.X18 ||
        a.X19 != b.X19 ||
        a.X20 != b.X20;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator >(Vector20D a, Vector20D b) => 
        a.X1 > b.X1 && 
        a.X2 > b.X2 && 
        a.X3 > b.X3 &&
        a.X4 > b.X4 &&
        a.X5 > b.X5 &&
        a.X6 > b.X6 &&
        a.X7 > b.X7 &&
        a.X8 > b.X8 &&
        a.X9 > b.X9 &&
        a.X10 > b.X10 &&
        a.X11 > b.X11 &&
        a.X12 > b.X12 &&
        a.X13 > b.X13 &&
        a.X14 > b.X14 &&
        a.X15 > b.X15 &&
        a.X16 > b.X16 &&
        a.X17 > b.X17 &&
        a.X18 > b.X18 &&
        a.X19 > b.X19 &&
        a.X20 > b.X20;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator >=(Vector20D a, Vector20D b) => 
        a.X1 >= b.X1 && 
        a.X2 >= b.X2 && 
        a.X3 >= b.X3 && 
        a.X4 >= b.X4 && 
        a.X5 >= b.X5 && 
        a.X6 >= b.X6 && 
        a.X7 >= b.X7 && 
        a.X8 >= b.X8 && 
        a.X9 >= b.X9 && 
        a.X10 >= b.X10 && 
        a.X11 >= b.X11 && 
        a.X12 >= b.X12 && 
        a.X13 >= b.X13 && 
        a.X14 >= b.X14 && 
        a.X15 >= b.X15 && 
        a.X16 >= b.X16 && 
        a.X17 >= b.X17 && 
        a.X18 >= b.X18 && 
        a.X19 >= b.X19 && 
        a.X20 >= b.X20
        ;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator <(Vector20D a, Vector20D b) => b > a;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator <=(Vector20D a, Vector20D b) => b >= a;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D Cross(Vector20D v1, Vector20D v2) => throw new NotSupportedException();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Mixed(Vector20D v1, Vector20D v2, Vector20D v3) => throw new NotSupportedException();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D Min(Vector20D a, Vector20D b) => new (
        Math.Min(a.X1, b.X1), 
        Math.Min(a.X2, b.X2), 
        Math.Min(a.X3, b.X3),
        Math.Min(a.X4, b.X4),
        Math.Min(a.X5, b.X5),
        Math.Min(a.X6, b.X6),
        Math.Min(a.X7, b.X7),
        Math.Min(a.X8, b.X8),
        Math.Min(a.X9, b.X9),
        Math.Min(a.X10, b.X10),
        Math.Min(a.X11, b.X11),
        Math.Min(a.X12, b.X12),
        Math.Min(a.X13, b.X13),
        Math.Min(a.X14, b.X14),
        Math.Min(a.X15, b.X15),
        Math.Min(a.X16, b.X16),
        Math.Min(a.X17, b.X17),
        Math.Min(a.X18, b.X18),
        Math.Min(a.X19, b.X19),
        Math.Min(a.X20, b.X20)
        );

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector20D Max(Vector20D a, Vector20D b) => new(
        Math.Max(a.X1, b.X1), 
        Math.Max(a.X2, b.X2), 
        Math.Max(a.X3, b.X3),
        Math.Max(a.X4, b.X4),
        Math.Max(a.X5, b.X5),
        Math.Max(a.X6, b.X6),
        Math.Max(a.X7, b.X7),
        Math.Max(a.X8, b.X8),
        Math.Max(a.X9, b.X9),
        Math.Max(a.X10, b.X10),
        Math.Max(a.X11, b.X11),
        Math.Max(a.X12, b.X12),
        Math.Max(a.X13, b.X13),
        Math.Max(a.X14, b.X14),
        Math.Max(a.X15, b.X15),
        Math.Max(a.X16, b.X16),
        Math.Max(a.X17, b.X17),
        Math.Max(a.X18, b.X18),
        Math.Max(a.X19, b.X19),
        Math.Max(a.X20, b.X20)
        );
    #endregion

    public Vector20D Cross(Vector20D other) => throw new NotSupportedException();

    public bool Equals(Vector20D b) => 
        b.X1 ==  X1 && 
        b.X2 ==  X2 && 
        b.X3 ==  X3 && 
        b.X4 ==  X4 && 
        b.X5 ==  X5 && 
        b.X6 ==  X6 && 
        b.X7 ==  X7 && 
        b.X8 ==  X8 && 
        b.X9 ==  X9 && 
        b.X10 == X10 && 
        b.X11 == X11 && 
        b.X12 == X12 && 
        b.X13 == X13 && 
        b.X14 == X14 && 
        b.X15 == X15 && 
        b.X16 == X16 && 
        b.X17 == X17 && 
        b.X18 == X18 && 
        b.X19 == X19 &&
        b.X20 == X20;
    public override bool Equals(object? obj) => obj is Vector3D v && Equals(v);
    public override int GetHashCode() => HashCode.Combine(X1, X2, X3);

    public void Deconstruct(out double x1, out double x2, 
                            out double x3, out double x4,
                            out double x5, out double x6,
                            out double x7, out double x8,
                            out double x9, out double x10,
                            out double x11, out double x12,
                            out double x13, out double x14,
                            out double x15, out double x16,
                            out double x17, out double x18,
                            out double x19, out double x20
                            )
        => (x1, x2, x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15,x16,x17,x18,x19,x20) = (X1, X2, X3,X4,X5,X6,X7,X8,X9,X10,X11,X12,X13,X14,X15,X16,X17,X18,X19,X20);
}

public readonly struct Vector3D(double x, double y, double z) : IVectorBase<Vector3D>
{
    public static int Dimensions => 3;
    public static Vector3D Zero { get; } = new(0, 0, 0);
    public static Vector3D XAxis { get; } = new(1, 0, 0);
    public static Vector3D YAxis { get; } = new(0, 1, 0);
    public static Vector3D ZAxis { get; } = new(0, 0, 1);
    public static Vector3D[] Axes { get; } = [XAxis, YAxis, ZAxis];

    public double X { get; } = x;
    public double Y { get; } = y;
    public double Z { get; } = z;


    public double Norm => Math.Sqrt(NormSqr);
    public double NormSqr => X * X + Y * Y + Z * Z;
    public double MaxNorm => Math.Max(Math.Abs(X), Math.Max(Math.Abs(Y), Math.Abs(Z)));
    public Vector3D Round(int digits) => new(Math.Round(X, digits), Math.Round(Y, digits), Math.Round(Z, digits));

    public Vector1D As1D() => X;
    public Vector2D As2D() => new(X, Y);
    public Vector3D As3D() => this;

    public double this[int i] => i switch
    {
        0 => X,
        1 => Y,
        2 => Z,
        _ => throw new IndexOutOfRangeException($"Index i = {i}, out of range 0..={Dimensions - 1}")
    };

    public Vector3D WithComponent(int i, double value) => i switch
    {
        0 => new(value, Y, Z),
        1 => new(X, value, Z),
        2 => new(X, Y, value),
        _ => throw new IndexOutOfRangeException($"Index i = {i}, out of range 0..={Dimensions - 1}")
    };

    public Vector3D Cross(Vector3D other) => new(
        Y * other.Z - Z * other.Y,
        -X * other.Z + Z * other.X,
        X * other.Y - Y * other.X
    );

    public bool Equals(Vector3D b) => b.X == X && b.Y == Y && b.Z == Z;
    public override bool Equals(object? obj) => obj is Vector3D v && Equals(v);
    public override int GetHashCode() => HashCode.Combine(X, Y, Z);

    public void Deconstruct(out double x, out double y, out double z)
        => (x, y, z) = (X, Y, Z);

    #region Constructors
    public Vector3D(Vector2D vec, double z) : this(vec.X, vec.Y, z) { }
    public Vector3D(double x, Vector2D vec) : this(x, vec.X, vec.Y) { }
    public static Vector3D FromSpan(ReadOnlySpan<double> span)
    {
        Debug.Assert(span.Length == Dimensions);
        return new(span[0], span[1], span[2]);
    }
    #endregion

    #region Parsing
    public override string ToString() => $"Vec({X}, {Y}, {Z})";

    public static bool TryParse(string line, out Vector3D res)
    {
        double x, y, z;
        var words = line.Split([' ', '\t', ',', '(', ')', '<', '>'], StringSplitOptions.RemoveEmptyEntries);
        if (words[0] == "Vec")
        {
            if (words.Length != 4 || !double.TryParse(words[1], out x) || !double.TryParse(words[2], out y)
                || !double.TryParse(words[3], out z))
            {
                res = Zero;
                return false;
            }
            res = new Vector3D(x, y, z);
            return true;
        }
        if (words.Length != 3 || !double.TryParse(words[0], out x) || !double.TryParse(words[1], out y)
            || !double.TryParse(words[2], out z))
        {
            res = Zero;
            return false;
        }

        res = new Vector3D(x, y, z);
        return true;
    }

    public static Vector3D Parse(string line)
    {
        if (!TryParse(line, out var res))
            throw new FormatException($"Can't parse {nameof(Vector3D)} from {line}");
        return res;
    }
    #endregion

    #region Static operators
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D operator -(Vector3D a) => new(-a.X, -a.Y, -a.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D operator +(Vector3D a) => a;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double operator *(Vector3D a, Vector3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D operator *(double a, Vector3D b) => new(a * b.X, a * b.Y, a * b.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D operator *(Vector3D b, double a) => new(a * b.X, a * b.Y, a * b.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D operator /(Vector3D a, double v) => new(a.X / v, a.Y / v, a.Z / v);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D operator +(Vector3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D operator -(Vector3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(Vector3D a, Vector3D b) => a.X == b.X && a.Y == b.Y && a.Z == b.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(Vector3D a, Vector3D b) => a.X != b.X || a.Y != b.Y || a.Z != b.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator >(Vector3D a, Vector3D b) => a.X > b.X && a.Y > b.Y && a.Z > b.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator >=(Vector3D a, Vector3D b) => a.X >= b.X && a.Y >= b.Y && a.Z >= b.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator <(Vector3D a, Vector3D b) => b > a;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator <=(Vector3D a, Vector3D b) => b >= a;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D Cross(Vector3D v1, Vector3D v2) =>
        new(v1.Y * v2.Z - v2.Y * v1.Z, v1.Z * v2.X - v1.X * v2.Z, v1.X * v2.Y - v1.Y * v2.X);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double Mixed(Vector3D v1, Vector3D v2, Vector3D v3) =>
        (v1.Y * v2.Z - v2.Y * v1.Z) * v3.X + (v1.Z * v2.X - v1.X * v2.Z) * v3.Y + (v1.X * v2.Y - v1.Y * v2.X) * v3.Z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D Min(Vector3D a, Vector3D b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3D Max(Vector3D a, Vector3D b) =>
        new(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z));
    #endregion
}
