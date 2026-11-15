using ReactiveUI;
using ReactiveUI.SourceGenerators;
using BeamFEM.Topology;

namespace BeamFEM.ViewModels;

public partial class MainViewModel : ReactiveObject
{
    [Reactive]
    private TopologyStructer _topologyStructer = TopologyAssistant.ReadJSON("C:\\Code\\VS\\FEMBEAM\\BeamFEM\\Topology\\topology.json");

    [ReactiveCommand]
    public void PrintJSON() => TopologyAssistant.WriteJSON("C:\\Code\\VS\\FEMBEAM\\BeamFEM\\Topology\\test.json", _topologyStructer);

}
