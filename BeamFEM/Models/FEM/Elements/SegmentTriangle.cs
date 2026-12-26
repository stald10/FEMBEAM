using BeamFEM.Models.Core.IBasis;
using BeamFEM.Models.FEM.Basis;
using BeamFEM.Models.FEM.Mesh;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Telma;

namespace BeamFEM.Models.FEM.Elements;

public sealed class HierarchicalLinearTriangleTensorFactory : IBoundaryElementFactory3D
{
    public IBoundaryElement3D CreateBoundary(IMesh3D mesh, int[] vertices, int boundaryIndex)
    {
        var basis = DefaultBasis();
        return new BoundaryElement3D(
            Geometry: new SegmentTriangleGeometry<Vector3D>(vertices) { Mesh = mesh},
            DOF: new Dof(basis),
            BasisSet: basis,
            BoundaryIndex: boundaryIndex
            );
    }

    public static IBasisSet2D DefaultBasis() => new BasisSet2D(
        Quadratures.TriangleOrder18,
        TriangleBasis.Hierarchical.L3,
        TriangleBasis.Hierarchical.L1,
        TriangleBasis.Hierarchical.L2
    );

    public sealed class Dof(IBasisSet2D basis) : DofManager(dofCount: 9) 
    {
        private readonly IBasisSet2D _basis = basis;
        public override int NumberOfDofOnVertex => 3;
        public override int NumberOfDofOnEdge => 0;
        public override int NumberOfDofOnElement => 0;

        public override void SetEdgeDof(int localEdgeIndex, bool isOrientationFlipped, int n, int dofIndex) =>
            throw new NotSupportedException();

        public override void SetElementDof(int n, int dofIndex) =>
            throw new NotSupportedException();

        public override void SetVertexDof(int localVertexIndex, int n, int dofIndex)
        {
            AssertIsValidVertexDofNumber(n);
            Debug.Assert(0 <= localVertexIndex && localVertexIndex < 3);
            _dof[3*localVertexIndex+n] = dofIndex;
        }
    }
}

public sealed class HierarchicalCubicSegmentTensorFactory : IBoundaryElementFactory2D
{
    public IBoundaryElement2D CreateBoundary(IMesh2D mesh, int[] vertices, int boundaryIndex)
    {
        var basis = DefaultBasis();
        return new BoundaryElement2D(
            Geometry: new SegmentGeometry<Vector2D>(vertices) { Mesh = mesh },
            DOF: new Dof(basis),
            BasisSet: basis,
            BoundaryIndex: boundaryIndex
        );
    }

    public static IBasisSet1D DefaultBasis() => new BasisSet1D(
        Quadratures.SegmentGaussOrder9,
        SegmentBasis.N0,
        SegmentBasis.N1,
        SegmentBasis.N0N1,
        new OrientedBasisFunction1D(SegmentBasis.N0N1N0SubN1)
    );

    public sealed class Dof(IBasisSet1D basis) : DofManager(dofCount: 8)
    {
        private readonly IBasisSet1D _basis = basis;
        public override int NumberOfDofOnVertex => 2;
        public override int NumberOfDofOnEdge => 4;
        public override int NumberOfDofOnElement => 0;

        //неправильные set dof
        public override void SetVertexDof(int localVertexIndex, int n, int dofIndex)
        {
            AssertIsValidVertexDofNumber(n);
            Debug.Assert(0 <= localVertexIndex && localVertexIndex < 2);
            _dof[2 * localVertexIndex + n] = dofIndex;
        }

        public override void SetEdgeDof(int localEdgeIndex, bool isOrientationFlipped, int n, int dofIndex)
        {
            AssertIsValidEdgeDofNumber(n);
            Debug.Assert(localEdgeIndex == 0);
            int StartIndexSegment = 4 + n;
            _dof[StartIndexSegment] = dofIndex;
            if (n == 2 || n == 3)
            {
                ((OrientedBasisFunction1D)_basis.Basis[3]).IsOrientationFlipped = isOrientationFlipped;
            }
        }

        public override void SetElementDof(int n, int dofIndex)
            => throw new NotSupportedException();
    }
}

public sealed class HierarchicalCubicSegmentFactory : IBoundaryElementFactory2D
{
    public IBoundaryElement2D CreateBoundary(IMesh2D mesh, int[] vertices, int boundaryIndex)
    {
        var basis = DefaultBasis();
        return new BoundaryElement2D(
            Geometry: new SegmentGeometry<Vector2D>(vertices) { Mesh = mesh },
            DOF: new Dof(basis),
            BasisSet: basis,
            BoundaryIndex: boundaryIndex
        );
    }

    public static IBasisSet1D DefaultBasis() => new BasisSet1D(
        Quadratures.SegmentGaussOrder9,
        SegmentBasis.N0,
        SegmentBasis.N1,
        SegmentBasis.N0N1,
        new OrientedBasisFunction1D(SegmentBasis.N0N1N0SubN1)
    );

    public sealed class Dof(IBasisSet1D basis) : DofManager(dofCount: 4)
    {
        private readonly IBasisSet1D _basis = basis;
        public override int NumberOfDofOnVertex => 1;
        public override int NumberOfDofOnEdge => 2;
        public override int NumberOfDofOnElement => 0;

        public override void SetVertexDof(int localVertexIndex, int n, int dofIndex)
        {
            AssertIsValidVertexDofNumber(n);
            Debug.Assert(0 <= localVertexIndex && localVertexIndex < 2);
            _dof[localVertexIndex] = dofIndex;
        }

        public override void SetEdgeDof(int localEdgeIndex, bool isOrientationFlipped, int n, int dofIndex)
        {
            AssertIsValidEdgeDofNumber(n);
            Debug.Assert(localEdgeIndex == 0);
            int basisIndex = 2 + n;
            _dof[basisIndex] = dofIndex;
            if (n == 1)
                ((OrientedBasisFunction1D)_basis.Basis[basisIndex]).IsOrientationFlipped = isOrientationFlipped;
        }

        public override void SetElementDof(int n, int dofIndex)
            => throw new NotSupportedException();
    }
}