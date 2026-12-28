namespace PianoApp.Core;

public static class SongQueue
{
    // Library order follows the import screen. The built-in exercise precedes it.
    public static Score? Next(Score current, IReadOnlyList<Score> library)
    {
        if (library.Count == 0) return null;
        for (var i = 0; i < library.Count; i++)
            if (ReferenceEquals(current, library[i]))
                return i + 1 < library.Count ? library[i + 1] : Score.Demo();
        return library[0];
    }
}
