using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace v2rayN.Desktop.Common;

internal class AvaUtils
{
    public static async Task<string?> GetClipboardData(Window owner)
    {
        try
        {
            var clipboard = TopLevel.GetTopLevel(owner)?.Clipboard;
            if (clipboard == null)
            {
                return null;
            }

            return await clipboard.TryGetTextAsync();
        }
        catch
        {
            return null;
        }
    }

    public static async Task SetClipboardData(Visual? visual, string strData)
    {
        try
        {
            var clipboard = TopLevel.GetTopLevel(visual)?.Clipboard;
            if (clipboard == null)
            {
                return;
            }

            await clipboard.SetTextAsync(strData);
        }
        catch
        {
        }
    }

    public static WindowIcon GetAppIcon(ESysProxyType sysProxyType)
    {
        var index = (int)sysProxyType + 1;
        var fileName = Utils.GetPath($"NotifyIcon{index}.ico");
        if (File.Exists(fileName))
        {
            return new(fileName);
        }

        var uri = new Uri(Path.Combine(Global.AvaAssets, $"NotifyIcon{index}.ico"));
        using var bitmap = new Bitmap(AssetLoader.Open(uri));
        return new(bitmap);
    }

    public static async Task<WindowIcon> GetNotifyIcon(Config config)
    {
        var icon = GetAppIcon(config.SystemProxyItem.SysProxyType);
        RoutingItem routing;
        try
        {
            routing = await ConfigHandler.GetDefaultRouting(config);
        }
        catch (Exception ex)
        {
            Logging.SaveLog("GetNotifyIcon", ex);
            return icon;
        }

        if (routing.CustomIcon.IsNullOrEmpty() || !File.Exists(routing.CustomIcon))
        {
            return icon;
        }

        try
        {
            using var customIcon = new Bitmap(routing.CustomIcon);
            using var bitmap = new RenderTargetBitmap(new PixelSize(128, 128), new Vector(96, 96));
            using (var context = bitmap.CreateDrawingContext())
            {
                var bounds = new Rect(0, 0, 128, 128);
                context.DrawImage(customIcon, new Rect(0, 0, customIcon.PixelSize.Width, customIcon.PixelSize.Height), bounds);
                context.DrawEllipse(
                    new SolidColorBrush(GetNotifyIconBadgeColor(config.SystemProxyItem.SysProxyType)),
                    null,
                    new Point(96, 96),
                    32,
                    32);
            }

            return new WindowIcon(bitmap);
        }
        catch (Exception ex)
        {
            Logging.SaveLog("GetNotifyIcon", ex);
            return icon;
        }
    }

    private static Color GetNotifyIconBadgeColor(ESysProxyType sysProxyType)
    {
        return (int)sysProxyType switch
        {
            <= 0 => Color.Parse("#3399CC"),
            1 => Colors.Red,
            2 => Colors.Purple,
            3 => Colors.DarkGreen,
            4 => Colors.Orange,
            5 => Colors.DarkSlateBlue,
            _ => Colors.RoyalBlue
        };
    }
}
