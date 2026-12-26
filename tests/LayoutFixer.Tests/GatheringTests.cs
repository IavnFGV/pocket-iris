using BusyGarden.Motion;
using BusyGarden.Motion.Data;
using Xunit;

namespace LayoutFixer.Tests;

public sealed class GatheringTests
{
    private static readonly Flower Iris = Flower.Get("iris");
    private static readonly RayStroke[] Whole = RaySignShape.Of(Iris, Iris.RaysFor(144));

    [Fact]
    public void ItEndsWithTheWholeFlowerAndTheWaitGoesRound()
    {
        Assert.Equal(Whole, Gathering.Frame(Iris, 1));
        Near(Whole, Gathering.Wait(Iris, 0));
        Near(Whole, Gathering.Wait(Iris, 1));
    }

    [Fact]
    public void HeartIsThereFromTheBeginningAndWhatHasLandedStays()
    {
        var landed = new bool[Whole.Length];
        for (var percent = 0; percent <= 100; percent++)
        {
            var frame = Gathering.Frame(Iris, percent / 100d);
            Assert.Single(frame, ray => ray.Hero);
            Assert.Equal(Whole.Single(ray => ray.Hero), frame.Single(ray => ray.Hero));
            for (var i = 0; i < frame.Length; i++)
            {
                if (landed[i]) Assert.Equal(Whole[i], frame[i]);
                landed[i] |= frame[i] == Whole[i];
            }
        }
        Assert.DoesNotContain(false, landed);
        Assert.Equal(2, Gathering.Frame(Iris, 0).Count(ray => ray.Opacity > 0)); // The heart and the stem.
    }

    private static void Near(RayStroke[] a, RayStroke[] b)
    {
        Assert.Equal(a.Length, b.Length);
        for (var i = 0; i < a.Length; i++) Assert.True(Math.Abs(a[i].X - b[i].X) + Math.Abs(a[i].Y - b[i].Y) + Math.Abs(a[i].Angle - b[i].Angle) < 1e-9);
    }
}
