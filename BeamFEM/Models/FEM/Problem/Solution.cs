using BeamFEM.Models.Core.CoordinateSystem;
using BeamFEM.Models.Core.Matrix;
using BeamFEM.Models.FEM.Elements;
using BeamFEM.Models.FEM.Mesh;
using Silk.NET.OpenGL;
using System;
using System.Collections.Generic;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Xml.Linq;
using Telma;
using Telma.Extensions;

namespace BeamFEM.Models.FEM.Problem;

public sealed class StationarySolution<TSpace, TBoundary, TOps>(
    IMeshWithBoundaries<TSpace, TBoundary> mesh,
    double[] coefficients
)
    where TSpace : IVectorBase<TSpace>
    where TBoundary : IVectorBase<TBoundary>
    where TOps : IMatrixOperations<TSpace, TSpace, TOps>
{
    public IMeshWithBoundaries<TSpace, TBoundary> Mesh { get; } = mesh;
    private readonly double[] _coefficients = coefficients;
    public ReadOnlySpan<double> Coefficients => _coefficients;

    private SearchTree<TSpace>? _searchTree = null;

    public Vector2D TensorEvalute(TSpace point, CoordinateSpace coordSpace = CoordinateSpace.Mesh) 
    {
        point = coordSpace switch
        {
            CoordinateSpace.Physical => Mesh.CoordinateSystem.Transform(point),
            CoordinateSpace.Mesh => point,
            _ => throw new NotSupportedException()
        };
        _searchTree ??= SearchTree<TSpace>.BuildFor(Mesh);
        var element = _searchTree.FindElementAt(point) ??
            throw new ArgumentException("Failed to find element at the point", nameof(point));
        return element.TensorEvaluate(_coefficients,point);
    }

    public double Evaluate(TSpace point, CoordinateSpace coordSpace = CoordinateSpace.Mesh)
    {
        point = coordSpace switch
        {
            CoordinateSpace.Physical => Mesh.CoordinateSystem.Transform(point),
            CoordinateSpace.Mesh => point,
            _ => throw new NotSupportedException()
        };
        _searchTree ??= SearchTree<TSpace>.BuildFor(Mesh);
        var element = _searchTree.FindElementAt(point) ??
            throw new ArgumentException("Failed to find element at the point", nameof(point));
        return element.Evaluate(_coefficients, point);
    }


    public List<(double[] sigmaX, double[] sigmaY, double[] tauXY)> Stress(Func<TSpace, double> thinkness, Func<TSpace, double> E, Func<TSpace, double> poisson) 
    {

        List<List<double>> SIGMA = new(3);

        int ii = 0;
        int qu = 0;

        foreach (var element in Mesh.FiniteElements) 
        {
            List<double> displacement = new (element.DOF.Count);

            for (int i = 0; i < 3; ++i)
            {
                int dofU = element.DOF.Dof[2 * i];
                int dofV = element.DOF.Dof[2 * i + 1];
                displacement.Add(coefficients[dofU]);
                displacement.Add(coefficients[dofV]);
            }
            for (int e = 0; e < 3; ++e)
            {
                int quadBasisIdx = 3 + e;
                int cubicBasisIdx = 6 + e;
                int edgeStartPos = 6 + 4 * e;

                displacement.Add(coefficients[element.DOF.Dof[edgeStartPos + 0]]);
                displacement.Add(coefficients[element.DOF.Dof[edgeStartPos + 1]]);

                displacement.Add(coefficients[element.DOF.Dof[edgeStartPos + 2]]);
                displacement.Add(coefficients[element.DOF.Dof[edgeStartPos + 3]]);
            }
            {
                int centerStartPos = 18;

                displacement.Add(coefficients[element.DOF.Dof[centerStartPos + 0]]);
                displacement.Add(coefficients[element.DOF.Dof[centerStartPos + 1]]);
            }

            int n = element.DOF.Count;

            var matrixD = new TensorMatrix(3, 3);

            var masterCs = element.MasterElementCoordinateSystem;
            var meshCs = element.Mesh.CoordinateSystem;

            var masterInvJ = masterCs.InverseJacoby();
            var meshInvJ = meshCs.InverseJacoby();

            foreach (var q in element.Quadratures) 
            {
                var ep = q.Point;
                var mp = masterCs.InverseTransform(ep);
                var invJ = masterInvJ.MulAt<TSpace, TSpace, TSpace, TOps>(ep, meshInvJ, mp);

                var jac1 = masterCs.Jacobian(ep);
                var jac2 = meshCs.Jacobian(mp);

                var jacobian = Math.Abs(jac1 * jac2);
                //var jacobian = Math.Abs(masterCs.Jacobian(ep));

                var matrixB = new TensorMatrix(3, n);
                double _E = E(ep) / (1 - poisson(ep) * poisson(ep));
                matrixD[0, 0] = 1;
                matrixD[0, 1] = poisson(ep);
                matrixD[1, 0] = matrixD[0, 1];
                matrixD[1, 1] = matrixD[0, 0];
                matrixD[2, 2] = 0;
                matrixD *= _E;
                matrixD[2, 2] = E(ep) / (2 * (1 + poisson(ep)));

                for (int i = 0; i < 3; ++i)
                {

                    if (element.Basis[i].Derivatives(ep) * invJ is Vector2D deriv)
                    {
                        int dofU = 2 * i;
                        int dofV = 2 * i + 1;

                        matrixB[0, dofU] = deriv.X;
                        matrixB[1, dofV] = deriv.Y;
                        matrixB[2, dofU] = deriv.Y;
                        matrixB[2, dofV] = deriv.X;
                    }


                }
                for (int e = 0; e < 3; ++e)
                {
                    int quadBasisIdx = 3 + e;
                    int cubicBasisIdx = 6 + e;
                    int edgeStartPos = 6 + 4 * e;


                    if (element.Basis[quadBasisIdx].Derivatives(ep) * invJ is Vector2D derivQuad)
                    {
                        matrixB[0, edgeStartPos + 0] = derivQuad.X;
                        matrixB[1, edgeStartPos + 1] = derivQuad.Y;
                        matrixB[2, edgeStartPos + 0] = derivQuad.Y;
                        matrixB[2, edgeStartPos + 1] = derivQuad.X;
                    }
                    if (element.Basis[cubicBasisIdx].Derivatives(ep) * invJ is Vector2D derivCubic)
                    {
                        matrixB[0, edgeStartPos + 2] = derivCubic.X;
                        matrixB[1, edgeStartPos + 3] = derivCubic.Y;
                        matrixB[2, edgeStartPos + 2] = derivCubic.Y;
                        matrixB[2, edgeStartPos + 3] = derivCubic.X;
                    }

                }

                {
                    int centerStartPos = 18;

                    if (element.Basis[9].Derivatives(ep) * invJ is Vector2D derivCenter)
                    {
                        matrixB[0, centerStartPos + 0] = derivCenter.X;
                        matrixB[1, centerStartPos + 1] = derivCenter.Y;
                        matrixB[2, centerStartPos + 0] = derivCenter.Y;
                        matrixB[2, centerStartPos + 1] = derivCenter.X;
                    }
                }

                var Bu = matrixB * displacement.ToArray();
                var Strain = matrixD * Bu.ToArray();

                SIGMA[0][ii + n*qu] = Strain[0];
                SIGMA[1][ii + n * qu] = Strain[2];
                SIGMA[2][ii + n * qu] = Strain[1];

                qu++;
            }
            ii++;

        }

        return new();
    }

    /// <summary>
    /// Numerically calculates L2 norm difference with <paramref name="analyticalSolution"/>
    /// </summary>
    /// <param name="analyticalSolution">Function defined in mesh-space coordinates</param>
    public double Difference(Func<TSpace, double> analyticalSolution)
    {
        double totalDifference = 0;
        foreach (var element in Mesh.FiniteElements)
        {
            var masterCs = element.MasterElementCoordinateSystem;

            double elementDifference = 0;
            foreach (var q in element.Quadratures)
            {
                var mp = masterCs.InverseTransform(q.Point); // mesh-space point
                var analyticalValue = analyticalSolution(mp);
                var femValue = element.EvaluateAtElementSpace(_coefficients, q.Point);
                var difference = analyticalValue - femValue;
                elementDifference += q.Weight * difference * difference * Math.Abs(masterCs.Jacobian(q.Point));
            }
            totalDifference += elementDifference;
        }
        return totalDifference;
    }

    public double DifferenceTensor(Func<TSpace, Vector2D> analyticSolution) 
    {
        double totalDifference = 0;
        foreach (var element in Mesh.FiniteElements)
        {
            var masterCs = element.MasterElementCoordinateSystem;

            double elementDifference = 0;
            foreach (var q in element.Quadratures)
            {
                var mp = masterCs.InverseTransform(q.Point); // mesh-space point
                var analyticalValue = analyticSolution(mp);
                var femValue = element.EvaluateAtElementTensorSpace(_coefficients, q.Point);
                var difference = analyticalValue - femValue;
                double squareError = difference*difference;
                elementDifference += q.Weight * squareError * Math.Abs(masterCs.Jacobian(q.Point));
            }
            totalDifference += elementDifference;
        }
        return Math.Sqrt(totalDifference);
    } 
}

