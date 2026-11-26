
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


    public class PhysicsTest 
    {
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

        private static string CrossMesh => """
            104
            4 0
            4.5 0
            5 0
            5.5 0
            6 0
            4 0.5
            4.5 0.5
            5 0.5
            5.5 0.5
            6 0.5
            4 1
            4.5 1
            5 1
            5.5 1
            6 1
            4 1.5
            4.5 1.5
            5 1.5
            5.5 1.5
            6 1.5
            2 2
            2.5 2
            3 2
            3.5 2
            4 2
            4.5 2
            5 2
            5.5 2
            6 2
            6.5 2
            7 2
            7.5 2
            8 2
            2 2.5
            2.5 2.5
            3 2.5
            3.5 2.5
            4 2.5
            4.5 2.5
            5 2.5
            5.5 2.5
            6 2.5
            6.5 2.5
            7 2.5
            7.5 2.5
            8 2.5
            2 3
            2.5 3
            3 3
            3.5 3
            4 3
            4.5 3
            5.5 3
            6 3
            6.5 3
            7 3
            7.5 3
            8 3
            2 3.5
            2.5 3.5
            3 3.5
            3.5 3.5
            4 3.5
            4.5 3.5
            5 3.5
            5.5 3.5
            6 3.5
            6.5 3.5
            7 3.5
            7.5 3.5
            8 3.5
            2 4
            2.5 4
            3 4
            3.5 4
            4 4
            4.5 4
            5 4
            5.5 4
            6 4
            6.5 4
            7 4
            7.5 4
            8 4
            4 4.5
            4.5 4.5
            5 4.5
            5.5 4.5
            6 4.5
            4 5
            4.5 5
            5 5
            5.5 5
            6 5
            4 5.5
            4.5 5.5
            5 5.5
            5.5 5.5
            6 5.5
            4 6
            4.5 6
            5 6
            5.5 6
            6 6
            152
            0 1 6 0
            0 6 5 0
            1 2 7 0
            1 7 6 0
            2 3 8 0
            2 8 7 0
            3 4 9 0
            3 9 8 0
            5 6 11 0
            5 11 10 0
            6 7 12 0
            6 12 11 0
            7 8 13 0
            7 13 12 0
            8 9 14 0
            8 14 13 0
            10 11 16 0
            10 16 15 0
            11 12 17 0
            11 17 16 0
            12 13 18 0
            12 18 17 0
            13 14 19 0
            13 19 18 0
            15 16 25 0
            15 25 24 0
            16 17 26 0
            16 26 25 0
            17 18 27 0
            17 27 26 0
            18 19 28 0
            18 28 27 0
            20 21 34 0
            20 34 33 0
            21 22 35 0
            21 35 34 0
            22 23 36 0
            22 36 35 0
            23 24 37 0
            23 37 36 0
            24 25 38 0
            24 38 37 0
            25 26 39 0
            25 39 38 0
            26 27 40 0
            26 40 39 0
            27 28 41 0
            27 41 40 0
            28 29 42 0
            28 42 41 0
            29 30 43 0
            29 43 42 0
            30 31 44 0
            30 44 43 0
            31 32 45 0
            31 45 44 0
            33 34 47 0
            33 47 46 0
            34 35 48 0
            34 48 47 0
            35 36 49 0
            35 49 48 0
            36 37 50 0
            36 50 49 0
            37 38 51 0
            37 51 50 0
            40 41 53 0
            40 53 52 0
            41 42 54 0
            41 54 53 0
            42 43 55 0
            42 55 54 0
            43 44 56 0
            43 56 55 0
            44 45 57 0
            44 57 56 0
            46 47 59 0
            46 59 58 0
            47 48 60 0
            47 60 59 0
            48 49 61 0
            48 61 60 0
            49 50 62 0
            49 62 61 0
            50 51 63 0
            50 63 62 0
            52 53 66 0
            52 66 65 0
            53 54 67 0
            53 67 66 0
            54 55 68 0
            54 68 67 0
            55 56 69 0
            55 69 68 0
            56 57 70 0
            56 70 69 0
            58 59 72 0
            58 72 71 0
            59 60 73 0
            59 73 72 0
            60 61 74 0
            60 74 73 0
            61 62 75 0
            61 75 74 0
            62 63 76 0
            62 76 75 0
            63 64 77 0
            63 77 76 0
            64 65 78 0
            64 78 77 0
            65 66 79 0
            65 79 78 0
            66 67 80 0
            66 80 79 0
            67 68 81 0
            67 81 80 0
            68 69 82 0
            68 82 81 0
            69 70 83 0
            69 83 82 0
            75 76 85 0
            75 85 84 0
            76 77 86 0
            76 86 85 0
            77 78 87 0
            77 87 86 0
            78 79 88 0
            78 88 87 0
            84 85 90 0
            84 90 89 0
            85 86 91 0
            85 91 90 0
            86 87 92 0
            86 92 91 0
            87 88 93 0
            87 93 92 0
            89 90 95 0
            89 95 94 0
            90 91 96 0
            90 96 95 0
            91 92 97 0
            91 97 96 0
            92 93 98 0
            92 98 97 0
            94 95 100 0
            94 100 99 0
            95 96 101 0
            95 101 100 0
            96 97 102 0
            96 102 101 0
            97 98 103 0
            97 103 102 0
            56
            0 1 2
            1 2 2
            2 3 2
            3 4 2
            0 5 2
            4 9 2
            5 10 2
            9 14 2
            10 15 2
            14 19 2
            15 24 2
            19 28 2
            20 21 2
            21 22 2
            22 23 2
            23 24 2
            28 29 2
            29 30 2
            30 31 2
            31 32 2
            20 33 2
            32 45 1
            38 39 0
            39 40 0
            38 51 0
            40 52 0
            33 46 2
            45 57 1
            51 63 0
            52 65 0
            63 64 0
            64 65 0
            46 58 2
            57 70 1
            58 71 2
            70 83 1
            71 72 2
            72 73 2
            73 74 2
            74 75 2
            79 80 2
            80 81 2
            81 82 2
            82 83 2
            75 84 2
            79 88 2
            84 89 2
            88 93 2
            89 94 2
            93 98 2
            94 99 2
            98 103 2
            99 100 2
            100 101 2
            101 102 2
            102 103 2
            """;

        [Fact]
        public void CrossRot() 
        {
            var System = SystemInput.GeneralParametr(LocalPath.GetLocalPath2());

            string gridS = System.grid.ToString();
            double ES = System.E;
            double PS = System.Poisson;


            var mesh = new StringReader(CrossMesh).ReadMesh2D(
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
                                0)
                    )],
                        BoundaryConditions: [
                        new BoundaryCondition2D.TensorDirichlet(Value: (x,_) =>  u(x)),
                        new BoundaryCondition2D.TensorNeumann(Flux: p => new Vector2D(0,150)),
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
                Console.WriteLine($"Point: {point};  Solution:{fem}");
            }

            Console.WriteLine("===============");
             
            Console.WriteLine($"Point (8,2) -> ошибка Fenics-HFEM: ({0.01725039693973339 - 0.017250396939752038}, {0.04071577192716812 - 0.04071577192722973})");
            Console.WriteLine($"Point (8,4) -> ошибка Fenics-HFEM: ({-0.017240933694928205 - (-0.017240933694950483)}, {0.0407382733331823 - 0.04073827333324148})");

        }


        [Fact]
        public void Deflection()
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




    }
}
