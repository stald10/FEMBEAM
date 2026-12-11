using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace BeamFEM.Topology;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BoundaryConditionKind
{
    Dirichlet,
    Neumann,
    Robin
}

public partial class BoundaryConditionItem : ReactiveObject
{
    [Reactive] private int _id;
    [Reactive] private string _name = "";
    [Reactive] private BoundaryConditionKind _type = BoundaryConditionKind.Neumann;
    [Reactive] private string _expression = "0, 0";
    [Reactive] private string _beta = "0";
}

public class BoundaryConfig
{
    public ObservableCollection<BoundaryConditionItem> Items { get; set; } = [];
}

public static class BoundaryAssistant
{
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static BoundaryConfig ReadJSON(string fileName) =>
        JsonSerializer.Deserialize<BoundaryConfig>(File.ReadAllText(fileName), _options)
        ?? new BoundaryConfig();

    public static void WriteJSON(string fileName, BoundaryConfig data) =>
        File.WriteAllText(fileName, JsonSerializer.Serialize(data, _options));
}

public partial class BoundaryAssignment : ReactiveObject
{
    [Reactive] private int _id;
    [Reactive] private string _edgeName = "";
    [Reactive] private BoundaryConditionItem? _selectedCondition;
}