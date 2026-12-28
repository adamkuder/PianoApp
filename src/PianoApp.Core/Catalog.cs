using System.Globalization;

namespace PianoApp.Core;

public enum LibraryFilter { All, Favorites, Recent }

public static class LibraryCatalog
{
    public static Score[] Select(IEnumerable<Score> songs, string query, LibraryFilter filter,
        Func<Score, bool> isFavorite, Func<Score, long> lastPlayed)
    {
        var term = query.Trim();
        if (term.Length > 0)
        {
            var search = CultureInfo.CurrentCulture.CompareInfo;
            bool Matches(string value) => search.IndexOf(value, term, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
            songs = songs.Where(song => Matches(Localizer.PieceTitle(song))
                || PianoLessons.Find(song.Source)?.Piece is { } piece && Matches(Localizer.Text(piece.Composer)));
        }
        return filter switch
        {
            LibraryFilter.Favorites => songs.Where(isFavorite).ToArray(),
            LibraryFilter.Recent => songs.Select(song => (Song: song, Played: lastPlayed(song)))
                .Where(entry => entry.Played > 0).OrderByDescending(entry => entry.Played)
                .Select(entry => entry.Song).ToArray(),
            _ => songs.ToArray()
        };
    }
}

public sealed record LessonProgress(PianoLesson Lesson, bool Passed, PracticeBookmark? Bookmark)
{
    public bool CanResume => Bookmark is { LastPlayed: > 0, Completed: false };

    // Choose within the visible course. A finished but failed attempt still needs practice.
    public static LessonProgress? Next(IReadOnlyList<LessonProgress> course) =>
        course.Where(item => !item.Passed && item.CanResume).MaxBy(item => item.Bookmark!.LastPlayed)
        ?? course.FirstOrDefault(item => !item.Passed);
}
