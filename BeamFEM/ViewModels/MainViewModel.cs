using BeamFEM.Models.Core.Matrix;
using BeamFEM.Models.Core.Solver;
using BeamFEM.Models.FEM.Integrator;
using BeamFEM.Models.FEM.Mesh;
using BeamFEM.Models.FEM.Problem;
using BeamFEM.Topology;
using BeamFEM.Views;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Telma;
using Telma.Extensions;
using TriangleNet;
using TriangleNet.Geometry;
using TriangleNet.Meshing;
using TriangleNet.Meshing.Iterators;
using static Microsoft.IO.RecyclableMemoryStreamManager;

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
    private List<int> _triangleRegions = [];

    public ObservableCollection<BoundaryConditionItem> BoundaryConditionItems { get; } =
        new(BoundaryAssistant.ReadJSON(Path2 + "\\boundaries.json").Items);
    public List<Vector3D> Index => _index;
    public List<Vector2D> Point => _point;

    private static readonly string Path2 = "C:\\Code\\VS\\FEMBEAM\\BeamFEM\\Topology";
    private static readonly string Path1 = "C:\\Users\\Lossky\\Documents\\GitHub\\FEMCOMPLEX\\FEMBEAM\\BeamFEM\\Topology";

    public void ViewSaveConfigs()
    {
        TopologyAssistant.WriteJSON(Path2 + "\\topology.json", _topologyStructer);
        BoundaryAssistant.WriteJSON(Path2 + "\\boundaries.json", new BoundaryConfig
        {
            Items = BoundaryConditionItems
        });
    }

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

    public MainViewModel()
    {
        LoadAssignmentsFromTopology();
    }

    private void LoadAssignmentsFromTopology()
    {
        RegionAssignments.Clear();
        BoundaryAssignments.Clear();

        var geom = _topologyStructer.Geometry;
        if (geom != null && geom.Regions.Count > 0)
        {
            foreach (var r in geom.Regions)
            {
                RegionAssignments.Add(new RegionAssignment
                {
                    RegionId = r.RegionId,
                    RegionName = r.Name,
                    X = r.X,
                    Y = r.Y,
                    SelectedMaterial = MaterialPresets.FirstOrDefault(m => m.Id == r.MaterialId)
                                       ?? MaterialPresets.FirstOrDefault()
                });
            }
        }
        else
        {
            RegionAssignments.Add(new RegionAssignment
            {
                RegionId = 0,
                RegionName = "Основная область",
                SelectedMaterial = MaterialPresets.FirstOrDefault()
            });
        }

        if (geom != null)
        {
            foreach (var b in geom.BoundaryAssignments)
            {
                BoundaryAssignments.Add(new BoundaryAssignment
                {
                    Id = b.Id,
                    EdgeName = b.EdgeName,
                    SelectedCondition = BoundaryPresets.FirstOrDefault(c => c.Id == b.ConditionId)
                                        ?? BoundaryPresets.FirstOrDefault()
                });
            }
        }

        SelectedRegion = RegionAssignments.FirstOrDefault();
        SelectedEdge = BoundaryAssignments.FirstOrDefault();
    }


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

    private static Task<Func<Vector2D, Vector2D>> CompileVec2Async(string expr)
    {
        var options = ScriptOptions.Default
            .AddReferences(typeof(Vector2D).Assembly)
            .AddImports("System", "System.Math", typeof(Vector2D).Namespace!);
        return CSharpScript.EvaluateAsync<Func<Vector2D, Vector2D>>($"p => new Vector2D({expr})", options);
    }

    private static Task<Func<Vector2D, double>> CompileScalarAsync(string expr)
    {
        var options = ScriptOptions.Default
            .AddReferences(typeof(Vector2D).Assembly)
            .AddImports("System", "System.Math", typeof(Vector2D).Namespace!);
        return CSharpScript.EvaluateAsync<Func<Vector2D, double>>($"p => (double)({expr})", options);
    }

    private async Task<BoundaryCondition2D[]> BuildBoundaryConditionsAsync()
    {
        var result = new BoundaryCondition2D[BoundaryAssignments.Count];
        for (int i = 0; i < BoundaryAssignments.Count; i++)
        {
            var item = BoundaryAssignments[i].SelectedCondition
                ?? throw new InvalidOperationException($"Для ребра {BoundaryAssignments[i].Id} не выбрано условие.");

            switch (item.Type)
            {
                case BoundaryConditionKind.Dirichlet:
                    var u = await CompileVec2Async(item.Expression);
                    result[i] = new BoundaryCondition2D.TensorDirichlet(Value: (p, _) => u(p));
                    break;

                case BoundaryConditionKind.Neumann:
                    var flux = await CompileVec2Async(item.Expression);
                    result[i] = new BoundaryCondition2D.TensorNeumann(Flux: p => flux(p));
                    break;

                case BoundaryConditionKind.Robin:
                    var beta = await CompileScalarAsync(item.Beta);
                    var uBeta = await CompileScalarAsync(item.Expression);
                    result[i] = new BoundaryCondition2D.Robin(
                        Beta: (p, _) => beta(p),
                        UBeta: (p, _) => uBeta(p));
                    break;
            }
        }
        return result;
    }

    public void ViewGenerateMesh()
    {
        var regionToMaterialIdx = RegionAssignments
            .Select((r, idx) => (r.RegionId, idx))
            .ToDictionary(x => x.RegionId, x => x.idx);

        var boundaryToConditionIdx = BoundaryAssignments
            .Select((b, idx) => (b.Id, idx))
            .ToDictionary(x => x.Id, x => x.idx);

        foreach (var point in _point)
            _mesh.AddVertex(point);

        for (int i = 0; i < _index.Count; i++)
        {
            var index = _index[i];
            int regId = i < _triangleRegions.Count ? _triangleRegions[i] : 0;
            int matIdx = regionToMaterialIdx.TryGetValue(regId, out int idx) ? idx : 0;

            _mesh.AddElement(
                Models.FEM.Elements.FiniteElements.Triangle.HierarchicalTensorCubic,
                [(int)index.X, (int)index.Y, (int)index.Z],
                matIdx);
        }

        foreach (var boundary in _boundary)
        {
            int marker = (int)boundary.Z;
            if (!boundaryToConditionIdx.TryGetValue(marker, out int condIndex))
                throw new InvalidOperationException($"Не назначено краевое условие для границы {marker}.");

            _mesh.AddBoundary(
                Models.FEM.Elements.FiniteElements.Segment.HierarchicalTensorCubic,
                [(int)boundary.X, (int)boundary.Y],
                condIndex);
        }
    }

    public ObservableCollection<MaterialItem> MaterialPresets { get; } =
        new(MaterialAssistant.ReadJSON(Path2 + "\\materials.json").Items);

    public ObservableCollection<BoundaryConditionItem> BoundaryPresets { get; } =
        new(BoundaryAssistant.ReadJSON(Path2 + "\\boundaries.json").Items);

    public ObservableCollection<RegionAssignment> RegionAssignments { get; } = [];
    public ObservableCollection<BoundaryAssignment> BoundaryAssignments { get; } = [];

    public BoundaryConditionKind[] BoundaryKinds { get; } =
        Enum.GetValues<BoundaryConditionKind>();

    [Reactive]
    private RegionAssignment? _selectedRegion;

    [Reactive]
    private BoundaryAssignment? _selectedEdge;

    public void ViewInizializeProblem()
    {
        _mesh = new Mesh2D();
        _resultPoint = null!;

        var poly = TrianglePolygonBuilder.Build(_topologyStructer);
        var geom = _topologyStructer.Geometry;

        double fallbackArea = 0.5
            * (_topologyStructer.Lx / Math.Max(1, _topologyStructer.Nx))
            * (_topologyStructer.Ly / Math.Max(1, _topologyStructer.Ny));

        var options = new ConstraintOptions
        {
            ConformingDelaunay = geom?.ConformingDelaunay ?? true
        };
        var quality = new QualityOptions
        {
            MinimumAngle = geom?.MinAngle ?? 25,
            MaximumArea = geom?.MaxArea ?? fallbackArea
        };

        var mesh = (Mesh)poly.Triangulate(options, quality);
        mesh.Renumber();

        _point = new List<Vector2D>(mesh.Vertices.Count);
        foreach (var v in mesh.Vertices)
            _point.Add(new Vector2D(v.X, v.Y));

        _index = new List<Vector3D>(mesh.Triangles.Count);
        _triangleRegions = new List<int>(mesh.Triangles.Count);

        foreach (var tri in mesh.Triangles)
        {
            int i0 = tri.GetVertexID(0);
            int i1 = tri.GetVertexID(1);
            int i2 = tri.GetVertexID(2);

            var p0 = _point[i0];
            var p1 = _point[i1];
            var p2 = _point[i2];

            double cross = (p1.X - p0.X) * (p2.Y - p0.Y) - (p1.Y - p0.Y) * (p2.X - p0.X);
            if (cross < 0)
                (i1, i2) = (i2, i1);

            _index.Add(new Vector3D(i0, i1, i2));
            _triangleRegions.Add(tri.Label);
        }

        _boundary = new List<Vector3D>(mesh.Segments.Count);
        foreach (var seg in mesh.Segments)
        {
            if (seg.Label <= 0) continue;

            _boundary.Add(new Vector3D(seg.P0, seg.P1, seg.Label));
        }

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
        var boundaryConditions = await BuildBoundaryConditionsAsync();

        var materials = RegionAssignments
            .Select(r =>
            {
            var m = r.SelectedMaterial ?? MaterialPresets.FirstOrDefault() ?? new MaterialItem();
            return new TensorEllipticMaterial<Vector2D>(
                Thinkness: _ => m.Thickness,
                E: _ => m.E,
                Poisson: _ => m.Poisson,
                Source: p => _source(p));
            }).ToArray();

        var problem = new TensorEllipticProblem2D(
            Materials: materials,
            BoundaryConditions: boundaryConditions,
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
        MeshData = new MeshRenderData(_point, _resultPoint, _index, displacements, StressProjector.Project(solution.Sigma[0], _index, _mesh.VertexCount));
    }
}