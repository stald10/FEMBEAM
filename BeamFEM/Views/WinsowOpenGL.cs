using System;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Silk.NET.OpenGL;

namespace BeamFEM.Views;

public class WindowOpenGL : OpenGlControlBase
{
    private GL? _gl;
    private uint _shaderProgram;
    private uint _vao;
    private uint _vbo;

    private const string VertexShaderSource = """
        #version 330 core
        layout (location = 0) in vec3 aPos;
        void main()
        {
            gl_Position = vec4(aPos.x, aPos.y, aPos.z, 1.0);
        }
        """;
    private const string FragmentShaderSource = """
        #version 330 core
        out vec4 FragColor;
        void main()
        {
            FragColor = vec4(0.0f, 0.0f, 0.0f, 1.0f);
        }
        """;

    protected override void OnOpenGlInit(GlInterface glInterface)
    {
        base.OnOpenGlInit(glInterface);

        // Безопасно связываем Silk.NET с контекстом Avalonia
        _gl = GL.GetApi(glInterface.GetProcAddress);

        // Устанавливаем цвет очистки экрана (темно-серый)
        _gl.ClearColor(1.0f, 1.0f, 1.0f, 1.0f);

        // Компиляция Вершинного шейдера
        uint vertexShader = _gl.CreateShader(ShaderType.VertexShader);
        _gl.ShaderSource(vertexShader, VertexShaderSource);
        _gl.CompileShader(vertexShader);

        // Компиляция Фрагментного шейдера
        uint fragmentShader = _gl.CreateShader(ShaderType.FragmentShader);
        _gl.ShaderSource(fragmentShader, FragmentShaderSource);
        _gl.CompileShader(fragmentShader);

        // Сборка шейдерной программы
        _shaderProgram = _gl.CreateProgram();
        _gl.AttachShader(_shaderProgram, vertexShader);
        _gl.AttachShader(_shaderProgram, fragmentShader);
        _gl.LinkProgram(_shaderProgram);

        // Удаляем временные объекты шейдеров
        _gl.DeleteShader(vertexShader);
        _gl.DeleteShader(fragmentShader);

        // Координаты нашего треугольника
        float[] vertices = [
            -0.5f, -0.5f, 0.0f,
             0.5f, -0.5f, 0.0f,
             0.0f,  0.5f, 0.0f
        ];

        // Генерируем буферы
        _vao = _gl.GenVertexArray();
        _vbo = _gl.GenBuffer();

        _gl.BindVertexArray(_vao);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);

        // Передаем данные через ReadOnlySpan без указателей и fixed
        _gl.BufferData<float>(BufferTargetARB.ArrayBuffer, new ReadOnlySpan<float>(vertices), BufferUsageARB.StaticDraw);

        // Последний аргумент — это просто смещение (0), а не null
        _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
        _gl.EnableVertexAttribArray(0);

        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, 0);
        _gl.BindVertexArray(0);
    }

    protected override void OnOpenGlRender(GlInterface glInterface, int fb)
    {
        if (_gl == null) return;
        // Фиксируем размер окна
        _gl.Viewport(0, 0, (uint)Bounds.Width, (uint)Bounds.Height);

        // Очищаем буфер
        _gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);





        _gl.UseProgram(_shaderProgram);
        _gl.BindVertexArray(_vao);
        _gl.EnableVertexAttribArray(0);
        _gl.DrawArrays(PrimitiveType.Triangles, 0, 3);





        _gl.DisableVertexAttribArray(0);
        _gl.BindVertexArray(0);
        _gl.UseProgram(0);

        RequestNextFrameRendering();
    }

    protected override void OnOpenGlDeinit(GlInterface glInterface)
    {
        if (_gl != null)
        {
            _gl.DeleteVertexArray(_vao);
            _gl.DeleteBuffer(_vbo);
            _gl.DeleteProgram(_shaderProgram);
            _gl.Dispose();
        }
        base.OnOpenGlDeinit(glInterface);
    }
}

