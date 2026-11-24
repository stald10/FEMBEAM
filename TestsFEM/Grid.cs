using System;
using System.Collections.Generic;
using System.Text;

using TriangleNet.Geometry;
using TriangleNet.Meshing.Algorithm;


namespace TestsFEM
{
    public class Grid
    {
        [Fact]
        public void TriangleTest() 
        {
            var points = Generate.RandomPoints(50, new Rectangle(0, 0, 100, 100));

            var triangulator = new Dwyer();

            var mesh = triangulator.Triangulate(points, new TriangleNet.Configuration());

            
        }

    }
}
