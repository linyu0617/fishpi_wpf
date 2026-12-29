namespace FishPi.Desktop.ViewModels;

public sealed class ComposerFeatureItemViewModel
{
    public ComposerFeatureItemViewModel(string id, string title, string iconSource)
    {
        Id = id;
        Title = title;
        IconSource = iconSource;
    }

    public string Id { get; }

    public string Title { get; }

    public string IconSource { get; }
}