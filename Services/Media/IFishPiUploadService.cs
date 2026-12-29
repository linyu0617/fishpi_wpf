namespace FishPi.Desktop.Services.Media;

public interface IFishPiUploadService
{
    Task<string> UploadPngAsync(byte[] pngBytes, string multipartFileName, CancellationToken cancellationToken = default);
}