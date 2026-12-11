using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace BeamFEM.Topology;

public partial class MaterialItem : ReactiveObject
{
    [Reactive] private int _id;
    [Reactive] private string _name = "Новый материал";
    [Reactive] private double _e = 200000;
    [Reactive] private double _poisson = 0.3;
    [Reactive] private double _thickness = 1.0;
}

public class MaterialConfig
{
    public ObservableCollection<MaterialItem> Items { get; set; } = [];
}

public static class MaterialAssistant
{
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static MaterialConfig ReadJSON(string fileName) =>
        File.Exists(fileName)
            ? JsonSerializer.Deserialize<MaterialConfig>(File.ReadAllText(fileName), _options) ?? new()
            : new MaterialConfig();

    public static void WriteJSON(string fileName, MaterialConfig data) =>
        File.WriteAllText(fileName, JsonSerializer.Serialize(data, _options));
}
