using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PandaPad.Services;

/// <summary>An installed app, as listed by the Start menu.</summary>
public sealed class AppEntry : INotifyPropertyChanged
{
    private ImageSource? _icon;

    public AppEntry(string name, string target)
    {
        Name = name;
        Target = target;
    }

    public string Name { get; }

    /// <summary>What opens it: <c>shell:AppsFolder\…</c> or a program's path.</summary>
    public string Target { get; }

    /// <summary>Loaded in the background after the list appears.</summary>
    public ImageSource? Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// The apps installed on this PC (desktop and Microsoft Store, like the Start menu's list)
/// and their icons, through the Windows shell.
/// </summary>
public static class AppCatalog
{
    public const string AppsFolderPrefix = @"shell:AppsFolder\";

    /// <summary>Icon size sent to the phone and shown in the editor.</summary>
    public const int IconSize = 96;

    /// <summary>Lists the Start menu's apps, sorted by name (runs the shell on its own STA thread).</summary>
    public static Task<List<AppEntry>> LoadAppsAsync() => RunSta(() =>
    {
        var apps = new List<AppEntry>();
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        try
        {
            dynamic folder = shell.NameSpace("shell:AppsFolder");
            foreach (dynamic item in folder.Items())
            {
                string name = item.Name;
                string path = item.Path;
                // Uninstallers and help links are listed too; they don't belong on a key.
                if (string.IsNullOrWhiteSpace(name) || name.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase)) continue;
                if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
                apps.Add(new AppEntry(name, AppsFolderPrefix + path));
            }
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
        return apps.DistinctBy(a => a.Target).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    });

    /// <summary>Fills in each app's icon, a few at a time, without blocking the UI.</summary>
    public static Task LoadIconsAsync(IEnumerable<AppEntry> apps, CancellationToken cancel) => RunSta(() =>
    {
        foreach (var app in apps)
        {
            if (cancel.IsCancellationRequested) return 0;
            if (IconOf(app.Target, 48) is { } icon) Application.Current?.Dispatcher.BeginInvoke(() => app.Icon = icon);
        }
        return 0;
    });

    /// <summary>The icon of an app or file as a PNG (base64), for the layout. Null if Windows has none.</summary>
    public static Task<string?> IconPngBase64Async(string target) => RunSta(() =>
    {
        if (IconOf(target, IconSize) is not { } icon) return null;
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(icon));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return Convert.ToBase64String(stream.ToArray());
    });

    /// <summary>The icon of an app or file for display (e.g. a running program's exe), or null.</summary>
    public static Task<ImageSource?> IconImageAsync(string target, int size = 48) => RunSta<ImageSource?>(() => IconOf(target, size));

    /// <summary>Decodes a layout image (base64 PNG) for display; null if it isn't valid.</summary>
    public static ImageSource? FromBase64(string? base64)
    {
        if (string.IsNullOrEmpty(base64)) return null;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(Convert.FromBase64String(base64));
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is FormatException or NotSupportedException or IOException)
        {
            return null;
        }
    }

    /// <summary>The shell's icon for <paramref name="target"/> with its transparency, or null.</summary>
    private static BitmapSource? IconOf(string target, int size)
    {
        try
        {
            SHCreateItemFromParsingName(target, IntPtr.Zero, typeof(IShellItemImageFactory).GUID, out var factory);
            try
            {
                if (factory.GetImage(new NativeSize { Width = size, Height = size }, IconOnly | BiggerSizeOk, out var hBitmap) != 0) return null;
                try { return FromHBitmapWithAlpha(hBitmap); }
                finally { DeleteObject(hBitmap); }
            }
            finally
            {
                Marshal.ReleaseComObject(factory);
            }
        }
        catch (Exception e) when (e is COMException or ArgumentException or FileNotFoundException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// WPF's own HBITMAP conversion drops the alpha channel (icons get black corners), so copy the
    /// 32-bit pixels directly.
    /// </summary>
    private static BitmapSource? FromHBitmapWithAlpha(IntPtr hBitmap)
    {
        if (GetObject(hBitmap, Marshal.SizeOf<NativeBitmap>(), out var bmp) == 0 || bmp.BitsPerPixel != 32 || bmp.Bits == IntPtr.Zero) return null;
        var height = Math.Abs(bmp.Height);
        var source = BitmapSource.Create(bmp.Width, height, 96, 96, PixelFormats.Pbgra32, null, bmp.Bits, bmp.WidthBytes * height, bmp.WidthBytes);
        // A positive height means the rows are stored bottom-up.
        BitmapSource result = bmp.Height > 0 ? new TransformedBitmap(source, new ScaleTransform(1, -1)) : source;
        var frozen = new WriteableBitmap(result);
        frozen.Freeze();
        return frozen;
    }

    private static Task<T> RunSta<T>(Func<T> work)
    {
        var done = new TaskCompletionSource<T>();
        var thread = new Thread(() =>
        {
            try { done.SetResult(work()); }
            catch (Exception e) { done.SetException(e); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return done.Task;
    }

    private const int BiggerSizeOk = 0x1;
    private const int IconOnly = 0x4;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize { public int Width; public int Height; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeBitmap
    {
        public int Type;
        public int Width;
        public int Height;
        public int WidthBytes;
        public ushort Planes;
        public ushort BitsPerPixel;
        public IntPtr Bits;
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(NativeSize size, int flags, out IntPtr hBitmap);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(
        string path, IntPtr bindContext, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IShellItemImageFactory factory);

    [DllImport("gdi32.dll")]
    private static extern int GetObject(IntPtr hObject, int size, out NativeBitmap bitmap);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}
