using System;
using System.Collections.Generic;
using Telma;


namespace BeamFEM.ViewModels;

public static class StressProjector
{
    private static readonly double[,] DefaultP = BuildProjectionMatrix(10);

    public static List<double> Project(
        List<double> sigmaQuad,
        List<Vector3D> indices,
        int numNodes)
    {
        int numQuads = DefaultP.GetLength(1);
        int numElems = indices.Count;

        if (sigmaQuad.Count != numElems * numQuads)
            throw new ArgumentException(
                $"Ожидалось {numElems * numQuads} значений, получено {sigmaQuad.Count}.");

        var sum = new double[numNodes];
        var count = new int[numNodes];

        for (int e = 0; e < numElems; e++)
        {
            int offset = e * numQuads;
            for (int localV = 0; localV < 3; localV++)
            {
                double val = 0.0;
                for (int q = 0; q < numQuads; q++)
                    val += DefaultP[localV, q] * sigmaQuad[offset + q];

                var tri = indices[e];
                int node = localV switch
                {
                    0 => (int)tri.X,
                    1 => (int)tri.Y,
                    _ => (int)tri.Z
                };
                sum[node] += val;
                count[node]++;
            }
        }

        var result = new List<double>(numNodes);
        for (int i = 0; i < numNodes; i++)
            result.Add(count[i] > 0 ? (float)(sum[i] / count[i]) : 0f);

        return result;
    }
    public static double[,] BuildProjectionMatrix(int nOrder = 10)
    {
        int numQuads = (nOrder + 1) * (nOrder + 2) / 2; // 66 при nOrder = 10
        var bary = new double[numQuads, 3];

        int q = 0;
        double denom = nOrder + 0.75;
        for (int i = 0; i <= nOrder; i++)
        {
            for (int j = 0; j <= nOrder - i; j++)
            {
                int k = nOrder - i - j;
                bary[q, 0] = (i + 0.25) / denom;
                bary[q, 1] = (j + 0.25) / denom;
                bary[q, 2] = (k + 0.25) / denom;
                q++;
            }
        }

        // G = B^T * B (симметричная 3x3)
        var g = new double[3, 3];
        for (int a = 0; a < 3; a++)
            for (int b = 0; b < 3; b++)
                for (int r = 0; r < numQuads; r++)
                    g[a, b] += bary[r, a] * bary[r, b];

        var gInv = Invert3x3(g);

        // P = (B^T * B)^(-1) * B^T (3 x numQuads)
        var p = new double[3, numQuads];
        for (int a = 0; a < 3; a++)
            for (int r = 0; r < numQuads; r++)
                p[a, r] = gInv[a, 0] * bary[r, 0]
                        + gInv[a, 1] * bary[r, 1]
                        + gInv[a, 2] * bary[r, 2];

        return p;
    }

    public static float[] ProjectToNodes(
        ReadOnlySpan<double> sigmaQuad,
        ReadOnlySpan<int> indices, // 3 * numElems, 0-based
        int numNodes,
        double[,] p)
    {
        int numQuads = p.GetLength(1);
        int numElems = indices.Length / 3;

        var sum = new double[numNodes];
        var count = new int[numNodes];

        for (int e = 0; e < numElems; e++)
        {
            int offset = e * numQuads;
            for (int localV = 0; localV < 3; localV++)
            {
                double val = 0.0;
                for (int q = 0; q < numQuads; q++)
                    val += p[localV, q] * sigmaQuad[offset + q];

                int node = indices[3 * e + localV];
                sum[node] += val;
                count[node]++;
            }
        }

        var result = new float[numNodes];
        for (int i = 0; i < numNodes; i++)
            result[i] = count[i] > 0 ? (float)(sum[i] / count[i]) : 0f;

        return result;
    }

    private static double[,] Invert3x3(double[,] m)
    {
        double c00 = m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1];
        double c01 = m[1, 2] * m[2, 0] - m[1, 0] * m[2, 2];
        double c02 = m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0];

        double det = m[0, 0] * c00 + m[0, 1] * c01 + m[0, 2] * c02;
        double invDet = 1.0 / det;

        return new double[3, 3]
        {
            { c00 * invDet, (m[0, 2] * m[2, 1] - m[0, 1] * m[2, 2]) * invDet, (m[0, 1] * m[1, 2] - m[0, 2] * m[1, 1]) * invDet },
            { c01 * invDet, (m[0, 0] * m[2, 2] - m[0, 2] * m[2, 0]) * invDet, (m[0, 2] * m[1, 0] - m[0, 0] * m[1, 2]) * invDet },
            { c02 * invDet, (m[0, 1] * m[2, 0] - m[0, 0] * m[2, 1]) * invDet, (m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0]) * invDet }
        };
    }
}
