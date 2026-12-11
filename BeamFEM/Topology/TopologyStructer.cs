using BeamFEM.Topology;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace BeamFEM.Topology;

public class TopologyStructer
{
    public double Lx { get; set; }
    public double Ly { get; set; }
    public int Nx { get; set; }
    public int Ny { get; set; }
    public double E { get; set; }
    public double poisson { get; set; }
    public GeometrySpec? Geometry { get; set; }
}

public class GeometrySpec
{
    public double MinAngle { get; set; } = 25;
    public double? MaxArea { get; set; }
    public double? MaxSegmentLength { get; set; }
    public bool ConformingDelaunay { get; set; } = true;
    public List<ContourVertexSpec> OuterContour { get; set; } = [];
    public List<HoleSpec> Holes { get; set; } = [];
    public List<InternalLineSpec> InternalLines { get; set; } = [];
    public List<RegionSpec> Regions { get; set; } = [];
    public List<BoundaryAssignmentSpec> BoundaryAssignments { get; set; } = [];
}

public class RegionSpec
{
    public int RegionId { get; set; }
    public string Name { get; set; } = "Область";
    public double X { get; set; }
    public double Y { get; set; }
    public int MaterialId { get; set; }
}

public class BoundaryAssignmentSpec
{
    public int Id { get; set; }
    public string EdgeName { get; set; } = "";
    public int ConditionId { get; set; }
}

public class ContourVertexSpec
{
    public double X { get; set; }
    public double Y { get; set; }
    public int Boundary { get; set; }
}

public class HoleSpec
{
    public PointSpec PointInside { get; set; } = new();
    public List<ContourVertexSpec> Vertices { get; set; } = [];
}

public class PointSpec
{
    public double X { get; set; }
    public double Y { get; set; }
}

public static class TopologyAssistant
{
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static TopologyStructer ReadJSON(string fileName) =>
        JsonSerializer.Deserialize<TopologyStructer>(File.ReadAllText(fileName), _options)!;

    public static void WriteJSON(string fileName, TopologyStructer data) =>
        File.WriteAllText(fileName, JsonSerializer.Serialize(data, _options));
}

public partial class RegionAssignment : ReactiveObject
{
    [Reactive] private int _regionId;
    [Reactive] private string _regionName = "Основная область";
    [Reactive] private double _x;
    [Reactive] private double _y;
    [Reactive] private MaterialItem? _selectedMaterial;
}

public class InternalLineSpec
{
    public double X1 { get; set; }
    public double Y1 { get; set; }
    public double X2 { get; set; }
    public double Y2 { get; set; }
}
