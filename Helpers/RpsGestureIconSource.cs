using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FishPi.Desktop.Helpers;

/// <summary>猜拳图标：优先用可替换 PNG，没有文件时回退到内置矢量。</summary>
public static class RpsGestureIconSource
{
    public const string RockFileName = "RpsRock.png";
    public const string ScissorsFileName = "RpsScissors.png";
    public const string PaperFileName = "RpsPaper.png";

    public static ImageSource? TryLoadOverride(int gesture)
    {
        var fileName = FileName(gesture);
        if (fileName is null)
        {
            return null;
        }

        foreach (var uriText in new[]
                 {
                     $"pack://application:,,,/Common/Image/Chat/{fileName}",
                     $"pack://application:,,,/FishPi.Desktop;component/Common/Image/Chat/{fileName}",
                 })
        {
            var packed = TryLoadBitmap(new Uri(uriText, UriKind.Absolute));
            if (packed is not null)
            {
                return packed;
            }
        }

        foreach (var filePath in EnumerateFileCandidates(fileName))
        {
            if (!File.Exists(filePath))
            {
                continue;
            }

            var image = TryLoadBitmap(new Uri(filePath, UriKind.Absolute));
            if (image is not null)
            {
                return image;
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateFileCandidates(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && directory is not null; i++)
        {
            yield return Path.Combine(directory.FullName, "Common", "Image", "Chat", fileName);
            directory = directory.Parent;
        }
    }

    private static ImageSource? TryLoadBitmap(Uri uri)
    {
        try
        {
            if (uri.Scheme == "pack" && Application.Current is not null && Application.GetResourceStream(uri) is null)
            {
                return null;
            }

            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = uri;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static Geometry Vector(int gesture) => gesture switch
    {
        RedPacketRules.GestureRock => RockGeometry,
        RedPacketRules.GestureScissors => ScissorsGeometry,
        RedPacketRules.GesturePaper => PaperGeometry,
        _ => Geometry.Empty,
    };

    public static string? FileName(int gesture) => gesture switch
    {
        RedPacketRules.GestureRock => RockFileName,
        RedPacketRules.GestureScissors => ScissorsFileName,
        RedPacketRules.GesturePaper => PaperFileName,
        _ => null,
    };

    private static readonly Geometry RockGeometry = Freeze(
        "M6.4,11.2 L6.4,17.4 C6.4,19.8 8.3,21.6 11.2,21.6 L13.6,21.6 C16.5,21.6 18.4,19.8 18.4,17.4 L18.4,12.8 L19.2,12.8 C20.3,12.8 21.1,11.9 21.1,10.8 C21.1,9.7 20.3,8.8 19.2,8.8 L18.2,8.8 L18.2,7.4 C18.2,6.3 17.4,5.5 16.3,5.5 C15.2,5.5 14.4,6.3 14.4,7.4 L14.4,8.2 L14.4,6.6 C14.4,5.5 13.6,4.7 12.5,4.7 C11.4,4.7 10.6,5.5 10.6,6.6 L10.6,8.2 L10.6,7.2 C10.6,6.1 9.8,5.3 8.7,5.3 C7.6,5.3 6.8,6.1 6.8,7.2 L6.8,10.2 L6.2,9.4 C5.5,8.6 4.3,8.7 3.7,9.5 C3.1,10.3 3.3,11.5 4.1,12.1 L6.4,13.8 Z");

    private static readonly Geometry ScissorsGeometry = Freeze(
        "M9.64,7.64 C9.87,7.14 10,6.59 10,6 C10,3.79 8.21,2 6,2 C3.79,2 2,3.79 2,6 C2,8.21 3.79,10 6,10 C6.59,10 7.14,9.87 7.64,9.64 L10,12 L7.64,14.36 C7.14,14.13 6.59,14 6,14 C3.79,14 2,15.79 2,18 C2,20.21 3.79,22 6,22 C8.21,22 10,20.21 10,18 C10,17.41 9.87,16.86 9.64,16.36 L12,14 L19.59,21.59 C20.37,22.37 21.64,22.37 22.42,21.59 C23.2,20.81 23.2,19.54 22.42,18.76 L14.83,12 L22.42,5.24 C23.2,4.46 23.2,3.19 22.42,2.41 C21.64,1.63 20.37,1.63 19.59,2.41 L12,10 L9.64,7.64 Z M6,8 C4.9,8 4,7.1 4,6 C4,4.9 4.9,4 6,4 C7.1,4 8,4.9 8,6 C8,7.1 7.1,8 6,8 Z M6,20 C4.9,20 4,19.1 4,18 C4,16.9 4.9,16 6,16 C7.1,16 8,16.9 8,18 C8,19.1 7.1,20 6,20 Z");

    private static readonly Geometry PaperGeometry = Freeze(
        "M7.1,11.2 L7.1,5.3 C7.1,4.5 7.7,3.9 8.5,3.9 C9.3,3.9 9.9,4.5 9.9,5.3 L9.9,10.4 L9.9,4.4 C9.9,3.6 10.5,3 11.3,3 C12.1,3 12.7,3.6 12.7,4.4 L12.7,10.4 L12.7,4.8 C12.7,4 13.3,3.4 14.1,3.4 C14.9,3.4 15.5,4 15.5,4.8 L15.5,10.6 L15.5,6.3 C15.5,5.5 16.1,4.9 16.9,4.9 C17.7,4.9 18.3,5.5 18.3,6.3 L18.3,13.6 L18.3,12.4 C18.3,11.6 18.9,11 19.7,11 C20.5,11 21.1,11.6 21.1,12.4 L21.1,16.8 C21.1,19.6 18.9,21.8 16.1,21.8 L11.4,21.8 C8.8,21.8 6.7,19.8 6.5,17.3 L4.4,14.6 C3.8,13.8 3.9,12.7 4.7,12.1 C5.5,11.5 6.6,11.6 7.1,12.4 Z");

    private static Geometry Freeze(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }
}
