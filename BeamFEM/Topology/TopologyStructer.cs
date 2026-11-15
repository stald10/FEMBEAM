using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Text.Json;

namespace BeamFEM.Topology
{
    public class TopologyStructer
    {
        //Ширина-Высота
        public double   Lx      { get; set; }
        public double   Ly      { get; set; }
        //Количество узлов сетки вдоль X, вдоль Y
        public int      Nx      { get; set; }
        public int      Ny      { get; set; }
        //Параметры матрицы D
        public double   E       { get; set; }
        public double   poisson { get; set; }
    }

    public static class TopologyAssistant
    {
        private static readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true
        };

        static public TopologyStructer ReadJSON(string fileName) => JsonSerializer.Deserialize<TopologyStructer>(File.ReadAllText(fileName))!;
        static public void WriteJSON(string fileName, TopologyStructer data) => File.WriteAllText(fileName, JsonSerializer.Serialize(data, _options));
    }
}           
             