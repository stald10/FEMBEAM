using System;
using System.Collections.Generic;
using System.Text;
using Telma;

namespace BeamFEM.Models.FEM.Basis;

public static partial class TriangleBasis 
{

    public static class Hierarchical 
    {
        // 2D

        // Linear:

        /// <summary>L1(ξ, η) = ξ</summary>
        public static readonly IBasisFunction2D L1 = new TriangleL1();
        /// <summary>L2(ξ, η) = η</summary>
        public static readonly IBasisFunction2D L2 = new TriangleL2();
        /// <summary>L3(ξ, η) = 1 - ξ - η</summary>
        public static readonly IBasisFunction2D L3 = new TriangleL3();

        // Quadratic:

        /// <summary>L1L2(ξ, η) = ξ * η</summary>
        public static readonly IBasisFunction2D L1L2 = new TriangleL1L2();
        /// <summary>L2L3(ξ, η) = η * (1 - ξ - η)</summary>
        public static readonly IBasisFunction2D L2L3 = new TriangleL2L3();
        /// <summary>L3L1(ξ, η) = ξ * (1 - ξ - η)</summary>
        public static readonly IBasisFunction2D L3L1 = new TriangleL3L1();

        // Cubic:

        /// <summary>L1L3L1SubL3(ξ, η) = ξ * η * (ξ - η)</summary>
        public static readonly IBasisFunction2D L1L2L1SubL2 = new TriangleL1L2L1SubL2();
        /// <summary>L1L3L1SubL3(ξ, η) = (1 - ξ - η) * ξ * (2ξ + η - 1)</summary>
        public static readonly IBasisFunction2D L3L1L3SubL1 = new TriangleL1L3L3SubL1();
        /// <summary>L1L3L1SubL3(ξ, η) = η * (1 - ξ - η) * (ξ + 2η - 1)</summary>
        public static readonly IBasisFunction2D L2L3L2SubL3 = new TriangleL2L3L2SubL3();
        /// <summary>L1L2L3(ξ, η) = ξ * η * (1 - ξ - η)</summary>
        public static readonly IBasisFunction2D L1L2L3 = new TriangleL1L2L3();

        //3D

        // Linear:
        /// <summary>L1(ξ, η, μ) = ξ </summary>
        public static readonly IBasisFunction3D L1_3D = new Triangle3DL1();
        /// <summary>L1(ξ, η, μ) = η </summary>
        public static readonly IBasisFunction3D L2_3D = new Triangle3DL2();
        /// <summary>L1(ξ, η, μ) = μ </summary>
        public static readonly IBasisFunction3D L3_3D = new Triangle3DL3();
        /// <summary>L1(ξ, η, μ) = 1 - ξ - η - μ </summary>
        public static readonly IBasisFunction3D L4_3D = new Triangle3DL4();

    }

    private readonly struct Triangle3DL1 : IBasisFunction3D
    {
        public Vector3D Derivatives(Vector3D point) => Vector3D.XAxis; // [d/dξ, d/dη, d/dμ]

        public double Value(Vector3D point) => point.X; // ξ
    }

    private readonly struct Triangle3DL2 : IBasisFunction3D
    {
        public Vector3D Derivatives(Vector3D point) => Vector3D.YAxis;  // [d/dξ, d/dη, d/dμ]

        public double Value(Vector3D point) => point.Y; //η
    }

    private readonly struct Triangle3DL3 : IBasisFunction3D
    {
        public Vector3D Derivatives(Vector3D point) => Vector3D.ZAxis;  // [d/dξ, d/dη, d/dμ]

        public double Value(Vector3D point) => point.Z; //μ
    }

    private readonly struct Triangle3DL4 : IBasisFunction3D
    {
        public Vector3D Derivatives(Vector3D point) => new(-1, -1, -1); // [d/dξ, d/dη, d/dμ]

        public double Value(Vector3D point) => 1 - point.X - point.Y - point.Z; // 1 - ξ - η - μ
    }


    private readonly struct TriangleL1 : IBasisFunction2D
    {
        public double Value(Vector2D localCoords) => localCoords.X; // ξ
        public Vector2D Derivatives(Vector2D localCoords) => Vector2D.XAxis; // [d/dξ, d/dη]
    }

    private readonly struct TriangleL2 : IBasisFunction2D
    {
        public double Value(Vector2D localCoords) => localCoords.Y; // η
        public Vector2D Derivatives(Vector2D localCoords) => Vector2D.YAxis; // [d/dξ, d/dη]
    }

    private readonly struct TriangleL3 : IBasisFunction2D
    {
        public double Value(Vector2D localCoords) => 1 - localCoords.X - localCoords.Y; // (1 - ξ - η)
        public Vector2D Derivatives(Vector2D localCoords) => new(-1.0, -1.0); // [d/dξ, d/dη]
    }

    private readonly struct TriangleL1L2 : IBasisFunction2D
    {
        public double Value(Vector2D localCoords) => localCoords.X * localCoords.Y; // ξ * η
        public Vector2D Derivatives(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return new(eta, xi); // [d/dξ, d/dη]
        }
    }

    private readonly struct TriangleL2L3 : IBasisFunction2D
    {
        public double Value(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return eta * (1 - xi - eta);
        }

        public Vector2D Derivatives(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return new(-eta, 1 - xi - 2 * eta); // [d/dξ, d/dη]
        }
    }

    private readonly struct TriangleL3L1 : IBasisFunction2D
    {
        public double Value(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return xi * (1 - xi - eta);
        }

        public Vector2D Derivatives(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return new(1 - 2 * xi - eta, -xi); // [d/dξ, d/dη]
        }
    }

    private readonly struct TriangleL1L2L3 : IBasisFunction2D
    {
        public double Value(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return xi * eta * (1 - xi - eta);
        }

        public Vector2D Derivatives(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return new(eta * (1 - 2 * xi - eta), xi * (1 - xi - 2 * eta)); // [d/dξ, d/dη]
        }
    }
    /// <summary>L1L3L1SubL3(ξ, η) = ξ * η * (ξ - η)</summary>
    private struct TriangleL1L2L1SubL2() : IBasisFunction2D
    {
        public readonly double Value(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return xi * eta * (-eta + xi);
        }

        public readonly Vector2D Derivatives(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return new(
                (2 * xi * eta
                - eta * eta), // d/dξ
                (xi * xi
                - 2 * xi * eta)// d/dη
            );
        }
    }
    /// <summary>L1L3L1SubL3(ξ, η) = (1 - ξ - η) * ξ * (2ξ + η - 1)</summary>
    private struct TriangleL1L3L3SubL1() : IBasisFunction2D
    {
        public readonly double Value(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return xi * (1 - xi - eta) * (1 - xi - eta - xi)
                /*xi * (1 - xi - eta) * (2 * xi + eta - 1)*/
                /*xi * (1 - xi - eta) * (1 - 2 * xi - eta)*/;
        }

        public readonly Vector2D Derivatives(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return new(
                (1
                - 6 * xi
                - 2 * eta
                + 6 * xi * xi
                + 6 * xi * eta
                + eta * eta),
                (-2 * xi
                + 3 * xi * xi
                + 2 * xi * eta)
            /*6 * (1 - xi - eta) * xi + (1 - eta) * (eta - 1),*/ // d/dξ
            /*xi * (2 - 2 * eta - 3 * xi)                     */ // d/dη
                                                                 //1
                                                                 //- 6 * xi
                                                                 //- 2 * eta
                                                                 //+ 6 * xi * xi
                                                                 //+ 6 * xi * eta
                                                                 //+ eta * eta,
                                                                 //-2 * xi
                                                                 //+ 3 * xi * xi
                                                                 //+ 2 * xi * eta
            );
        }
    }
    /// <summary>L1L3L1SubL3(ξ, η) = η * (1 - ξ - η) * (ξ + 2η - 1)</summary>
    private struct TriangleL2L3L2SubL3() : IBasisFunction2D
    {
        public readonly double Value(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return eta * (1 - xi - eta) * (xi + 2 * eta - 1)
                /*-eta * (1 - xi - eta) * (1 - xi - 2 * eta)*/;
        }

        public readonly Vector2D Derivatives(Vector2D localCoords)
        {
            (var xi, var eta) = localCoords;
            return new(
            //-(-2 * eta
            //+ 2 * xi * eta
            //+ 3 * eta * eta),
            //-(1
            //- 2 * xi
            //- 6 * eta
            //+ xi * xi
            //+ 6 * xi * eta
            //+ 6 * eta * eta)
            (eta * (2 - 2 * xi - 3 * eta)), // d/dξ
            (6 * (1 - xi - eta) * eta + (1 - xi) * (xi - 1)) // d/dη
                                                             //-xi*xi + xi*(2-6*eta) - 6 *eta*eta + 6*eta - 1
            );
        }
    }

}


