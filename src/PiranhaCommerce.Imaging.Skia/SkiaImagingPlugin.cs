using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Files;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Imaging.Skia;

/// <summary>Reads and resizes images with SkiaSharp. Add it so product images get sizes made when they are uploaded.</summary>
public sealed class SkiaImagingPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Imaging.Skia", "SkiaSharp imaging", "0.1.0", "Makes sizes of product images with SkiaSharp.");

    public void ConfigureServices(IServiceCollection services) => services.AddSingleton<IImageProcessor, SkiaImageProcessor>();
}
