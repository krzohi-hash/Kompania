using System.Numerics;

namespace Kompania.Core.Input;

public readonly record struct TouchContact(int Id, Vector2 Position);
public readonly record struct PointerFrame(Vector2 Position, int Buttons, int Click);

public sealed class TouchPointer(GameViewport viewport)
{
    private enum Gesture { None, Pending, Drag, Right, Pinch, Ignored }
    private Gesture gesture;
    private int primaryId;
    private Vector2 start;
    private Vector2 position;
    private Vector2 previousCenter;
    private float previousDistance;
    private TimeSpan began;

    public PointerFrame Update(IReadOnlyList<TouchContact> contacts, TimeSpan now, float density)
    {
        if (!float.IsFinite(density) || density <= 0)
            throw new ArgumentOutOfRangeException(nameof(density));
        if (contacts.Count == 0)
        {
            var tap = gesture == Gesture.Pending;
            gesture = Gesture.None;
            return new(position, tap ? 1 : 0, tap ? 1 : 0);
        }

        if (gesture == Gesture.Ignored)
            return new(position, 0, 0);

        if (gesture == Gesture.None)
        {
            primaryId = contacts[0].Id;
            start = contacts[0].Position;
            began = now;
            if (!viewport.TryToLogical(start, out position))
            {
                gesture = Gesture.Ignored;
                return new(position, 0, 0);
            }
            gesture = Gesture.Pending;
        }

        if (contacts.Count >= 2)
        {
            var a = contacts[0].Position;
            var b = contacts[1].Position;
            var center = (a + b) / 2;
            var distance = Vector2.Distance(a, b);
            if (gesture == Gesture.Pinch && previousDistance > 0 && distance > 0)
                viewport.Pinch(distance / previousDistance, previousCenter, center);
            gesture = Gesture.Pinch;
            previousDistance = distance;
            previousCenter = center;
            return new(position, 0, 0);
        }

        if (gesture == Gesture.Pinch)
            return new(position, 0, 0); // Suppress a tap when the second finger lifts first.
        if (contacts[0].Id != primaryId)
        {
            gesture = Gesture.Ignored;
            return new(position, 0, 0);
        }

        var physical = contacts[0].Position;
        if (!viewport.TryToLogical(physical, out var logical))
        {
            gesture = Gesture.Ignored;
            return new(position, 0, 0);
        }
        position = logical;
        if (gesture == Gesture.Pending && Vector2.Distance(start, physical) >= 12 * density)
        {
            gesture = Gesture.Drag;
            return new(position, 2, 0);
        }
        if (gesture == Gesture.Pending && now - began >= TimeSpan.FromMilliseconds(500))
        {
            gesture = Gesture.Right;
            return new(position, 2, 2);
        }
        return new(position, gesture is Gesture.Right or Gesture.Drag ? 2 : 0, 0);
    }

    public void Cancel() => gesture = Gesture.None;
    public void CancelUntilReleased() => gesture = Gesture.Ignored;
}
