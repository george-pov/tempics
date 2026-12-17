using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Markup.Xaml;
using global::Avalonia.Media;
using global::Avalonia.Media.Imaging;
using SkiaSharp;
using TP.Application.Assets;
using TP.Application.Rendering;

namespace TP.Avalonia.Rendering;

public sealed class AvaloniaAxamlRenderer(AvaloniaRenderHost renderHost) : IAxamlRenderer
{
    public const int MaxPngBytes = 5 * 1024 * 1024;

    public async Task<RenderImageResult> RenderAsync(
        ReadOnlyMemory<byte> axaml,
        IReadOnlyDictionary<string, byte[]> resources,
        CancellationToken cancellationToken)
    {
        try
        {
            return await renderHost.DispatchAsync(
                () => Render(axaml, resources), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not
            (OperationCanceledException or RenderImageException or InvalidRenderSizeException))
        {
            throw new RenderImageException(exception);
        }
    }

    private static RenderImageResult Render(ReadOnlyMemory<byte> axaml, IReadOnlyDictionary<string, byte[]> resources)
    {
        using var input = new MemoryStream(axaml.ToArray(), writable: false);
        var size = RenderSize.Read(input);
        input.Position = 0;
        var control = LoadRootControl(input, size);
        EnsureBundledFont();
        return RenderWindow(control, size, resources);
    }

    private static Control LoadRootControl(Stream input, RenderSize size)
    {
        var loaded = AvaloniaRuntimeXamlLoader.Load(
            input, localAssembly: typeof(AvaloniaAxamlRenderer).Assembly);

        if (loaded is not Control control || control.Width != size.Width || control.Height != size.Height)
        {
            throw new RenderImageException();
        }

        return control;
    }

    private static void EnsureBundledFont()
    {
        if (!FontManager.Current.TryGetGlyphTypeface(
                new Typeface(new FontFamily("fonts:Inter#Inter")), out _))
        {
            throw new RenderImageException();
        }
    }

    private static RenderImageResult RenderWindow(
        Control control, RenderSize size, IReadOnlyDictionary<string, byte[]> resources)
    {
        var window = CreateWindow(size);
        var bitmaps = new List<Bitmap>(resources.Count);
        try
        {
            RegisterResources(window, resources, bitmaps);
            window.Content = control;
            window.Show();
            return CapturePng(window, size);
        }
        finally
        {
            CloseWindow(window, bitmaps);
        }
    }

    private static Window CreateWindow(RenderSize size) =>
        new()
        {
            Width = size.Width,
            Height = size.Height,
            CanResize = false,
            WindowDecorations = WindowDecorations.None,
            ShowInTaskbar = false
        };

    private static void RegisterResources(
        Window window, IReadOnlyDictionary<string, byte[]> resources, List<Bitmap> bitmaps)
    {
        foreach (var (key, bytes) in resources)
        {
            var bitmap = LoadBitmap(bytes);
            bitmaps.Add(bitmap);
            window.Resources[key] = bitmap;
        }
    }

    private static Bitmap LoadBitmap(byte[] bytes)
    {
        var info = SKBitmap.DecodeBounds(bytes);
        if (info.Width is <= 0 or > CreateAssetHandler.MaxDimension ||
            info.Height is <= 0 or > CreateAssetHandler.MaxDimension)
        {
            throw new RenderImageException();
        }

        using var stream = new MemoryStream(bytes, writable: false);
        return new Bitmap(stream);
    }

    private static RenderImageResult CapturePng(Window window, RenderSize size)
    {
        using var bitmap = window.CaptureRenderedFrame() ?? throw new RenderImageException();
        if (bitmap.PixelSize.Width != size.Width || bitmap.PixelSize.Height != size.Height)
        {
            throw new RenderImageException();
        }

        using var output = new MemoryStream();
        bitmap.Save(output, PngBitmapEncoderOptions.Default);
        if (output.Length == 0 || output.Length > MaxPngBytes)
        {
            throw new RenderImageException();
        }

        return new RenderImageResult(output.ToArray());
    }

    private static void CloseWindow(Window window, List<Bitmap> bitmaps)
    {
        try
        {
            window.Close();
        }
        finally
        {
            foreach (var bitmap in bitmaps)
            {
                bitmap.Dispose();
            }
        }
    }
}
