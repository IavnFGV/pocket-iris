using System.Windows;
using System.Windows.Media;
using BusyGarden.Motion;
using BusyGarden.Motion.Data;
using BusyGarden.Wpf;

namespace LayoutFixer;

/// <summary>
/// An update is being installed: the yellow heart waits on its stem, the petals float down one after another and each stays where it has landed.
/// Then the whole flower sways in the wind until the program opens. Table IN in docs/motion.md.
/// </summary>
internal static class Gathering
{
    private const double Fly = .32; // The share of the installation that one petal is on its way.
    private static readonly RayPainter Painter = new();

    private enum Petal { Front, Left, Right, Top }

    internal static InstallMovie Movie => new((canvas, box, share) => Draw(canvas, box, Frame(Theme.Current!.Flower, share)))
    {
        Ready = (canvas, box, moment) => Draw(canvas, box, Wait(Theme.Current!.Flower, moment)),
    };

    internal static void Draw(DrawingContext canvas, Rect box, RayStroke[] rays)
    {
        box.Inflate(-box.Width * .1, -box.Height * .1); // The stem goes further than the box of the flower.
        Painter.Draw(canvas, box, rays, SceneLayer.PaletteOf());
    }

    private static int Count(Flower flower) => flower.RaysFor(144);

    /// <param name="share">How much is installed, from 0 to 1.</param>
    internal static RayStroke[] Frame(Flower flower, double share)
    {
        var rays = RaySignShape.Of(flower, Count(flower));
        var sides = flower.Sides(Count(flower));
        for (var i = 0; i < rays.Length; i++)
        {
            var ray = rays[i];
            if (ray.Hero || ray.Part == RayPart.Stem) continue;
            var petal = sides[i] < 0 ? Petal.Left : sides[i] > 0 ? Petal.Right : ray.Y > 0 ? Petal.Front : Petal.Top;
            rays[i] = Landing(ray, petal, Math.Clamp((share - Start(petal)) / Fly, 0, 1));
        }
        return rays;
    }

    /// <summary>All is installed, the program is opening. The moment goes round from 0 to 1.</summary>
    internal static RayStroke[] Wait(Flower flower, double moment) =>
        RaySignShape.Of(flower, Count(flower), new(1, 0, .09 * Math.Sin(Math.Tau * moment)));

    private static double Start(Petal petal) => petal switch { Petal.Front => .02, Petal.Left => .22, Petal.Right => .42, _ => .64 };

    /// <summary>The way of the falling petal in the header, but it ends in its place.</summary>
    private static RayStroke Landing(RayStroke ray, Petal petal, double way)
    {
        if (way >= 1) return ray;
        var left = 1 - RaySignShape.Smooth(way);
        // Its middle, and how far away it begins: never over the heart and not outside of the window.
        var (px, py, x, y, turned) = petal switch
        {
            Petal.Front => (0.0, .5, .75, -.1, .8), Petal.Left => (-.6, 0.0, -.1, -.62, -.8), Petal.Right => (.6, 0.0, .1, -.62, .8), _ => (0.0, -.7, -.5, -.04, -.35),
        };
        var turn = turned * left;
        var sway = .1 * Math.Sin(Math.Tau * left) * left;
        var (dx, dy) = (ray.X - px, ray.Y - py);
        return ray with
        {
            X = px + dx * Math.Cos(turn) - dy * Math.Sin(turn) + x * left + sway,
            Y = py + dx * Math.Sin(turn) + dy * Math.Cos(turn) + y * left,
            Angle = ray.Angle + turn,
            Opacity = RaySignShape.Smooth(way / .45),
        };
    }
}
