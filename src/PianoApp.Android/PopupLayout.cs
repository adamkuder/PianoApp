namespace PianoApp.Mobile;

// Keep layout decisions in dp, including the space left by the software keyboard.
internal readonly record struct PopupLayout(int Width, bool SideTabs, int MinContentHeight)
{
    internal static PopupLayout ForScreen(int screenWidth, int screenHeight, float fontScale, int preferredWidth)
    {
        var width = Math.Clamp(screenWidth - 8, 1, preferredWidth);
        var scale = Math.Max(1f, fontScale);
        var sideTabs = width >= 548 * scale;
        var reserved = 176 + (int)(64 * (scale - 1));
        return new(width, sideTabs, Math.Clamp(screenHeight - reserved, 0, 400));
    }

    internal static bool StackChoices(float availableWidth, int count, float fontScale) =>
        availableWidth < count * 68 * Math.Max(1f, fontScale);

    internal static bool ScrollActions(float availableHeight, float header, float footer, float fontScale) =>
        availableHeight - header - footer < 88 * Math.Max(1f, fontScale);
}
