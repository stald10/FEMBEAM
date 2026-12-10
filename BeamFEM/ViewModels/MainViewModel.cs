using BeamFEM.Models.Core.Matrix;
using BeamFEM.Models.Core.Solver;
using BeamFEM.Models.FEM.Integrator;
using BeamFEM.Models.FEM.Mesh;
using BeamFEM.Models.FEM.Problem;
using BeamFEM.Topology;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Telma;
using BeamFEM.Views;
using static Microsoft.IO.RecyclableMemoryStreamManager;
using Telma.Extensions;

namespace BeamFEM.ViewModels;

public partial class MainViewModel : ReactiveObject
{
    private List<Vector2D> _point;
    private List<Vector2D> _resultPoint;
    private List<Vector3D> _index;
    private List<Vector3D> _boundary;
    private Mesh2D _mesh = new Mesh2D();
    private Func<Vector2D, Vector2D> _u;
    private Func<Vector2D, Vector2D> _source;

    public List<Vector3D> Index => _index;
    public List<Vector2D> Point => _point;

    private static readonly string Path2 = "C:\\Code\\VS\\FEMBEAM\\BeamFEM\\Topology";
    private static readonly string Path1 = "C:\\Users\\Lossky\\Documents\\GitHub\\FEMCOMPLEX\\FEMBEAM\\BeamFEM\\Topology";


    [Reactive]
    private double _thinkness = 1;
    [Reactive]
    private TopologyStructer _topologyStructer = 
        TopologyAssistant.ReadJSON(Path2 + "\\topology.json");
    [Reactive]
    private string _rightPart;
    [Reactive]
    private string _dirichlet;

    public void PrintJSON() => 
        TopologyAssistant.WriteJSON(Path2 + "\\test.json", 
                                    _topologyStructer);

    [Reactive]
    private MeshRenderData? _meshData;

    public void ViewGenerateGrid()
    {
        (_point, _index, _boundary) = Models.FEM.Mesh.SystemInput.GenerateGrid(_topologyStructer);
    }

    public async Task ViewGenerateRightPart()
    {
        string code = $"p => new Vector2D({_rightPart})";

        var options = ScriptOptions.Default
            .AddReferences(typeof(Vector2D).Assembly).AddImports("System", "System.Math", typeof(Telma.Vector2D).Namespace!);
        _source = await CSharpScript.EvaluateAsync<Func<Vector2D, Vector2D>>(code, options);
    }
    public async Task ViewGenerateDirichlet()
    {

        string code = $@"
               Vector2D u(Vector2D p) => new Vector2D({_dirichlet});
               return (Func<Vector2D, Vector2D>)u;
        ";

        var options = ScriptOptions.Default
            .AddReferences(typeof(Vector2D).Assembly).AddImports("System", "System.Math", typeof(Telma.Vector2D).Namespace!); ;

        _u = await CSharpScript.EvaluateAsync<Func<Vector2D, Vector2D>>(code, options);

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
        _mesh = new Mesh2D();
        _resultPoint = null!;


        ViewGenerateGrid();
        ViewGenerateMesh();


        MeshData = new MeshRenderData(_point, null, _index, null, null);
    }

    public async Task ViewStartCalculate()
    {
        if (_point == null || _mesh.VertexCount == 0)
        {
            ViewInizializeProblem();
        }

        await ViewGenerateRightPart();
        await ViewGenerateDirichlet();

        double _e = _topologyStructer.E / (1 - _topologyStructer.poisson * _topologyStructer.poisson);

        Vector2D u(Vector2D p) => _u(p);

        var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _ => _topologyStructer.E,
                            Poisson: _ => _topologyStructer.poisson,
                            Source: p => _source(p)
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
        _resultPoint = new(_point!.Count);
        List<double> displacements = new List<double>(_mesh.VertexCount);
        for (int i = 0; i < _mesh.VertexCount; i++)
        {
            var point = _mesh[i];
            Vector2D displacement = solution.TensorEvalute(point);
            _resultPoint.Add(displacement + Point[i]);
            displacements.Add(displacement.Norm);
        }
        MeshData = new MeshRenderData(_point, _resultPoint, _index, displacements, StressProjector.Project(solution.Sigma[2], _index, _mesh.VertexCount));
    }
}