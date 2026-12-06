using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Avalonia.Rendering;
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
    List<Telma.Vector3D> Indices,
    List<double>? Displacements,
    List<double>? Stresses
);

public class WindowOpenGL : OpenGlControlBase, ICustomHitTest
{
    private GL? _gl;
    private uint _shaderProgramBase;
    private uint _shaderProgramResult;
    private uint _shaderProgramGrid;
    private uint _gridVao;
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
    private bool _isDragging = false;
    private Point _lastMousePosition;

    private float _minDisp, _maxDisp;
    private float _minStress, _maxStress;

    public static readonly StyledProperty<MeshRenderData?> MeshDataProperty =
        AvaloniaProperty.Register<WindowOpenGL, MeshRenderData?>(nameof(MeshData));
    public MeshRenderData? MeshData
    {
        get => GetValue(MeshDataProperty);
        set => SetValue(MeshDataProperty, value);
    }

    public static readonly StyledProperty<int> ColorModeProperty =
        AvaloniaProperty.Register<WindowOpenGL, int>(nameof(ColorMode), defaultValue: 0);
    public static readonly StyledProperty<string> CursorCoordsProperty =
        AvaloniaProperty.Register<WindowOpenGL, string>(nameof(CursorCoords), defaultValue: "X: 0.000, Y: 0.000");

    public string CursorCoords
    {
        get => GetValue(CursorCoordsProperty);
        set => SetValue(CursorCoordsProperty, value);
    }

    public int ColorMode
    {
        get => GetValue(ColorModeProperty);
        set => SetValue(ColorModeProperty, value);
    }

    public static readonly StyledProperty<Canvas?> LabelsCanvasProperty =
        AvaloniaProperty.Register<WindowOpenGL, Canvas?>(nameof(LabelsCanvas));

    public Canvas? LabelsCanvas
    {
        get => GetValue(LabelsCanvasProperty);
        set => SetValue(LabelsCanvasProperty, value);
    }

    private void UpdateAxisLabels(float gridStep)
    {
        if (LabelsCanvas == null || Bounds.Width <= 0 || Bounds.Height <= 0) return;

        LabelsCanvas.Children.Clear();

        double width = Bounds.Width;
        double height = Bounds.Height;

        float minWorldX = -1.0f / _scale + _centerX;
        float maxWorldX = 1.0f / _scale + _centerX;
        float minWorldY = -1.0f / _scale + _centerY;
        float maxWorldY = 1.0f / _scale + _centerY;

        float firstX = MathF.Floor(minWorldX / gridStep) * gridStep;
        for (float x = firstX; x <= maxWorldX; x += gridStep)
        {
            float ndcX = (x - _centerX) * _scale;
            double screenX = (ndcX + 1.0) * 0.5 * width;

            if (screenX < 35 || screenX > width - 25) continue;

            var label = CreateAxisLabel(x);
            Canvas.SetLeft(label, screenX + 3);
            Canvas.SetTop(label, height - 20);
            LabelsCanvas.Children.Add(label);
        }

        float firstY = MathF.Floor(minWorldY / gridStep) * gridStep;
        for (float y = firstY; y <= maxWorldY; y += gridStep)
        {
            float ndcY = (y - _centerY) * _scale;
            double screenY = (1.0 - ndcY) * 0.5 * height;

            if (screenY < 10 || screenY > height - 30) continue;

            var label = CreateAxisLabel(y);
            Canvas.SetLeft(label, 5);
            Canvas.SetTop(label, screenY - 14);
            LabelsCanvas.Children.Add(label);
        }
    }

    private static TextBlock CreateAxisLabel(float value)
    {
        if (MathF.Abs(value) < 1e-6f) value = 0f;

        return new TextBlock
        {
            Text = value.ToString("G4"),
            FontSize = 11,
            Foreground = new SolidColorBrush(Color.FromRgb(80, 80, 80)),
            Background = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255)),
            Padding = new Thickness(2, 0)
        };
    }

    #region Shaders
    private const string VertexShaderSourceBase = """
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
            FragColor = vec4(0.6f, 0.6f, 0.6f, 0.4f);
        }
        """;
    private const string VertexShaderSourceResult = """
        #version 330 core
        layout (location = 0) in vec2 aPos;
        layout (location = 1) in float aDisp;
        layout (location = 2) in float aStress;

        uniform vec2 uCenter;
        uniform float uScale;

        out float vDisp;
        out float vStress;

        void main()
        {
            vec2 normalizedPos = (aPos - uCenter) * uScale;
            gl_Position = vec4(normalizedPos, 0.0, 1.0);
            vDisp = aDisp;
            vStress = aStress;
        }
        """;
    private const string FragmentShaderSourceResult = """
        #version 330 core
        in float vDisp;
        in float vStress;

        uniform int uMode;
        uniform float uMinDisp;
        uniform float uMaxDisp;
        uniform float uMinStress;
        uniform float uMaxStress;

        out vec4 FragColor;

        // цвета: Синий -> Голубой -> Зеленый -> Желтый -> Красный
        vec3 jetColorMap(float t)
        {
            t = clamp(t, 0.0, 1.0);
            float r = clamp(1.5 - abs(4.0 * t - 3.0), 0.0, 1.0);
            float g = clamp(1.5 - abs(4.0 * t - 2.0), 0.0, 1.0);
            float b = clamp(1.5 - abs(4.0 * t - 1.0), 0.0, 1.0);
            return vec3(r, g, b);
        }

        void main()
        {
            float val = (uMode == 0) ? vDisp : vStress;
            float minV = (uMode == 0) ? uMinDisp : uMinStress;
            float maxV = (uMode == 0) ? uMaxDisp : uMaxStress;

            float range = maxV - minV;
            float t = (range > 1e-12) ? (val - minV) / range : 0.0;

            FragColor = vec4(jetColorMap(t), 0.85);
        }
        """;

    private const string VertexShaderSourceGrid = """
        #version 330 core
        out vec2 vWorldPos;

        uniform vec2 uCenter;
        uniform float uScale;

        void main()
        {
            vec2 pos = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2) - 1.0;
            gl_Position = vec4(pos, 0.0, 1.0);
            
            vWorldPos = pos / uScale + uCenter;
        }
        """;

    private const string FragmentShaderSourceGrid = """
        #version 330 core
        in vec2 vWorldPos;
        out vec4 FragColor;

        uniform float uGridStep;

        void main()
        {
            vec2 coord = vWorldPos / uGridStep;
            vec2 grid = abs(fract(coord - 0.5) - 0.5) / fwidth(coord);
            float line = min(grid.x, grid.y);
            float alpha = 1.0 - min(line, 1.0);

            vec2 axis = abs(vWorldPos) / fwidth(vWorldPos);
            float axisLine = min(axis.x, axis.y);
            float axisAlpha = 1.0 - min(axisLine, 1.0);

            if (axisAlpha > 0.1)
                FragColor = vec4(0.3, 0.3, 0.3, axisAlpha * 0.8);
            else if (alpha > 0.05)
                FragColor = vec4(0.8, 0.8, 0.8, alpha * 0.6);
            else
                discard;
        }
        """;
    #endregion

    static WindowOpenGL()
    {
        MeshDataProperty.Changed.AddClassHandler<WindowOpenGL>((control, e) =>
        {
            if (e.NewValue is MeshRenderData data)
            {
                control.UpdateDateMesh(data.VerticesBase, data.VerticesRes, data.Indices, data.Displacements, data.Stresses);
            }
        });
        ColorModeProperty.Changed.AddClassHandler<WindowOpenGL>((control, _) =>
        {
            control.RequestNextFrameRendering();
        });
    }
    public WindowOpenGL()
    {
        ClipToBounds = true;
    }

    public bool HitTest(Point point) => Bounds.Contains(point);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetCurrentPoint(this);

        if (point.Properties.IsLeftButtonPressed || point.Properties.IsMiddleButtonPressed)
        {
            _isDragging = true;
            _lastMousePosition = point.Position;
            e.Pointer.Capture(this);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        var pos = e.GetPosition(this);
        if (Bounds.Width > 0 && Bounds.Height > 0)
        {
            float ndcX = (float)(pos.X / Bounds.Width) * 2.0f - 1.0f;
            float ndcY = 1.0f - (float)(pos.Y / Bounds.Height) * 2.0f;
            float worldX = ndcX / _scale + _centerX;
            float worldY = ndcY / _scale + _centerY;
            CursorCoords = $"X: {worldX:F3}  |  Y: {worldY:F3}";
        }

        if (!_isDragging || Bounds.Width <= 0 || Bounds.Height <= 0) return;

        var currentPos = e.GetPosition(this);
        var delta = currentPos - _lastMousePosition;
        _lastMousePosition = currentPos;

        float dx = (float)(delta.X / Bounds.Width) * 2.0f / _scale;
        float dy = (float)(delta.Y / Bounds.Height) * 2.0f / _scale;

        _centerX -= dx;
        _centerY += dy;

        RequestNextFrameRendering();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_isDragging)
        {
            _isDragging = false;
            e.Pointer.Capture(null);
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (Bounds.Width <= 0 || Bounds.Height <= 0) return;

        float zoomFactor = e.Delta.Y > 0 ? 1.15f : (1.0f / 1.15f);

        var mousePos = e.GetPosition(this);

        float ndcX = (float)(mousePos.X / Bounds.Width) * 2.0f - 1.0f;
        float ndcY = 1.0f - (float)(mousePos.Y / Bounds.Height) * 2.0f;

        float worldXBefore = ndcX / _scale + _centerX;
        float worldYBefore = ndcY / _scale + _centerY;

        _scale *= zoomFactor;

        _centerX = worldXBefore - ndcX / _scale;
        _centerY = worldYBefore - ndcY / _scale;

        RequestNextFrameRendering();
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

    public void UpdateDateMesh(
        List<Vector2D> verticesBase, 
        List<Vector2D>? verticesRes, 
        List<Telma.Vector3D> indices, 
        List<double>? Displacements, 
        List<double>? Stresses
        )
    {
        if (verticesBase == null || indices == null || indices.Count == 0) return;

        _pendingData = new MeshRenderData(verticesBase, verticesRes, indices, Displacements, Stresses);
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
            float[] resData = new float[data.VerticesRes!.Count * 4];
            _minDisp = float.MaxValue; _maxDisp = float.MinValue;
            _minStress = float.MaxValue; _maxStress = float.MinValue;

            for (int i = 0; i < data.VerticesRes.Count; ++i)
            {
                float d = (data.Displacements != null && i < data.Displacements.Count) ? (float)data.Displacements[i] : 0f;
                float s = (data.Stresses != null && i < data.Stresses.Count) ? (float)data.Stresses[i] : 0f;

                if (d < _minDisp) _minDisp = d;
                if (d > _maxDisp) _maxDisp = d;
                if (s < _minStress) _minStress = s;
                if (s > _maxStress) _maxStress = s;

                resData[4 * i] = (float)data.VerticesRes[i].X;
                resData[4 * i + 1] = (float)data.VerticesRes[i].Y;
                resData[4 * i + 2] = d;
                resData[4 * i + 3] = s;
            }

            _gl.BindVertexArray(_vao2);
            _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo2);
            _gl.BufferData<float>(BufferTargetARB.ArrayBuffer, resData, BufferUsageARB.StaticDraw);
            _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);

            uint stride = 4 * sizeof(float);
            // location 0:
            _gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);
            _gl.EnableVertexAttribArray(0);
            // location 1:
            _gl.VertexAttribPointer(1, 1, VertexAttribPointerType.Float, false, stride, 2 * sizeof(float));
            _gl.EnableVertexAttribArray(1);
            // location 2:
            _gl.VertexAttribPointer(2, 1, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
            _gl.EnableVertexAttribArray(2);

            _hasResultMesh = true;
        }
        else
        {
            _hasResultMesh = false;
        }

        _gl.BindVertexArray(0);
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, 0);
    }

    protected override void OnOpenGlInit(GlInterface glInterface)
    {
        base.OnOpenGlInit(glInterface);

        _gl = GL.GetApi(glInterface.GetProcAddress);
        _gl.ClearColor(1.0f, 1.0f, 1.0f, 1.0f);

        uint vertexShaderBase   = CompileShader(ShaderType.VertexShader, VertexShaderSourceBase);
        uint fragShaderBase     = CompileShader(ShaderType.FragmentShader, FragmentShaderSourceBase);
        uint vertexShaderResult = CompileShader(ShaderType.VertexShader, VertexShaderSourceResult);
        uint fragShaderResult   = CompileShader(ShaderType.FragmentShader, FragmentShaderSourceResult);
        uint vertGrid = CompileShader(ShaderType.VertexShader, VertexShaderSourceGrid);
        uint fragGrid = CompileShader(ShaderType.FragmentShader, FragmentShaderSourceGrid);

        _shaderProgramGrid = _gl.CreateProgram();
        _gl.AttachShader(_shaderProgramGrid, vertGrid);
        _gl.AttachShader(_shaderProgramGrid, fragGrid);
        _gl.LinkProgram(_shaderProgramGrid);


        _gridVao = _gl.GenVertexArray();

        _shaderProgramBase = _gl.CreateProgram();
        _gl.AttachShader(_shaderProgramBase, vertexShaderBase);
        _gl.AttachShader(_shaderProgramBase, fragShaderBase);
        _gl.LinkProgram(_shaderProgramBase);
        
        _shaderProgramResult = _gl.CreateProgram();
        _gl.AttachShader(_shaderProgramResult, vertexShaderResult);
        _gl.AttachShader(_shaderProgramResult, fragShaderResult);
        _gl.LinkProgram(_shaderProgramResult);

        _gl.DeleteShader(vertexShaderBase);
        _gl.DeleteShader(fragShaderBase);
        _gl.DeleteShader(vertexShaderResult);
        _gl.DeleteShader(fragShaderResult);
        _gl.DeleteShader(vertGrid);
        _gl.DeleteShader(fragGrid);

        _vao1 = _gl.GenVertexArray();
        _vao2 = _gl.GenVertexArray();
        _vbo1 = _gl.GenBuffer();
        _vbo2 = _gl.GenBuffer();
        _ebo = _gl.GenBuffer();

        _gl.Enable(EnableCap.Blend);
        _gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        if (_pendingData != null)
        {
            UpdateDateMesh(_pendingData.VerticesBase, _pendingData.VerticesRes, _pendingData.Indices, _pendingData.Displacements, _pendingData.Stresses);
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

        #region Grid
        float rawStep = 0.25f / _scale;
        float magnitude = MathF.Pow(10.0f, MathF.Floor(MathF.Log10(rawStep)));
        float gridStep = magnitude;
        if (rawStep / magnitude >= 5.0f) gridStep *= 5.0f;
        else if (rawStep / magnitude >= 2.0f) gridStep *= 2.0f;

        Avalonia.Threading.Dispatcher.UIThread.Post(() => UpdateAxisLabels(gridStep));

        _gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Fill);
        _gl.UseProgram(_shaderProgramGrid);
        ApplyTransformUniforms(_shaderProgramGrid);
        _gl.Uniform1(_gl.GetUniformLocation(_shaderProgramGrid, "uGridStep"), gridStep);

        _gl.BindVertexArray(_gridVao);
        _gl.DrawArrays(PrimitiveType.TriangleStrip, 0, 4);
        #endregion

        if (_indexCount == 0) return;



        _gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Line);
        _gl.UseProgram(_shaderProgramBase);
        ApplyTransformUniforms(_shaderProgramBase);
        _gl.BindVertexArray(_vao1);
        _gl.DrawElements(PrimitiveType.Triangles, _indexCount, DrawElementsType.UnsignedInt, ReadOnlySpan<uint>.Empty);

        _gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Fill);
        _gl.BindVertexArray(0);


        if (_hasResultMesh)
        {
            _gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Fill);
            _gl.UseProgram(_shaderProgramResult);
            ApplyTransformUniforms(_shaderProgramResult);

            _gl.Uniform1(_gl.GetUniformLocation(_shaderProgramResult, "uMode"), ColorMode);
            _gl.Uniform1(_gl.GetUniformLocation(_shaderProgramResult, "uMinDisp"), _minDisp);
            _gl.Uniform1(_gl.GetUniformLocation(_shaderProgramResult, "uMaxDisp"), _maxDisp);
            _gl.Uniform1(_gl.GetUniformLocation(_shaderProgramResult, "uMinStress"), _minStress);
            _gl.Uniform1(_gl.GetUniformLocation(_shaderProgramResult, "uMaxStress"), _maxStress);

            _gl.BindVertexArray(_vao2);
            _gl.DrawElements(PrimitiveType.Triangles, _indexCount, DrawElementsType.UnsignedInt, ReadOnlySpan<uint>.Empty);

            _gl.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Line);
            _gl.UseProgram(_shaderProgramBase);
            ApplyTransformUniforms(_shaderProgramBase);
            _gl.DrawElements(PrimitiveType.Triangles, _indexCount, DrawElementsType.UnsignedInt, ReadOnlySpan<uint>.Empty);
        }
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
            _gl.DeleteProgram(_shaderProgramGrid);
            _gl.DeleteBuffer(_ebo);
            _gl.Dispose();
        }
        base.OnOpenGlDeinit(glInterface);
    }
}