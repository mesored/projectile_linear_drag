using Avalonia;
using VirtualLab.Core.Models;
using VirtualLab.UI.Controls;

namespace VirtualLab.Integration.Tests;

public class PlotViewportTests
{
    [Theory]
    [InlineData(800, 600, 10)]
    [InlineData(360, 800, 10)]
    [InlineData(1200, 300, 10)]
    [InlineData(800, 600, 45)]
    [InlineData(360, 800, 80)]
    [InlineData(1200, 300, 90)]
    [InlineData(800, 600, -30)]
    public void EqualScale_PreservesLaunchDirectionAcrossWindowSizes(double width, double height, double angle)
    {
        // Диапазоны воспроизводят скриншот: полёт длиннее 30 м, высота менее 1.5 м.
        var viewport = PlotViewport.Create(new Rect(64, 20, width, height), 0, 32.32, 0, 1.5, true);
        var p = new ProjectileParameters(10, 30, 30, angle);
        var origin = viewport.ToScreen(new Point(0, 0));
        var tip = viewport.ToScreen(new Point(p.InitialVelocityX, p.InitialVelocityY));
        double screenAngle = Math.Atan2(origin.Y - tip.Y, tip.X - origin.X) * 180 / Math.PI;
        Assert.Equal(angle, screenAngle, 9);
    }

    [Theory]
    [InlineData(0, 32.32, 0, 1.5)]
    [InlineData(0, 1, 0, 100)]
    [InlineData(-40, 20, -5, 10)]
    public void EqualScale_FitsAllDataAndGivesMetresTheSamePixelLength(double xMin, double xMax, double yMin, double yMax)
    {
        var viewport = PlotViewport.Create(new Rect(64, 20, 700, 500), xMin, xMax, yMin, yMax, true);
        Assert.True(viewport.XMin <= xMin && viewport.XMax >= xMax);
        Assert.True(viewport.YMin <= yMin && viewport.YMax >= yMax);
        var origin = viewport.ToScreen(new Point(xMin, yMin));
        double metreX = viewport.ToScreen(new Point(xMin + 1, yMin)).X - origin.X;
        double metreY = origin.Y - viewport.ToScreen(new Point(xMin, yMin + 1)).Y;
        Assert.Equal(metreX, metreY, 10);
        Assert.Equal(viewport.XStep, viewport.YStep);
    }

    [Fact]
    public void FitToWindow_CanStillShowShallowTrajectoryAtFullHeight()
    {
        var viewport = PlotViewport.Create(new Rect(64, 20, 800, 600), 0, 32.32, 0, 1.5, false);
        Assert.True(viewport.YMax < 2);
        var origin = viewport.ToScreen(new Point(0, 0));
        var tip = viewport.ToScreen(new Point(1, Math.Tan(10 * Math.PI / 180)));
        double apparentAngle = Math.Atan2(origin.Y - tip.Y, tip.X - origin.X) * 180 / Math.PI;
        Assert.True(apparentAngle > 60);
    }
}
