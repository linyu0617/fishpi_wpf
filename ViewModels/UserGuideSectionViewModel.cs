namespace FishPi.Desktop.ViewModels;

public sealed class UserGuideSectionViewModel
{
    public UserGuideSectionViewModel(
        string sectionKey,
        string moduleTitle,
        string title,
        IReadOnlyList<string> paragraphs,
        IReadOnlyList<string> bulletPoints)
    {
        SectionKey = sectionKey;
        ModuleTitle = moduleTitle;
        Title = title;
        Paragraphs = paragraphs;
        BulletPoints = bulletPoints;
    }

    public string SectionKey { get; }

    public string ModuleTitle { get; }

    public string Title { get; }

    public IReadOnlyList<string> Paragraphs { get; }

    public IReadOnlyList<string> BulletPoints { get; }

    public bool HasParagraphs => Paragraphs.Count > 0;

    public bool HasBulletPoints => BulletPoints.Count > 0;
}