using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FishPi.Desktop.Helpers;

/// <summary>聊天复读 +1 图标：有 PNG 时使用，否则由界面回退到文字。</summary>
public static class ChatPlusOneIconSource
{
    public const string FileName = "PlusOne.png";

    public static ImageSource? TryLoad()
    {
        foreach (var uriText in new[]
                 {
                     $"pack://application:,,,/Common/Image/Chat/{FileName}",
                     $"pack://application:,,,/FishPi.Desktop;component/Common/Image/Chat/{FileName}",
                 })
        {
            var packed = TryLoadBitmap(new Uri(uriText, UriKind.Absolute));
            if (packed is not null)
            {
                return packed;
            }
        }

        foreach (var filePath in EnumerateFileCandidates())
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

    private static IEnumerable<string> EnumerateFileCandidates()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && directory is not null; i++)
        {
            yield return Path.Combine(directory.FullName, "Common", "Image", "Chat", FileName);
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
}
