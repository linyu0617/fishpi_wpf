namespace FishPi.Desktop.Options;

public sealed class FishPiOptions
{
    public const string SectionName = "FishPi";

    public string BaseUrl { get; init; } = "https://fishpi.cn";

    public string AppDataFolderName { get; init; } = "FishPi.Desktop";
}