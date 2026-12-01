using Silk.NET.Maths;
using Silk.NET.OpenGL;
using SkiaSharp;
using System;
using System.IO;
using System.Linq;

namespace TRW.Games.Pong
{
    internal static class GLHelper
    {

        internal const string vertexShaderSrc = @"#version 330 core
layout (location = 0) in vec2 inPosition;
layout (location = 1) in vec2 inTexCoord;

uniform vec2 uScreenSize;
uniform vec2 uPosition;
uniform vec2 uSize;

out vec2 texCoord;

void main()
{
    vec2 position = uPosition + inPosition * uSize;
    vec2 ndc = position / uScreenSize * 2.0 - 1.0;

    gl_Position = vec4(ndc, 0.0, 1.0);
    texCoord = inTexCoord;
}";

        internal const string fragmentShaderSrc = @"#version 330 core
in vec2 texCoord;

uniform sampler2D uTexture;
uniform vec3 uColor;
uniform int uUseTexture;

out vec4 FragColor;

void main()
{
    if (uUseTexture == 1)
    {
        FragColor = texture(uTexture, texCoord);
    }
    else
    {
        FragColor = vec4(uColor, 1.0);
    }
}";

        internal static uint CreateShaderProgram(GL gl)
        {
            uint programs = 0;

            uint vertexShader = gl.CreateShader(ShaderType.VertexShader);
            gl.ShaderSource(vertexShader, vertexShaderSrc);
            gl.CompileShader(vertexShader);

            gl.GetShader(vertexShader, ShaderParameterName.CompileStatus, out int vertexCompileStatus);
            if (vertexCompileStatus == 0)
            {
                string infoLog = gl.GetShaderInfoLog(vertexShader);
                Console.WriteLine($"Vertex shader compilation failed: {infoLog}");
            }
            else
            {
                Console.WriteLine("Vertex shader compiled successfully");
            }

            uint fragmentShader = gl.CreateShader(ShaderType.FragmentShader);
            gl.ShaderSource(fragmentShader, fragmentShaderSrc);
            gl.CompileShader(fragmentShader);

            gl.GetShader(fragmentShader, ShaderParameterName.CompileStatus, out int fragmentCompileStatus);
            if (fragmentCompileStatus == 0)
            {
                string infoLog = gl.GetShaderInfoLog(fragmentShader);
                Console.WriteLine($"Fragment shader compilation failed: {infoLog}");
            }

            programs = gl.CreateProgram();
            gl.AttachShader(programs, vertexShader);
            gl.AttachShader(programs, fragmentShader);
            gl.LinkProgram(programs);

            gl.GetProgram(programs, ProgramPropertyARB.LinkStatus, out int linkStatus);
            if (linkStatus == 0)
            {
                string infoLog = gl.GetProgramInfoLog(programs);
                Console.WriteLine($"Shader program linking failed: {infoLog}");
            }

            // Check for attribute location
            int inPositionLoc = gl.GetAttribLocation(programs, "inPosition");
            Console.WriteLine($"Shader attribute 'inPosition' location: {inPositionLoc}");

            gl.DetachShader(programs, vertexShader);
            gl.DetachShader(programs, fragmentShader);
            gl.DeleteShader(vertexShader);
            gl.DeleteShader(fragmentShader);

            return programs;
        }

        internal static unsafe uint CreateQuadVao(GL gl, float[] quadVertices, uint[] quadIndices)
        {
            uint vao = gl.GenVertexArray();
            gl.BindVertexArray(vao);

            uint vbo = gl.GenBuffer();
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);

            fixed (void* vertices = &quadVertices[0])
            {
                gl.BufferData(
                    BufferTargetARB.ArrayBuffer,
                    (nuint)(quadVertices.Length * sizeof(float)),
                    vertices,
                    BufferUsageARB.StaticDraw);
            }

            gl.VertexAttribPointer(
                0,
                2,
                VertexAttribPointerType.Float,
                false,
                2 * sizeof(float),
                null);
            gl.EnableVertexAttribArray(0);

            gl.BindVertexArray(0);
            return vao;
        }

        internal static void DrawQuad(GL gl, uint shaderProgram, uint vao, float x, float y, float width, float height, (float R, float G, float B) color, (float Width, float Height) windowSize)
        {
            gl.UseProgram(shaderProgram);

            int screenSizeLoc = gl.GetUniformLocation(shaderProgram, "uScreenSize");
            int positionLoc = gl.GetUniformLocation(shaderProgram, "uPosition");
            int sizeLoc = gl.GetUniformLocation(shaderProgram, "uSize");
            int colorLoc = gl.GetUniformLocation(shaderProgram, "uColor");
            int useTextureLoc = gl.GetUniformLocation(shaderProgram, "uUseTexture");
            if (useTextureLoc >= 0)
            {
                gl.Uniform1(useTextureLoc, 0);
            }

            Console.WriteLine(
                $"DrawQuad uniforms: screen={screenSizeLoc}, position={positionLoc}, " +
                $"size={sizeLoc}, color={colorLoc}");

            gl.Uniform2(screenSizeLoc, windowSize.Width, windowSize.Height);
            gl.Uniform2(positionLoc, x, y);
            gl.Uniform2(sizeLoc, width, height);
            gl.Uniform3(colorLoc, color.R, color.G, color.B);

            gl.Disable(EnableCap.ScissorTest);
            gl.Disable(EnableCap.StencilTest);
            gl.Disable(EnableCap.DepthTest);

            gl.BindVertexArray(vao);
            gl.DrawArrays(PrimitiveType.TriangleFan, 0, 4);
            gl.BindVertexArray(0);

            LogGlError(gl, "DrawQuad");
        }

        internal static unsafe void DrawText(GL gl, uint shaderProgram, string text, float maxWidth, float maxHeight, (float Width, float Height) windowSize)
        {
            DrawText(gl, shaderProgram, text, "Verdana", 24f, 0f, 0f, (1f, 1f, 1f), maxWidth, maxHeight, windowSize);
        }

        /// <summary>
        /// Renders text
        /// </summary>
        /// <param name="gl"></param>
        /// <param name="shaderProgram"></param>
        /// <param name="text"></param>
        /// <param name="font">Must be recognized FontFamily name</param>
        /// <param name="fontSize"></param>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="color"></param>
        /// <param name="maxWidth"></param>
        /// <param name="maxHeight"></param>
        /// <param name="windowSize"></param>
        internal static unsafe void DrawText(GL gl, uint shaderProgram, string text, string font, float fontSize, float x, float y, (float R, float G, float B) color, float maxWidth, float maxHeight, (float Width, float Height) windowSize)
        {
            bool fontTypeExists = SKFontManager.Default.FontFamilies.Contains(font);
            using SKTypeface typeface =
                fontTypeExists ? SKTypeface.FromFamilyName(font) : SKTypeface.Default;
            using SKFont fontObj = new SKFont(typeface, fontSize);
            using SKPaint paint = new SKPaint
            {
                IsAntialias = true,
                Color = new SKColor(
                    (byte)(color.R * 255),
                    (byte)(color.G * 255),
                    (byte)(color.B * 255),
                    255)
            };

            fontObj.MeasureText(text, out SKRect bounds, paint);

            if (bounds.Width > maxWidth || bounds.Height > maxHeight)
            {
                float scale = Math.Min(
                    maxWidth / Math.Max(bounds.Width, 1f),
                    maxHeight / Math.Max(bounds.Height, 1f));

                fontSize *= scale;
            }

            using SKFont scaledFont = new SKFont(typeface, fontSize);
            scaledFont.MeasureText(text, out bounds, paint);

            int bitmapWidth = Math.Max(1, (int)Math.Ceiling(bounds.Width));
            int bitmapHeight = Math.Max(1, (int)Math.Ceiling(bounds.Height));

            using SKBitmap bitmap = new SKBitmap(
                bitmapWidth,
                bitmapHeight,
                SKColorType.Bgra8888,
                SKAlphaType.Unpremul);

            using SKCanvas canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            canvas.DrawText(
                text,
                -bounds.Left,
                -bounds.Top,
                SKTextAlign.Left,
                scaledFont,
                paint);

            uint texture = gl.GenTexture();
            gl.ActiveTexture(TextureUnit.Texture0);
            gl.BindTexture(TextureTarget.Texture2D, texture);

            gl.PixelStore(PixelStoreParameter.UnpackAlignment, 1);
            gl.TexImage2D(
                TextureTarget.Texture2D,
                0,
                InternalFormat.Rgba,
                (uint)bitmap.Width,
                (uint)bitmap.Height,
                0,
                PixelFormat.Bgra,
                PixelType.UnsignedByte,
                (void*)bitmap.GetPixels());

            gl.TexParameter(TextureTarget.Texture2D,
                TextureParameterName.TextureMinFilter,
                (int)TextureMinFilter.Linear);
            gl.TexParameter(TextureTarget.Texture2D,
                TextureParameterName.TextureMagFilter,
                (int)TextureMagFilter.Linear);
            gl.TexParameter(TextureTarget.Texture2D,
                TextureParameterName.TextureWrapS,
                (int)TextureWrapMode.ClampToEdge);
            gl.TexParameter(TextureTarget.Texture2D,
                TextureParameterName.TextureWrapT,
                (int)TextureWrapMode.ClampToEdge);

            gl.UseProgram(shaderProgram);

            gl.Uniform2(
                gl.GetUniformLocation(shaderProgram, "uScreenSize"),
                windowSize.Width,
                windowSize.Height);

            gl.Uniform2(
                gl.GetUniformLocation(shaderProgram, "uPosition"),
                x - bitmap.Width / 2f,
                y - bitmap.Height / 2f);

            gl.Uniform2(
                gl.GetUniformLocation(shaderProgram, "uSize"),
                bitmap.Width,
                bitmap.Height);

            gl.Uniform3(
                gl.GetUniformLocation(shaderProgram, "uColor"),
                color.R,
                color.G,
                color.B);

            gl.Uniform1(
                gl.GetUniformLocation(shaderProgram, "uTexture"),
                0);

            gl.Uniform1(
                gl.GetUniformLocation(shaderProgram, "uUseTexture"),
                1);

            float[] quadVertices =
            {
        0f, 0f, 0f, 0f,
        bitmap.Width, 0f, 1f, 0f,
        bitmap.Width, bitmap.Height, 1f, 1f,
        0f, bitmap.Height, 0f, 1f
    };

            uint vao = gl.GenVertexArray();
            uint vbo = gl.GenBuffer();

            gl.BindVertexArray(vao);
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);

            fixed (float* vertices = &quadVertices[0])
            {
                gl.BufferData(
                    BufferTargetARB.ArrayBuffer,
                    (nuint)(quadVertices.Length * sizeof(float)),
                    vertices,
                    BufferUsageARB.DynamicDraw);
            }

            gl.VertexAttribPointer(
                0,
                2,
                VertexAttribPointerType.Float,
                false,
                4 * sizeof(float),
                (void*)0);

            gl.VertexAttribPointer(
                1,
                2,
                VertexAttribPointerType.Float,
                false,
                4 * sizeof(float),
                (void*)(2 * sizeof(float)));

            gl.EnableVertexAttribArray(0);
            gl.EnableVertexAttribArray(1);

            gl.Enable(EnableCap.Blend);
            gl.BlendFunc(
                BlendingFactor.SrcAlpha,
                BlendingFactor.OneMinusSrcAlpha);

            gl.DrawArrays(PrimitiveType.TriangleFan, 0, 4);

            gl.Disable(EnableCap.Blend);
            gl.BindVertexArray(0);
            gl.BindTexture(TextureTarget.Texture2D, 0);

            gl.DeleteBuffer(vbo);
            gl.DeleteVertexArray(vao);
            gl.DeleteTexture(texture);

            LogGlError(gl, "DrawText");
        }

        internal static void LogGlError(GL gl, string context)
        {
            var error = gl.GetError();
            if (error != GLEnum.NoError)
            {
                Console.WriteLine($"OpenGL error in {context}: {error}");
            }
        }

        internal static void LogGlInfo(GL gl, uint shaderProgram, string context, uint screenSizeLoc, uint positionLoc, uint sizeLoc, uint colorLoc)
        {
            gl.GetProgramInfoLog(shaderProgram, out string programInfoLog);
            gl.GetShaderInfoLog(shaderProgram, out string shaderInfoLog);
            Console.WriteLine($"OpenGL Info Log for {context}:");
            Console.WriteLine($"\tProgram Info: {programInfoLog}");
            Console.WriteLine($"\tShader Info: {shaderInfoLog}");

        }
    }
}
