using System.Runtime.InteropServices;
using SkiaSharp;
using TalkativeToon.Core.Models;
using TalkativeToon.Media.Models;

namespace TalkativeToon.Media.Effects;

/// <summary>
/// Renders a dangling accessory image using SkiaSharp into a padded transparent BGRA8888 frame:
/// - Solid mode: crisp rotation around the top-center anchor.
/// - Cloth mode: smooth 2D triangle-strip mesh bending along the Verlet chain nodes.
/// </summary>
public sealed class DanglingMeshRenderer
{
    public DecodedFrame Render(SKBitmap sourceBitmap, DanglingPhysicsSolver solver, DanglingPhysicsMode mode)
    {
        ArgumentNullException.ThrowIfNull(sourceBitmap);
        ArgumentNullException.ThrowIfNull(solver);

        int srcW = sourceBitmap.Width;
        int srcH = sourceBitmap.Height;

        // Provide generous horizontal swing padding around the top-center anchor
        int padX = Math.Max(srcW, (int)(srcH * 0.85));
        int padBottom = Math.Max(24, (int)(srcH * 0.25));
        int canvasW = srcW + padX * 2;
        int canvasH = srcH + padBottom;
        float anchorX = canvasW * 0.5f;
        float anchorY = 0f;

        var info = new SKImageInfo(canvasW, canvasH, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        if (mode == DanglingPhysicsMode.Solid || solver.Nodes.Length < 2)
        {
            RenderSolid(canvas, sourceBitmap, anchorX, anchorY, (float)solver.CurrentAngleDegrees);
        }
        else
        {
            RenderClothMesh(canvas, sourceBitmap, solver, anchorX, anchorY);
        }

        using var snapshot = surface.Snapshot();
        using var outBitmap = SKBitmap.FromImage(snapshot);
        var pixels = new byte[outBitmap.ByteCount];
        Marshal.Copy(outBitmap.GetPixels(), pixels, 0, pixels.Length);
        return new DecodedFrame(canvasW, canvasH, pixels, 16);
    }

    private static void RenderSolid(SKCanvas canvas, SKBitmap bitmap, float anchorX, float anchorY, float angleDegrees)
    {
        canvas.Save();
        canvas.Translate(anchorX, anchorY);
        canvas.RotateDegrees(-angleDegrees);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium };
        canvas.DrawBitmap(bitmap, -bitmap.Width * 0.5f, 0f, paint);
        canvas.Restore();
    }

    private static void RenderClothMesh(
        SKCanvas canvas,
        SKBitmap bitmap,
        DanglingPhysicsSolver solver,
        float anchorX,
        float anchorY)
    {
        var nodes = solver.Nodes;
        int count = nodes.Length;
        float halfWidth = bitmap.Width * 0.5f;
        float scaleToPixels = (float)(bitmap.Height / Math.Max(1.0, solver.ChainLength));

        var positions = new SKPoint[count * 2];
        var texCoords = new SKPoint[count * 2];

        for (int i = 0; i < count; i++)
        {
            float cx = anchorX + (float)nodes[i].X * scaleToPixels;
            float cy = anchorY + (float)nodes[i].Y * scaleToPixels;

            // Compute tangent along chain to derive perpendicular normal for cloth width
            double tx, ty;
            if (i == 0)
            {
                tx = nodes[1].X - nodes[0].X;
                ty = nodes[1].Y - nodes[0].Y;
            }
            else if (i == count - 1)
            {
                tx = nodes[i].X - nodes[i - 1].X;
                ty = nodes[i].Y - nodes[i - 1].Y;
            }
            else
            {
                tx = nodes[i + 1].X - nodes[i - 1].X;
                ty = nodes[i + 1].Y - nodes[i - 1].Y;
            }

            double len = Math.Sqrt(tx * tx + ty * ty);
            if (len < 1e-5)
            {
                tx = 0;
                ty = 1;
            }
            else
            {
                tx /= len;
                ty /= len;
            }

            // Perpendicular normal pointing right (for downward tangent (0,1), normal is (1,0))
            float nx = (float)ty;
            float ny = (float)-tx;

            float v = ((float)i / (count - 1)) * bitmap.Height;

            positions[i * 2] = new SKPoint(cx - nx * halfWidth, cy - ny * halfWidth);
            positions[i * 2 + 1] = new SKPoint(cx + nx * halfWidth, cy + ny * halfWidth);

            texCoords[i * 2] = new SKPoint(0, v);
            texCoords[i * 2 + 1] = new SKPoint(bitmap.Width, v);
        }

        using var shader = SKShader.CreateBitmap(bitmap, SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);
        using var paint = new SKPaint
        {
            Shader = shader,
            IsAntialias = true,
            FilterQuality = SKFilterQuality.Medium
        };

        canvas.DrawVertices(SKVertexMode.TriangleStrip, positions, texCoords, null, paint);
    }
}
