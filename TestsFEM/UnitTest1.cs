
global using EllipticProblem1D = BeamFEM.Models.FEM.Problem.EllipticProblem<Telma.Vector1D>;
global using EllipticProblem2D = BeamFEM.Models.FEM.Problem.EllipticProblem<Telma.Vector2D>;
global using EllipticProblem3D = BeamFEM.Models.FEM.Problem.EllipticProblem<Telma.Vector3D>;

global using TensorEllipticProblem2D = BeamFEM.Models.FEM.Problem.TensorEllipticProblem<Telma.Vector2D>;

global using EllipticSolver2D = BeamFEM.Models.FEM.Problem.EllipticSolver<Telma.Vector2D, Telma.Vector1D, BeamFEM.Models.Core.CoordinateSystem.MatrixOperations.Ops2X2>;
global using EllipticSolver3D = BeamFEM.Models.FEM.Problem.EllipticSolver<Telma.Vector3D, Telma.Vector2D, BeamFEM.Models.Core.CoordinateSystem.MatrixOperations.Ops3X3>;

global using TensorEllipticSolver = BeamFEM.Models.FEM.Problem.TensorElipticSolver<Telma.Vector2D, Telma.Vector1D, BeamFEM.Models.Core.CoordinateSystem.MatrixOperations.Ops2X2>;

global using BoundaryCondition1D = BeamFEM.Models.FEM.Problem.BoundaryCondition<Telma.Vector1D>;
global using BoundaryCondition2D = BeamFEM.Models.FEM.Problem.BoundaryCondition<Telma.Vector2D>;
global using BoundaryCondition3D = BeamFEM.Models.FEM.Problem.BoundaryCondition<Telma.Vector3D>;

global using NumericItegrator2D = BeamFEM.Models.FEM.Integrator.NumericIntegrator<Telma.Vector2D, Telma.Vector1D, BeamFEM.Models.Core.CoordinateSystem.MatrixOperations.Ops2X2>;
global using NumericIntegratorTensor2D = BeamFEM.Models.FEM.Integrator.NumericIntegratorTensor<Telma.Vector2D, Telma.Vector1D, BeamFEM.Models.Core.CoordinateSystem.MatrixOperations.Ops2X2>;

using BeamFEM.Models.Core.CoordinateSystem;
using BeamFEM.Models.FEM.Elements;
using BeamFEM.Models.FEM.Problem;
using BeamFEM.Models.Core.Matrix;
using BeamFEM.Models.Core.Solver;
using BeamFEM.Models.FEM.Mesh;
using Telma;
using Telma.Extensions;
using BeamFEM.Models.FEM.Integrator;
using System.Linq.Expressions;


namespace TestsFEM
{
    public static class LocalPath
    {
        public static string GetLocalPath() => "C:\\Code\\VS\\FEMBEAM\\BeamFEM\\Topology\\topology.json";
        public static string GetLocalPath2() => "C:\\Users\\Lossky\\Documents\\GitHub\\FEMCOMPLEX\\FEMBEAM\\BeamFEM\\Topology\\topology.json";
    }

    public class TensorLinearTest
    {
        [Fact]
        public void AllDirichletLinearFunction() 
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath2());

            string gridS = System.grid.ToString();
            double ES = System.E;
            double PS = System.Poisson;


            var mesh = new StringReader(gridS).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalTensorCubic,
                FiniteElements.Segment.HierarchicalTensorCubic
                );

            double _E = ES / (1 - PS * PS);

            static Vector2D u(Vector2D p) => new Vector2D(
                p.X,
                p.Y);
            var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _ => ES,
                            Poisson: _ => PS,
                            Source: p => new Vector2D(
                                0.0,
                                0.0)
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 0),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0,UBeta: (p,_) => 0),
                        ],
                        mesh
            );

            var solver = new TensorEllipticSolver(
                PardisoMatrix.Factory,
                NumericIntegratorTensor2D.Instance,
                new PardisoSolver()
                );
            var solution = solver.Solve(problem, new ISolver.Params(1e-13, 10000));

            var diff = solution.DifferenceTensor(p => u(p));
            Console.WriteLine($"L2: {diff:E14}");

            var pp = new Vector2D(51, 0.51);

            Console.WriteLine($"Точка аналитическая {u(pp)} -> FEM: {solution.TensorEvalute(pp)} -> Ошибка: {u(pp) - solution.TensorEvalute(pp)}");
            Console.WriteLine("=======================================================" +
                              "=======================================================");
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                var analitic = u(point);
                var fem = solution.TensorEvalute(point);
                Console.WriteLine($"Точка аналитическая {analitic} -> FEM: {fem} -> Ошибка: {analitic - fem}");
            }
        }
    }

    public class TensorQudraticTest
    {
        [Fact]
        public void AllDirichletQuadracticFunction() 
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath2());

            string gridS = System.grid.ToString();
            double ES = System.E;
            double PS = System.Poisson;


            var mesh = new StringReader(gridS).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalTensorCubic,
                FiniteElements.Segment.HierarchicalTensorCubic
                );

            double _E = ES / (1 - PS * PS);

            static Vector2D u(Vector2D p) => new Vector2D(
                p.X*p.X,
                p.Y*p.Y);
            var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _ => ES,
                            Poisson: _ => PS,
                            Source: p => new Vector2D(
                                -2.0*_E,
                                -2.0*_E)
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 0),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0,UBeta: (p,_) => 0),
                        ],
                        mesh
            );

            var solver = new TensorEllipticSolver(
                PardisoMatrix.Factory,
                NumericIntegratorTensor2D.Instance,
                new PardisoSolver()
                );
            var solution = solver.Solve(problem, new ISolver.Params(1e-15, 10000));

            var diff = solution.DifferenceTensor(p => u(p));
            Console.WriteLine($"L2: {diff:E14}");

            var pp = new Vector2D(51, 0.51);

            Console.WriteLine($"Точка аналитическая {u(pp)} -> FEM: {solution.TensorEvalute(pp)} -> Ошибка: {u(pp) - solution.TensorEvalute(pp)}");
            Console.WriteLine("=======================================================" +
                              "=======================================================");
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                var analitic = u(point);
                var fem = solution.TensorEvalute(point);
                Console.WriteLine($"Точка аналитическая {analitic} -> FEM: {fem} -> Ошибка: {analitic - fem}");
            }
        }
    }

    public class TensorCubicTest
    {
        [Fact]
        public void AllDirichletSinFunction() 
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath2());

            string gridS = System.grid.ToString();
            double ES = System.E;
            double PS = System.Poisson;


            var mesh = new StringReader(gridS).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalTensorCubic,
                FiniteElements.Segment.HierarchicalTensorCubic
                );

            double _E = ES / (1 - PS * PS);

            static Vector2D u(Vector2D p) => new Vector2D(
                Math.Sin(p.X),
                Math.Cos(p.Y));
            var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _ => ES,
                            Poisson: _ => PS,
                            Source: p => new Vector2D(
                                _E*Math.Sin(p.X),
                                _E*Math.Cos(p.Y))
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 0),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0,UBeta: (p,_) => 0),
                        ],
                        mesh
            );

            var solver = new TensorEllipticSolver(
                PardisoMatrix.Factory,
                NumericIntegratorTensor2D.Instance,
                new PardisoSolver()
                );
            var solution = solver.Solve(problem, new ISolver.Params(1e-16, 20000));

            var diff = solution.DifferenceTensor(p => u(p));
            Console.WriteLine($"L2: {diff:E14}");

            var pp = new Vector2D(51, 0.51);

            Console.WriteLine($"Точка аналитическая {u(pp)} -> FEM: {solution.TensorEvalute(pp)} -> Ошибка: {u(pp) - solution.TensorEvalute(pp)}");
            Console.WriteLine("=======================================================" +
                              "=======================================================");
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                var analitic = u(point);
                var fem = solution.TensorEvalute(point);
                Console.WriteLine($"Точка аналитическая {analitic} -> FEM: {fem} -> Ошибка: {analitic - fem}");
            }
        }

        private static string TwoNotMasterTriangles => """
        4
        0 0 
        2 0
        0 1
        2 1
        2
        0 1 2 0
        1 2 3 1
        5
        0 1 0 
        2 3 0 
        0 2 0 
        1 3 0 
        1 2 1
        """;


        [Fact]
        public void AllDirichletCubicFunctionAnotherYoungsAndPuasson() 
        {
            var mesh = new StringReader(TwoNotMasterTriangles).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalTensorCubic,
                FiniteElements.Segment.HierarchicalTensorCubic
                );

            double ES1 = 1e5;
            double PS1 = 0.3;

            double ES2 = 1e9;
            double PS2 = 0.46;

            double _E1 = ES1 / (1 - PS1 * PS1);
            double _E2 = ES2 / (1 - PS2 * PS2);

            static Vector2D u(Vector2D p) => new Vector2D(
                p.X * p.X * p.X,
                p.Y * p.Y * p.Y);
            var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _ => ES1,
                            Poisson: _ => PS1,
                            Source: p => new Vector2D(
                                -6.0*_E1*p.X,
                                -6.0*_E1*p.Y)),
                            new(
                                Thinkness: _ => 1.0,
                                E: _ => ES2,
                                Poisson: _ => PS2,
                                Source: p => new Vector2D(-6.0*_E2*p.X,-6.0*_E2*p.Y))],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.TensorNeumann(Flux: p => {
                             
                            var X1sigm = _E1-_E2;
                            var Y1sigm = PS1*_E1 - PS2*_E2;
                            
                            var X2sigm = Y1sigm;
                            var Y2sigm = X1sigm;

                            var SigmaFirst = 3*p.X*p.X*X1sigm + 3*p.Y*p.Y*Y1sigm;
                            var SigmaSecond = 3*p.X*p.X*X2sigm + 3*p.Y*p.Y*Y2sigm;

                            var nX = 1/Math.Sqrt(5);
                            var nY = 2/Math.Sqrt(5);
                             return new Vector2D(SigmaFirst*nX,SigmaSecond*nY); 
                        }),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0,UBeta: (p,_) => 0),
                        ],
                        mesh
            );

            var solver = new TensorEllipticSolver(
                PardisoMatrix.Factory,
                NumericIntegratorTensor2D.Instance,
                new PardisoSolver()
                );
            var solution = solver.Solve(problem, new ISolver.Params(1e-16, 20000));

            var diff = solution.DifferenceTensor(p => u(p));
            Console.WriteLine($"L2: {diff:E14}");

            var pp = new Vector2D(1.75, 0.9);

            Console.WriteLine($"Точка аналитическая {u(pp)} -> FEM: {solution.TensorEvalute(pp)} -> Ошибка: {u(pp) - solution.TensorEvalute(pp)}");
            Console.WriteLine("=======================================================" +
                              "=======================================================");
            pp = new Vector2D(1.5, 0.51);

            Console.WriteLine($"Точка аналитическая {u(pp)} -> FEM: {solution.TensorEvalute(pp)} -> Ошибка: {u(pp) - solution.TensorEvalute(pp)}");
            Console.WriteLine("=======================================================" +
                              "=======================================================");


            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                var analitic = u(point);
                var fem = solution.TensorEvalute(point);
                Console.WriteLine($"Точка аналитическая {analitic} -> FEM: {fem} -> Ошибка: {analitic - fem}");
            }
        }



        [Fact]
        public void AllDirichletCubicFunction() 
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath2());

            string gridS = System.grid.ToString();
            double ES = System.E;
            double PS = System.Poisson;


            var mesh = new StringReader(gridS).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalTensorCubic,
                FiniteElements.Segment.HierarchicalTensorCubic
                );

            double _E = ES / (1 - PS * PS);

            static Vector2D u(Vector2D p) => new Vector2D(
                p.X * p.X*p.X,
                p.Y * p.Y*p.Y);
            var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _ => ES,
                            Poisson: _ => PS,
                            Source: p => new Vector2D(
                                -6.0*_E*p.X,
                                -6.0*_E*p.Y)
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 0),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0,UBeta: (p,_) => 0),
                        ],
                        mesh
            );

            var solver = new TensorEllipticSolver(
                PardisoMatrix.Factory,
                NumericIntegratorTensor2D.Instance,
                new PardisoSolver()
                );
            var solution = solver.Solve(problem, new ISolver.Params(1e-16, 20000));

            var diff = solution.DifferenceTensor(p => u(p));
            Console.WriteLine($"L2: {diff:E14}");

            var pp = new Vector2D(51, 0.51);

            Console.WriteLine($"Точка аналитическая {u(pp)} -> FEM: {solution.TensorEvalute(pp)} -> Ошибка: {u(pp) - solution.TensorEvalute(pp)}");
            Console.WriteLine("=======================================================" +
                              "=======================================================");
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                var analitic = u(point);
                var fem = solution.TensorEvalute(point);
                Console.WriteLine($"Точка аналитическая {analitic} -> FEM: {fem} -> Ошибка: {analitic - fem}");
            }
        }
    }

    public class EllipticTest
    {
        private static string TwoNotMasterTriangles => """
        4
        0 0 
        2 0
        0 1
        2 1
        2
        0 1 2 0
        1 2 3 0
        4
        0 1 0 
        2 3 2 
        0 2 0 
        1 3 1 
        """;
        private static string TwoNotMasterTriangles2 => """
        4
        0 0 
        2 0
        0 1
        2 1
        2
        0 1 2 0
        1 2 3 0
        4
        0 1 0 
        2 3 2 
        0 2 0 
        1 3 1 
        """;

        [Fact]
        public void AllDirichletCubicFunction() 
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath2());

            string gridS = System.grid.ToString();

            var mesh = new StringReader(gridS).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalCubic,
                FiniteElements.Segment.HierarchicalCubic
                );
            static double u(Vector2D p) => p.X * p.X*p.X;
            var problem = new EllipticProblem2D(
                Materials: [new(
                            Lambda: _ => 1.0,
                            Gamma: _ => 1.0,
                            Source: p => -6*p.X + p.X*p.X*p.X
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.Dirichlet(Value: (p,_) => u(p)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 0),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0.0,UBeta: (p,_) => 0),
                        ],
                        mesh
            );
            var solver = new EllipticSolver2D(
                PardisoMatrix.Factory,
                NumericItegrator2D.Instance,
                new PardisoSolver()
            );
            var solution = solver.Solve(problem, new ISolver.Params(1e-13, 10000));
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                Console.WriteLine(point);
                //Assert.Equal(u(point), solution.Evaluate(point), 1e-14);
                Console.WriteLine($"Точка аналитическая {u(point)} -> FEM: {solution.Evaluate(point)} -> Ошибка: {u(point) - solution.Evaluate(point)}");
            }
            Vector2D point1 = new Vector2D(51, 0.51);
            Console.WriteLine($"Точка аналитическая {u(point1)} -> FEM: {solution.Evaluate(point1)} -> Ошибка: {u(point1) - solution.Evaluate(point1)}");
        }


        [Fact]
        public void AllDirichletQuadracticFunction()
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath2());

            string gridS = System.grid.ToString();

            var mesh = new StringReader(gridS).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalCubic,
                FiniteElements.Segment.HierarchicalCubic
                );
            static double u(Vector2D p) => p.X * p.X;
            var problem = new EllipticProblem2D(
                Materials: [new(
                            Lambda: _ => 1.0,
                            Gamma: _ => 1.0,
                            Source: p => -2 + p.X*p.X
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.Dirichlet(Value: (p,_) => u(p)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 2.0 * p.X),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 1.0,UBeta: (p,_) => p.X*p.X),
                        ],
                        mesh
            );
            var solver = new EllipticSolver2D(
                PardisoMatrix.Factory,
                NumericItegrator2D.Instance,
                new PardisoSolver()
            );
            var solution = solver.Solve(problem, new ISolver.Params(1e-13, 10000));
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                Console.WriteLine(point);
                //Assert.Equal(u(point), solution.Evaluate(point), 1e-14);
                Console.WriteLine($"Точка аналитическая {u(point)} -> FEM: {solution.Evaluate(point)} -> Ошибка: {u(point) - solution.Evaluate(point)}");
            }
            Vector2D point1 = new Vector2D(51,0.51);
            Console.WriteLine($"Точка аналитическая {u(point1)} -> FEM: {solution.Evaluate(point1)} -> Ошибка: {u(point1) - solution.Evaluate(point1)}");
        }


        private static string TwoNotMasterTriangles3 => """
        4
        0 0 
        25 0
        0 1
        25 1
        2
        0 1 2 0
        1 3 2 0
        4
        0 2 0
        2 3 1
        0 1 1  
        1 3 1 
        """;

        private static string BeamMesh100x1 => """
        4
        0 0 
        100 0
        0 1
        100 1
        2
        0 1 2 0
        1 3 2 0
        4
        0 2 0  
        2 3 1  
        0 1 1
        1 3 1
        """;

        private static string BeamMesh => """
            12
            0 0
            20 0
            40 0
            60 0
            80 0
            100 0
            0 1
            20 1
            40 1
            60 1
            80 1
            100 1
            10
            0 1 7 0  
            0 7 6 0  
            1 2 8 0  
            1 8 7 0  
            2 3 9 0  
            2 9 8 0  
            3 4 10 0 
            3 10 9 0 
            4 5 11 0 
            4 11 10 0
            12
            0 6 0
            0 1 1
            1 2 1
            2 3 1
            3 4 1
            4 5 1
            6 7 1
            7 8 1
            8 9 1
            9 10 1
            10 11 1
            11 5 1
            """;

        private static string ClosedBeamMesh => """
    12
    0 0
    20 0
    40 0
    60 0
    80 0
    100 0
    0 1
    20 1
    40 1
    60 1
    80 1
    100 1
    10
    0 1 7 0
    0 7 6 0
    1 2 8 0
    1 8 7 0
    2 3 9 0
    2 9 8 0
    3 4 10 0
    3 10 9 0
    4 5 11 0
    4 11 10 0
    12
    0 6 0   
    0 1 0   
    1 2 0
    2 3 0
    3 4 0
    4 5 0
    6 7 0   
    7 8 0
    8 9 0
    9 10 0
    10 11 0
    11 5 0  
    """;

        [Fact]
        public void Test2() 
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath());

            string gridS = System.grid.ToString();
            double ES = System.E;
            double PS = System.Poisson;


            var mesh = new StringReader(gridS).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalTensorCubic,
                FiniteElements.Segment.HierarchicalTensorCubic
                );

            double _E = ES / (1 - PS * PS);

            static Vector2D u(Vector2D p) => new Vector2D(
                p.X*p.X*p.X,
                p.Y*p.Y*p.Y);
            var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _ => ES,
                            Poisson: _ => PS,
                            Source: p => new Vector2D(
                                -_E*6*p.X,
                                -_E*6*p.Y)
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 0),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0,UBeta: (p,_) => 0),
                        ],
                        mesh
            );

            var solver = new TensorEllipticSolver(
                PardisoMatrix.Factory,
                NumericIntegratorTensor2D.Instance,
                new PardisoSolver()
                );
            var solution = solver.Solve(problem, new ISolver.Params(1e-13, 10000));

            var diff = solution.DifferenceTensor(p => u(p));
            Console.WriteLine($"L2: {diff:E14}");

            var pp = new Vector2D(51,0.51);

            Console.WriteLine($"Точка аналитическая {u(pp)} -> FEM: {solution.TensorEvalute(pp)} -> Ошибка: {u(pp) - solution.TensorEvalute(pp)}");
            Console.WriteLine("=======================================================" +
                              "=======================================================");
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                var analitic = u(point);
                var fem = solution.TensorEvalute(point);
                Console.WriteLine($"Точка аналитическая {analitic} -> FEM: {fem} -> Ошибка: {analitic - fem}");
            }
        }


        [Fact]
        public void Beam() 
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath2());

            string gridS = System.grid.ToString();
            double ES = System.E;
            double PS = System.Poisson;


            var mesh = new StringReader(BeamMesh).ReadMesh2D(
                coordinateSystem: IdentityTransform<Vector2D>.Instance,
                FiniteElements.Triangle.HierarchicalTensorCubic,
                FiniteElements.Segment.HierarchicalTensorCubic
                );

            double rho_g = 1e-3;

            double _E = ES / (1 - PS * PS);

            static Vector2D u(Vector2D p) => new Vector2D(
                0,
                0);
            var problem = new TensorEllipticProblem2D(
                Materials: [new(
                            Thinkness: _ => 1.0,
                            E: _ => ES,
                            Poisson: _ => PS,
                            Source: p => new Vector2D(
                                0,
                                -rho_g)
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.Neumann(Flux: (p,_) => 0),
                        new BoundaryCondition2D.Robin(Beta: (p,_) => 0,UBeta: (p,_) => 0),
                        ],
                        mesh
            );

            var solver = new TensorEllipticSolver(
                PardisoMatrix.Factory,
                NumericIntegratorTensor2D.Instance,
                new PardisoSolver()
                );
            var solution = solver.Solve(problem, new ISolver.Params(1e-13, 10000));
           
            for (int i = 0; i < mesh.VertexCount; i++)
            {
                var point = mesh[i];
                var analitic = u(point);
                var fem = solution.TensorEvalute(point);
                Console.WriteLine($"Точка аналитическая {analitic} -> FEM: {fem} -> Ошибка: {analitic - fem}");
            }

            Console.WriteLine($"Ошибка C#Fem - Fenics: {-1.4888133627943718 - (-1.488811744761461)}");
        }

    }
}
