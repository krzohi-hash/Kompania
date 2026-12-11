using System.Numerics;
using Kompania.Core.Input;
using Xunit;

namespace Kompania.Core.Tests;

public sealed class TouchPointerTests
{
    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1600)]
    [InlineData(640, 520)]
    public void AspectFitAndInversePreserveLogicalCoordinates(int width, int height)
    {
        var viewport = new GameViewport();
        viewport.Resize(width, height);
        foreach (var point in new[]
        {
            Vector2.Zero, new Vector2(639, 0), new Vector2(0, 519),
            new Vector2(639, 519), new Vector2(320, 260)
        })
        {
            Assert.True(viewport.TryToLogical(viewport.ToPhysical(point), out var actual));
            Assert.True(Vector2.Distance(point, actual) < 0.001f);
        }
        Assert.False(viewport.TryToLogical(viewport.Offset - Vector2.One, out _));
        Assert.False(viewport.TryToLogical(viewport.Offset + new Vector2(640, 520) * viewport.Scale, out _));
    }

    [Fact]
    public void TapEmitsLeftOnlyOnReleaseAndOnlyOnce()
    {
        var pointer = new TouchPointer(new GameViewport());
        Assert.Equal(0, pointer.Update([new(1, new(100, 100))], TimeSpan.Zero, 1).Click);
        var released = pointer.Update([], TimeSpan.FromMilliseconds(100), 1);
        Assert.Equal(1, released.Click);
        Assert.Equal(1, released.Buttons);
        Assert.Equal(0, pointer.Update([], TimeSpan.FromMilliseconds(120), 1).Buttons);
        Assert.Equal(0, pointer.Update([], TimeSpan.FromMilliseconds(140), 1).Click);
    }

    [Fact]
    public void LongPressEmitsRightWithoutPrecedingLeftClick()
    {
        var pointer = new TouchPointer(new GameViewport());
        TouchContact[] down = [new(1, new(100, 100))];
        Assert.Equal(0, pointer.Update(down, TimeSpan.Zero, 1).Click);
        Assert.Equal(0, pointer.Update(down, TimeSpan.FromMilliseconds(499), 1).Buttons);
        Assert.Equal(2, pointer.Update(down, TimeSpan.FromMilliseconds(500), 1).Click);
        var held = pointer.Update(down, TimeSpan.FromMilliseconds(700), 1);
        Assert.Equal(2, held.Buttons);
        Assert.Equal(0, held.Click);
        Assert.Equal(0, pointer.Update([], TimeSpan.FromMilliseconds(800), 1).Click);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void DragUsesDpiThresholdAndHoldsLegacyMapScroll(float density)
    {
        var pointer = new TouchPointer(new GameViewport());
        pointer.Update([new(1, new(100, 100))], TimeSpan.Zero, density);
        Assert.Equal(0, pointer.Update([new(1, new(100 + 11 * density, 100))],
            TimeSpan.FromMilliseconds(100), density).Buttons);
        var drag = pointer.Update([new(1, new(100 + 13 * density, 100))],
            TimeSpan.FromMilliseconds(200), density);
        Assert.Equal(2, drag.Buttons);
        Assert.Equal(0, drag.Click);
        Assert.Equal(0, pointer.Update([], TimeSpan.FromMilliseconds(300), density).Click);
    }

    [Fact]
    public void PinchAnchorsZoomAndDoesNotEmitMouseClicksOnStaggeredRelease()
    {
        var viewport = new GameViewport();
        var pointer = new TouchPointer(viewport);
        pointer.Update([new(1, new(220, 260))], TimeSpan.Zero, 1);
        pointer.Update([new(1, new(220, 260)), new(2, new(420, 260))],
            TimeSpan.FromMilliseconds(100), 1);
        var pinch = pointer.Update([new(1, new(120, 260)), new(2, new(520, 260))],
            TimeSpan.FromMilliseconds(200), 1);
        Assert.Equal(2, viewport.Zoom);
        Assert.Equal(new Vector2(320, 260), viewport.ToPhysical(new(320, 260)));
        Assert.Equal(0, pinch.Buttons);
        Assert.Equal(0, pointer.Update([new(1, new(120, 260))], TimeSpan.FromMilliseconds(300), 1).Click);
        Assert.Equal(0, pointer.Update([], TimeSpan.FromMilliseconds(400), 1).Click);
    }

    [Fact]
    public void LetterboxAndCancellationNeverBecomeClicks()
    {
        var viewport = new GameViewport();
        viewport.Resize(1920, 1080);
        var pointer = new TouchPointer(viewport);
        pointer.Update([new(1, new(5, 5))], TimeSpan.Zero, 1);
        Assert.Equal(0, pointer.Update([], TimeSpan.FromMilliseconds(100), 1).Click);
        pointer.Update([new(1, viewport.ToPhysical(new(100, 100)))], TimeSpan.Zero, 1);
        pointer.Cancel();
        Assert.Equal(0, pointer.Update([], TimeSpan.FromMilliseconds(100), 1).Click);
    }

    [Fact]
    public void ResumeIgnoresTouchesStillHeldAcrossPause()
    {
        var pointer = new TouchPointer(new GameViewport());
        TouchContact[] down = [new(1, new(100, 100))];
        pointer.Update(down, TimeSpan.Zero, 1);
        pointer.CancelUntilReleased();
        Assert.Equal(0, pointer.Update(down, TimeSpan.FromMilliseconds(700), 1).Buttons);
        Assert.Equal(0, pointer.Update([], TimeSpan.FromMilliseconds(800), 1).Click);
        pointer.Update(down, TimeSpan.FromMilliseconds(900), 1);
        Assert.Equal(1, pointer.Update([], TimeSpan.FromMilliseconds(1000), 1).Click);
    }
}
