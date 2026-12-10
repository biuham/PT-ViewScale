namespace PTViewScale.QuickCommand;

public enum QuickCommandCategory
{
    Viewport,
    MiniMode,
    FocusMode,
    Backdrop,
    Tools,
    Recovery
}

public sealed record QuickCommandItem(
    string Id,
    QuickCommandCategory Category,
    string Title,
    string Subtitle,
    string Keywords,
    string? BadgeText,
    bool IsActive,
    Action Execute);

public sealed record QuickCommandPaletteContext(
    string SearchPlaceholder,
    string EmptyStateText,
    string FooterHintText,
    nint PreviousForegroundHwnd,
    IReadOnlyList<QuickCommandItem> Items);
