using System;
using System.Collections.Generic;
using TriangleNet.Geometry;

namespace BeamFEM.Topology;

public static class TrianglePolygonBuilder
{
    public static Polygon Build(TopologyStructer spec)
    {
        var poly = new Polygon();
        var geom = spec.Geometry;
        var vertexCache = new Dictionary<(long, long), Vertex>();

        if (geom is { OuterContour.Count: >= 3 })
        {
            double maxSeg = geom.MaxSegmentLength ?? 0;

            AddContourSegments(poly, vertexCache, geom.OuterContour, maxSeg);

            foreach (var hole in geom.Holes)
            {
                if (hole.Vertices.Count < 3) continue;
                AddContourSegments(poly, vertexCache, hole.Vertices, maxSeg);
                poly.Holes.Add(new Point(hole.PointInside.X, hole.PointInside.Y));
            }

            foreach (var line in geom.InternalLines)
            {
                AddLineSegments(poly, vertexCache, line.X1, line.Y1, line.X2, line.Y2, maxSeg, boundary: 0);
            }

            foreach (var reg in geom.Regions)
            {
                poly.Regions.Add(new RegionPointer(reg.X, reg.Y, reg.RegionId));
            }

            return poly;
        }

        double lx = spec.Lx;
        double ly = spec.Ly;
        int nx = Math.Max(1, spec.Nx);
        int ny = Math.Max(1, spec.Ny);

        var fallback = new List<ContourVertexSpec>
        {
            new() { X = 0,  Y = 0,  Boundary = 1 },
            new() { X = lx, Y = 0,  Boundary = 2 },
            new() { X = lx, Y = ly, Boundary = 3 },
            new() { X = 0,  Y = ly, Boundary = 4 }
        };

        double fallbackStep = Math.Min(lx / nx, ly / ny);
        AddContourSegments(poly, vertexCache, fallback, fallbackStep);
        return poly;
    }

    private static void AddContourSegments(
        Polygon poly,
        Dictionary<(long, long), Vertex> cache,
        List<ContourVertexSpec> raw,
        double maxSegLen)
    {
        for (int i = 0; i < raw.Count; i++)
        {
            var a = raw[i];
            var b = raw[(i + 1) % raw.Count];
            AddLineSegments(poly, cache, a.X, a.Y, b.X, b.Y, maxSegLen, a.Boundary);
        }
    }

    private static void AddLineSegments(
        Polygon poly,
        Dictionary<(long, long), Vertex> cache,
        double x1, double y1,
        double x2, double y2,
        double maxSegLen,
        int boundary)
    {
        int steps = 1;
        if (maxSegLen > 1e-12)
        {
            double dx = x2 - x1;
            double dy = y2 - y1;
            double len = Math.Sqrt(dx * dx + dy * dy);
            steps = Math.Max(1, (int)Math.Ceiling(len / maxSegLen));
        }

        var prev = GetOrAddVertex(poly, cache, x1, y1, boundary);
        for (int s = 1; s <= steps; s++)
        {
            double t = (double)s / steps;
            double x = x1 + (x2 - x1) * t;
            double y = y1 + (y2 - y1) * t;

            var curr = GetOrAddVertex(poly, cache, x, y, boundary);
            poly.Add(new Segment(prev, curr, boundary) { Label = boundary });
            prev = curr;
        }
    }

    private static Vertex GetOrAddVertex(
        Polygon poly,
        Dictionary<(long, long), Vertex> cache,
        double x,
        double y,
        int boundary)
    {
        var key = ((long)Math.Round(x * 1e7), (long)Math.Round(y * 1e7));
        if (cache.TryGetValue(key, out var existing))
            return existing;

        var v = new Vertex(x, y, boundary);
        cache[key] = v;
        poly.Add(v);
        return v;
    }
}
