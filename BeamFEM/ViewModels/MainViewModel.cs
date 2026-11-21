using BeamFEM.Models.Core.Matrix;
using BeamFEM.Models.Core.Solver;
using BeamFEM.Models.FEM.Integrator;
using BeamFEM.Models.FEM.Mesh;
using BeamFEM.Models.FEM.Problem;
using BeamFEM.Topology;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Telma;

namespace BeamFEM.ViewModels;

public partial class MainViewModel : ReactiveObject
{
    private List<Vector2D> _point;
    private List<Vector2D> _resultPoint;
    private List<Vector3D> _index;
    private List<Vector3D> _boundary;
    private Mesh2D _mesh = new Mesh2D();
    private Vector2D _u;
    private Vector2D _source;

    private static readonly string Path1 = "C:\\Code\\VS\\FEMBEAM\\BeamFEM\\Topology";
    private static readonly string Path2 = "C:\\Users\\Lossky\\Documents\\GitHub\\FEMCOMPLEX\\FEMBEAM\\BeamFEM\\Topology";


    [Reactive]
    private double _thinkness = 1;
    [Reactive]
    private TopologyStructer _topologyStructer = 
        TopologyAssistant.ReadJSON(Path1 + "\\topology.json");
    [Reactive]
    private string _rightPart;
    [Reactive]
    private string _dirichlet;

    public void PrintJSON() => 
        TopologyAssistant.WriteJSON(Path1 + "\\test.json", 
                                    _topologyStructer);

    public void ViewGenerateGrid()
    {
        (_point, _index, _boundary) = Models.FEM.Mesh.SystemInput.GenerateGrid(_topologyStructer);
    }

    public async Task ViewGenerateRightPart()
    {
        string code = "(double x, double y) => {return Telma.Vector2D(x,y); }";

        var RightPart = await CSharpScript.EvaluateAsync<Func<double, double, Vector2D>>(code);

        var res = RightPart(1,2);
    }
    public async Task ViewGenerateDirichlet()
    {
        string code = "(double x, double y) => {return new Vector2D(x,y); }";

        var RightPart = await CSharpScript.EvaluateAsync<Func<double, double, Vector2D>>(code);

        _u = RightPart(1,2);
    }

    public void ViewGenerateMesh()
    {
        foreach (var point in _point)
            _mesh.AddVertex(point);
        foreach (var index in _index)
            _mesh.AddElement(
                Models.FEM.Elements.FiniteElements.Triangle.HierarchicalTensorCubic,
                [(int)index.X, (int)index.Y, (int)index.Z],
                0
                );
        foreach (var boundary in _boundary)
            _mesh.AddBoundary(
                Models.FEM.Elements.FiniteElements.Segment.HierarchicalTensorCubic,
                [(int)boundary.X, (int)boundary.Y],
                (int)boundary.Z
                );
    }
    public void ViewInizializeProblem()
    {
        ViewGenerateGrid();
        ViewGenerateMesh();
    }

    public void ViewStartCalculate()
    {
        double _e = _topologyStructer.E / (1 - _topologyStructer.poisson * _topologyStructer.poisson);

        Vector2D u(Vector2D p) => _u;

        var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _topologyStructer.E,
                            Poisson: _topologyStructer.poisson,
                            Source: p => _source
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 0),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0,UBeta: (p,_) => 0),
                        ],
                        _mesh
            );

        var solver = new TensorEllipticSolver(
                PardisoMatrix.Factory,
                NumericIntegratorTensor2D.Instance,
                new PardisoSolver()
                );
        var solution = solver.Solve(problem, new ISolver.Params(1e-13, 10000));
        _resultPoint = new(_point.Count);
        for (int i = 0; i < _mesh.VertexCount; i++)
        {
            var point = _mesh[i];
            var analitic = u(point);
            _resultPoint.Add(solution.TensorEvalute(point));
        }
    }
}