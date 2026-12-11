using System.Numerics;

namespace Kompania.Core.Input;

public sealed class GameViewport
{
    public const int LogicalWidth = 640;
    public const int LogicalHeight = 520;
    public float Scale { get; private set; } = 1;
    public Vector2 Offset { get; private set; }
    public Vector2 Camera { get; private set; }
    public float Zoom { get; private set; } = 1;
    private Vector2 surface = new(LogicalWidth, LogicalHeight);

    public void Resize(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        surface = new(width, height);
        Scale = Math.Min(width / (float)LogicalWidth, height / (float)LogicalHeight);
        Offset = (surface - new Vector2(LogicalWidth, LogicalHeight) * Scale) / 2;
        ClampCamera();
    }

    public bool TryToLogical(Vector2 point, out Vector2 logical)
    {
        var local = (point - Offset) / Scale;
        logical = Camera + local / Zoom;
        return local.X >= 0 && local.Y >= 0 &&
               local.X < LogicalWidth && local.Y < LogicalHeight;
    }

    public Vector2 ToPhysical(Vector2 logical) => Offset + (logical - Camera) * Scale * Zoom;

    public void Pinch(float ratio, Vector2 previousCenter, Vector2 center)
    {
        if (!float.IsFinite(ratio) || ratio <= 0)
            throw new ArgumentOutOfRangeException(nameof(ratio));
        if (!TryToLogical(previousCenter, out var anchor))
            return;
        Zoom = Math.Clamp(Zoom * ratio, 1, 3);
        Camera = anchor - (center - Offset) / (Scale * Zoom);
        ClampCamera();
    }

    private void ClampCamera()
    {
        Camera = Vector2.Clamp(Camera, Vector2.Zero,
            new Vector2(LogicalWidth, LogicalHeight) * (1 - 1 / Zoom));
    }
}
