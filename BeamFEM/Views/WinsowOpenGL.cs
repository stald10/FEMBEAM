using Avalonia;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using BeamFEM.ViewModels;
using Silk.NET.OpenGL;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Reflection;
using Telma;

namespace BeamFEM.Views;

public record MeshRenderData(
    List<Vector2D> VerticesBase,
    List<Vector2D>? VerticesRes,
    List<Telma.Vector3D> Indices
);

public class WindowOpenGL : OpenGlControlBase
{
    private GL? _gl;
    private uint _shaderProgramBase;
    private uint _shaderProgramResult;
    private uint _vao1, _vao2;
    private uint _vbo1, _vbo2;
    private uint _ebo;
    private uint _indexCount;
    private bool _hasResultMesh = false;
    private MeshRenderData? _pendingData;
    private bool _needsMeshUpdate = false;

    private float _centerX = 0;
    private float _centerY = 0;
    private float _scale   = 1;

    public static readonly StyledProperty<MeshRenderData?> MeshDataProperty =
        AvaloniaProperty.Register<WindowOpenGL, MeshRenderData?>(nameof(MeshData));
    public MeshRenderData? MeshData
    {
        get => GetValue(MeshDataProperty);
        set => SetValue(MeshDataProperty, value);
    }

    private const string VertexShaderSource = """
        #version 330 core
        layout (location = 0) in vec2 aPos;
        
        uniform vec2 uCenter;
        uniform float uScale;

        void main()
        {
            vec2 normalizedPos = (aPos - uCenter) * uScale;
            gl_Position = vec4(normalizedPos, 0.0, 1.0);
        }
        """;
    private const string FragmentShaderSourceBase = """
        #version 330 core
        out vec4 FragColor;
        void main()
        {
            FragColor = vec4(0.6f, 0.6f, 0.6f, 1.0f);
        }
        """;
    private const string FragmentShaderSourceResult = """
        #version 330 core
        out vec4 FragColor;
        void main()
        {
            FragColor = vec4(0.2f, 0.6f, 1.0f, 0.5f);
        }
        """;

    static WindowOpenGL()
    {
        MeshDataProperty.Changed.AddClassHandler<WindowOpenGL>((control, e) =>
        {
            if (e.NewValue is MeshRenderData data)
            {
                control.UpdateDateMesh(data.VerticesBase, data.VerticesRes, data.Indices);
            }
        });
    }

    private uint CompileShader(ShaderType type, string source)
    {
        uint shader = _gl!.CreateShader(type);
        _gl.ShaderSource(shader, source);
        _gl.CompileShader(shader);

        string infoLog = _gl.GetShaderInfoLog(shader);
        if (!string.IsNullOrWhiteSpace(infoLog))
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка компиляции шейдера ({type}): {infoLog}");
        }

        return shader;
    }

    public void UpdateDateMesh(List<Vector2D> verticesBase, List<Vector2D>? verticesRes, List<Telma.Vector3D> indices)
    {
        if (verticesBase == null || indices == null || indices.Count == 0) return;

        _pendingData = new MeshRenderData(verticesBase, verticesRes, indices);
        _needsMeshUpdate = true;
        _indexCount = 3 * (uint)indices.Count;

        RequestNextFrameRendering();
    }
    
    private void FindRenderProperties(MeshRenderData data)
    {
        double minX = double.MaxValue, maxX = double.MinValue;
        double minY = double.MaxValue, maxY = double.MinValue;

        foreach (var p in data.VerticesBase)
        {
            if (p.X < minX) minX = p.X;
            if (p.X > maxX) maxX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.Y > maxY) maxY = p.Y;
        }

        if (data.VerticesRes != null && data.VerticesRes.Count == data.VerticesBase.Count)
        {
            foreach (var p in data.VerticesRes)
            {
                if (p.X < minX) minX = p.X;
                if (p.X > maxX) maxX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
            }
        }

        _centerX = (float)((minX + maxX) * 0.5);
        _centerY = (float)((minY + maxY) * 0.5);

        double maxSpan = Math.Max(maxX - minX, maxY - minY);
        if (maxSpan < 1e-12) maxSpan = 1.0;

        _scale = (float)(1.8 / maxSpan);
    }

    private void ApplyTransformUniforms(uint shaderProgram)
    {
        int centerLoc = _gl!.GetUniformLocation(shaderProgram, "uCenter");
        int scaleLoc = _gl.GetUniformLocation(shaderProgram, "uScale");

        _gl.Uniform2(centerLoc, _centerX, _centerY);
        _gl.Uniform1(scaleLoc, _scale);
    }

    private void UploadMeshToGpu(MeshRenderData data)
    {
        if (_gl == null) return;

        FindRenderProperties(data);

        uint[] elementIndices = new uint[data.Indices.Count * 3];
        for (int i = 0; i < data.Indices.Count; ++i)
        {
            elementIndices[3 * i]     = (uint)data.Indices[i].X;
            elementIndices[3 * i + 1] = (uint)data.Indices[i].Y;
            elementIndices[3 * i + 2] = (uint)data.Indices[i].Z;
        }
        _indexCount = (uint)elementIndices.Length;

        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
        _gl.BufferData<uint>(BufferTargetARB.ElementArrayBuffer, elementIndices, BufferUsageARB.StaticDraw);

        float[] points = new float[data.VerticesBase.Count * 2];
        for (int i = 0; i < data.VerticesBase.Count; ++i)
        {
            points[2 * i] = (float)data.VerticesBase[i].X;
            points[2 * i + 1] = (float)data.VerticesBase[i].Y;
        }

        _gl.BindVertexArray(_vao1);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo1);
        _gl.BufferData<float>(BufferTargetARB.ArrayBuffer, points, BufferUsageARB.StaticDraw);
        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
        _gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
        _gl.EnableVertexAttribArray(0);

        if (data.VerticesRes != null && data.VerticesRes.Count == data.VerticesBase.Count)
        {
            for (int i = 0; i < data.VerticesRes.Count; ++i)
            {
                points[2 * i] = (float)data.VerticesRes[i].X;
                points[2 * i + 1] = (float)data.VerticesRes[i].Y;
            }

            _gl.BindVertexArray(_vao2);
            _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo2);
            _gl.BufferData<float>(BufferTargetARB.ArrayBuffer, points, BufferUsageARB.StaticDraw);
            _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
            _gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
            _gl.EnableVertexAttribArray(0);

            _hasResultMesh = true;
        }
        else
        {
            _hasResultMesh = false;
        }

        _gl.BindVertexArray(0);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, 0);
    }

    //public void UpdateDateMesh(List<Telma.Vector2D> verticesBase, List<Telma.Vector2D> verticesRes, List<Telma.Vector3D> indices)
    //{
    //    if (_gl == null)
    //    {
    //        _pendingData = new MeshRenderData(verticesBase, verticesRes, indices);
    //        return;
    //    }

    //    if (verticesBase == null || indices == null || indices.Count == 0) return;

    //    uint[] elementIndices = new uint[indices.Count * 3];
    //    for (int i = 0; i < indices.Count; ++i)
    //    {
    //        elementIndices[3 * i]     = (uint)indices[i].X;
    //        elementIndices[3 * i + 1] = (uint)indices[i].Y;
    //        elementIndices[3 * i + 2] = (uint)indices[i].Z;
    //    }
    //    _indexCount = (uint)elementIndices.Length;

    //    _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
    //    _gl.BufferData<uint>(BufferTargetARB.ElementArrayBuffer, elementIndices, BufferUsageARB.StaticDraw);

    //    float[] points = new float[verticesBase.Count * 2];

    //    for (int i = 0; i < verticesBase.Count; ++i) {
    //        points[2 * i]     = (float)verticesBase[i].X;
    //        points[2 * i + 1] = (float)verticesBase[i].Y;
    //    }

    //    _gl.BindVertexArray(_vao1);
    //    _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo1);
    //    _gl.BufferData<float>(BufferTargetARB.ArrayBuffer, points, BufferUsageARB.StaticDraw);
    //    _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
    //    _gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
    //    _gl.EnableVertexAttribArray(0);

    //    if (verticesRes != null && verticesRes.Count == verticesBase.Count)
    //    {
    //        for (int i = 0; i < verticesRes.Count; ++i)
    //        {
    //            points[2 * i] = (float)verticesRes[i].X;
    //            points[2 * i + 1] = (float)verticesRes[i].Y;
    //        }

    //        _gl.BindVertexArray(_vao2);
    //        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo2);
    //        _gl.BufferData<float>(BufferTargetARB.ArrayBuffer, points, BufferUsageARB.StaticDraw);
    //        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
    //        _gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
    //        _gl.EnableVertexAttribArray(0);
    //        _hasResultMesh = true;
    //    }
    //    else
    //    {
    //        _hasResultMesh = false;
    //    }

    //    _gl.BindVertexArray(0);
    //    _gl.BindBuffer(BufferTargetARB.ArrayBuffer, 0);

    //    RequestNextFrameRendering();
    //}

    protected override void OnOpenGlInit(GlInterface glInterface)
    {
        base.OnOpenGlInit(glInterface);

        _gl = GL.GetApi(glInterface.GetProcAddress);
        _gl.ClearColor(1.0f, 1.0f, 1.0f, 1.0f);

        uint vertexShader = CompileShader(ShaderType.VertexShader, VertexShaderSource);
        uint fragShaderBase = CompileShader(ShaderType.FragmentShader, FragmentShaderSourceBase);
        uint fragShaderResult = CompileShader(ShaderType.FragmentShader, FragmentShaderSourceResult);

        _shaderProgramBase = _gl.CreateProgram();
        _gl.AttachShader(_shaderProgramBase, vertexShader);
        _gl.AttachShader(_shaderProgramBase, fragShaderBase);
        _gl.LinkProgram(_shaderProgramBase);

        
        _shaderProgramResult = _gl.CreateProgram();
        _gl.AttachShader(_shaderProgramResult, vertexShader);
        _gl.AttachShader(_shaderProgramResult, fragShaderResult);
        _gl.LinkProgram(_shaderProgramResult);

        _gl.DeleteShader(vertexShader);
        _gl.DeleteShader(fragShaderBase);
        _gl.DeleteShader(fragShaderResult);

        _vao1 = _gl.GenVertexArray();
        _vao2 = _gl.GenVertexArray();
        _vbo1 = _gl.GenBuffer();
        _vbo2 = _gl.GenBuffer();
        _ebo = _gl.GenBuffer();

        _gl.Enable(EnableCap.Blend);
        _gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        if (_pendingData != null)
        {
            UpdateDateMesh(_pendingData.VerticesBase, _pendingData.VerticesRes, _pendingData.Indices);
            _pendingData = null;
        }
    }

    protected override void OnOpenGlRender(GlInterface glInterface, int fb)
    {
        if (_gl == null) return;

        if (_needsMeshUpdate && _pendingData != null)
        {
            UploadMeshToGpu(_pendingData);
            _needsMeshUpdate = false;
        }

        _gl.Viewport(0, 0, (uint)Bounds.Width, (uint)Bounds.Height);
        _gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        if (_indexCount == 0) return;

        if (_hasResultMesh)
        {
            _gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Fill);
            _gl.UseProgram(_shaderProgramResult);
            ApplyTransformUniforms(_shaderProgramResult);
            _gl.BindVertexArray(_vao2);
            _gl.DrawElements(PrimitiveType.Triangles, _indexCount, DrawElementsType.UnsignedInt, ReadOnlySpan<uint>.Empty);
        }

        _gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Line);
        _gl.UseProgram(_shaderProgramBase);
        ApplyTransformUniforms(_shaderProgramBase);
        _gl.BindVertexArray(_vao1);
        _gl.DrawElements(PrimitiveType.Triangles, _indexCount, DrawElementsType.UnsignedInt, ReadOnlySpan<uint>.Empty);

        _gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Fill);
        _gl.BindVertexArray(0);
    }

    protected override void OnOpenGlDeinit(GlInterface glInterface)
    {
        if (_gl != null)
        {
            _gl.DeleteVertexArray(_vao1);
            _gl.DeleteVertexArray(_vao2);
            _gl.DeleteBuffer(_vbo1);
            _gl.DeleteBuffer(_vbo2);
            _gl.DeleteProgram(_shaderProgramBase);
            _gl.DeleteProgram(_shaderProgramResult);
            _gl.DeleteBuffer(_ebo);
            _gl.Dispose();
        }
        base.OnOpenGlDeinit(glInterface);
    }
}