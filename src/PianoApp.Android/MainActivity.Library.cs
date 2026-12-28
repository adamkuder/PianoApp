using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using PianoApp.Core;
using System.Text.Json;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private const int BackupRequestCode = 43;
    private LibraryFilter libraryFilter;
    private LinearLayout libraryHeader = null!;
    private Button favoritesButton = null!;
    private ImageButton recentButton = null!, searchButton = null!;
    private EditText librarySearch = null!;
    private TextView libraryEmpty = null!, libraryTitle = null!;
    private ListView libraryList = null!;
    private SongAdapter libraryRows = null!;

    private IEnumerable<Score> LibrarySongs() => library.Prepend(demo);
    private bool IsFavorite(Score song) => SongPrefs.GetBoolean("favorite:" + song.LibraryId, false);

    private View BuildLibrary()
    {
        var page = CatalogPage();
        var tools = RowLayout();
        favoritesButton = CatalogToggle(Localizer.Text("Tylko ulubione"), () => ToggleLibraryFilter(LibraryFilter.Favorites), true);
        tools.AddView(favoritesButton);
        recentButton = Icon(Resource.Drawable.studio_history, Localizer.Text("Ostatnio grane"),
            () => ToggleLibraryFilter(LibraryFilter.Recent));
        tools.AddView(recentButton, IconSize());
        searchButton = Icon(Resource.Drawable.studio_search, Localizer.Text("Szukaj po tytule lub kompozytorze"), ToggleSearch);
        tools.AddView(searchButton, IconSize());
        var add = Icon(Resource.Drawable.studio_add, Localizer.Text("Import i kopia zapasowa"), ShowLibraryActions);
        add.Background = ButtonRipple(Surface(catalogTint, 13));
        tools.AddView(add, IconSize());
        libraryTitle = Label(Localizer.Text("Biblioteka"), 23);
        libraryHeader = CatalogHeader(page, libraryTitle, tools);

        librarySearch = new EditText(this)
        {
            Hint = Localizer.Text("Szukaj po tytule lub kompozytorze"), TextSize = 15,
            Background = Surface(panelColor, 13),
            Visibility = ViewStates.Gone,
            ImeOptions = ImeAction.Search | (ImeAction)ImeFlags.NoExtractUi
        };
        librarySearch.SetSingleLine(true);
        librarySearch.SetTextColor(foreground);
        librarySearch.SetHintTextColor(catalogSub);
        librarySearch.SetPadding(D(14), 0, D(10), 0);
        librarySearch.CompoundDrawablePadding = D(10);
        librarySearch.SetCompoundDrawablesWithIntrinsicBounds(Resource.Drawable.studio_search, 0, 0, 0);
        var labels = (LinearLayout)libraryHeader.GetChildAt(0)!;
        labels.AddView(librarySearch, new LinearLayout.LayoutParams(-1, D(48)) { RightMargin = D(6) });

        libraryRows = new SongAdapter(this);
        libraryList = CatalogList(libraryRows);
        libraryEmpty = Label("", 15, true);
        libraryEmpty.Gravity = GravityFlags.Center;
        libraryEmpty.SetPadding(D(20), D(16), D(20), D(16));
        page.AddView(libraryEmpty, new LinearLayout.LayoutParams(-1, 0, 1));
        page.AddView(libraryList, new LinearLayout.LayoutParams(-1, 0, 1));
        libraryList.EmptyView = libraryEmpty;
        librarySearch.TextChanged += (_, _) => RefreshLibrary(resetPosition: true);
        librarySearch.EditorAction += (_, args) =>
        {
            if (args.ActionId != ImeAction.Search) return;
            CloseLibraryKeyboard();
            args.Handled = true;
        };
        return page;
    }

    private void ShowLibraryActions()
    {
        CloseLibraryKeyboard();
        var popup = new StudioPopup(this, Localizer.Text("Import i kopia zapasowa"), Resource.Drawable.nav_library);
        popup.Item(Resource.Drawable.dialog_import, Localizer.Text("Wczytaj plik z nutami"), ImportFile,
            "MuseScore  ·  MusicXML  ·  MIDI  ·  TXT");
        popup.Item(Resource.Drawable.dialog_paste, Localizer.Text("Wklej zapis nutowy"), PasteNotes, "Virtual Piano");
        popup.Item(Resource.Drawable.dialog_backup, Localizer.Text("Eksportuj kopię zapasową"), ChooseBackupFile,
            Localizer.Text("Utwory, zakładki i ulubione") + "  ·  JSON");
        popup.Show();
    }

    private void ToggleLibraryFilter(LibraryFilter filter)
    {
        libraryFilter = libraryFilter == filter ? LibraryFilter.All : filter;
        favoritesButton.Selected = libraryFilter == LibraryFilter.Favorites;
        recentButton.Selected = libraryFilter == LibraryFilter.Recent;
        libraryTitle.Text = recentButton.Selected ? Localizer.Text("Ostatnio grane") : Localizer.Text("Biblioteka");
        librarySearch.Hint = libraryFilter switch
        {
            LibraryFilter.Favorites => Localizer.Text("Szukaj w ulubionych"),
            LibraryFilter.Recent => Localizer.Text("Szukaj w ostatnio granych"),
            _ => Localizer.Text("Szukaj po tytule lub kompozytorze")
        };
        RefreshLibrary(resetPosition: true);
    }

    private void ToggleSearch()
    {
        if (librarySearch.Visibility == ViewStates.Visible)
        {
            CloseSearch();
            return;
        }
        libraryTitle.Visibility = ViewStates.Gone;
        librarySearch.Visibility = ViewStates.Visible;
        searchButton.SetImageResource(Resource.Drawable.studio_close);
        searchButton.ContentDescription = Localizer.Text("Zamknij wyszukiwanie");
        librarySearch.RequestFocus();
        librarySearch.Post(() =>
        {
            if (librarySearch.HasFocus && currentPage == 1)
                (GetSystemService(InputMethodService) as InputMethodManager)?.ShowSoftInput(librarySearch, ShowFlags.Implicit);
        });
    }

    private void CloseSearch()
    {
        CloseLibraryKeyboard();
        librarySearch.Visibility = ViewStates.Gone;
        libraryTitle.Visibility = ViewStates.Visible;
        searchButton.SetImageResource(Resource.Drawable.studio_search);
        searchButton.ContentDescription = Localizer.Text("Szukaj po tytule lub kompozytorze");
        librarySearch.Text = "";
    }

    private void CloseLibraryKeyboard()
    {
        if (!librarySearch.HasFocus) return;
        (GetSystemService(InputMethodService) as InputMethodManager)?.HideSoftInputFromWindow(librarySearch.WindowToken, 0);
        librarySearch.ClearFocus();
    }

    private void RefreshLibrary(bool resetPosition = false)
    {
        var songs = LibraryCatalog.Select(LibrarySongs(), librarySearch.Text ?? "", libraryFilter, IsFavorite,
            item => FindBookmark(item.LibraryId)?.LastPlayed ?? 0);
        if (songs.Length == 0)
            libraryEmpty.Text = !string.IsNullOrWhiteSpace(librarySearch.Text) ? Localizer.Text("Brak utworów pasujących do wyszukiwania.")
                : libraryFilter == LibraryFilter.Favorites ? Localizer.Text("Użyj gwiazdki przy utworze, aby dodać go do ulubionych.")
                : Localizer.Text("Ostatnio grane utwory pojawią się tutaj po rozpoczęciu gry.");
        libraryRows.Items = songs;
        libraryRows.NotifyDataSetChanged();
        if (resetPosition) libraryList.SetSelection(0);
    }

    private sealed class SongAdapter(MainActivity host) : BaseAdapter<Score>
    {
        public IReadOnlyList<Score> Items { get; set; } = [];
        public override int Count => Items.Count;
        public override Score this[int position] => Items[position];
        public override long GetItemId(int position) => position;
        public override View GetView(int position, View? convertView, ViewGroup? parent)
        {
            var card = convertView as SongCard ?? new SongCard(host);
            card.Bind(Items[position]);
            return card;
        }
    }

    private sealed class SongCard : LinearLayout
    {
        private readonly MainActivity host;
        private readonly ImageView cover;
        private readonly TextView name, detail;
        private readonly ImageButton star, remove, lessons;
        private Score song = null!;

        public SongCard(MainActivity owner) : base(owner)
        {
            host = owner;
            Orientation = Orientation.Horizontal;
            SetGravity(GravityFlags.CenterVertical);
            Background = owner.Surface(owner.panelColor, 14);
            SetPadding(0, owner.D(4), owner.D(4), owner.D(4));
            var open = owner.RowLayout();
            open.SetMinimumHeight(owner.D(63));
            open.SetPadding(owner.D(12), owner.D(6), 0, owner.D(6));
            open.Background = owner.ButtonRipple(owner.Surface(owner.panelColor, 14));
            open.Focusable = true;
            open.Click += (_, _) => owner.SetScore(song, save: false, showNotice: false);
            cover = new ImageView(owner)
            {
                Background = owner.Surface(owner.catalogBase, 9),
                ClipToOutline = true
            };
            open.AddView(cover, owner.IconSize());
            name = owner.CatalogText(true);
            detail = owner.CatalogText(false);
            owner.AddCatalogText(open, name, detail);
            AddView(open, new LayoutParams(0, -2, 1));
            lessons = owner.Icon(Resource.Drawable.nav_lessons, "", () => owner.OpenPieceLessons(song));
            AddView(lessons, owner.IconSize());
            remove = owner.Icon(Resource.Drawable.studio_remove, "", () => owner.ConfirmDeleteSong(song));
            AddView(remove, owner.IconSize());
            star = owner.Icon(Resource.Drawable.studio_star, "", ToggleFavorite);
            star.Background = owner.ButtonRipple(new ColorDrawable(Color.Transparent));
            AddView(star, owner.IconSize());
        }

        public void Bind(Score item)
        {
            song = item;
            var title = Localizer.PieceTitle(item);
            var piece = PianoLessons.Find(item.Source)?.Piece;
            lessons.Visibility = piece != null ? ViewStates.Visible : ViewStates.Gone;
            lessons.ContentDescription = Localizer.Format("Lekcje do utworu {0}", title);
            name.Text = title;
            var bookmark = host.FindBookmark(item.LibraryId);
            detail.Text = bookmark is { LastPlayed: > 0 } ? BookmarkLabel(item, bookmark)
                : piece != null ? $"{Localizer.Text(piece.Composer)} • {item.Tempo} BPM"
                : item.LibraryId == Score.DemoId ? Localizer.Text("Ćwiczenie na dobry początek") + $" • {item.Tempo} BPM"
                : Localizer.Format("{0} nut • {1} BPM", item.Notes.Count, item.Tempo);
            cover.SetImageResource(CoverFor(item));
            remove.Visibility = item.LibraryId == Score.DemoId ? ViewStates.Gone : ViewStates.Visible;
            remove.ContentDescription = Localizer.Format("Usuń utwór {0} z biblioteki", title);
            UpdateStar(host.IsFavorite(item));
        }

        // Stable across restarts, filtering, renaming and reordering.
        private static int CoverFor(Score item)
        {
            if (item.LibraryId == Score.DemoId) return Resource.Drawable.cover_forest;
            if (item.Source == BuiltInScores.FallingInLoveSource) return Resource.Drawable.cover_dusk;
            if (item.Source == BuiltInScores.PianoManSource) return Resource.Drawable.cover_moon;
            var color = 0;
            foreach (var c in item.LibraryId) color = (color * 31 + c) % 3;
            return color switch
            {
                0 => Resource.Drawable.cover_moon,
                1 => Resource.Drawable.cover_forest,
                _ => Resource.Drawable.cover_dusk
            };
        }

        private void ToggleFavorite()
        {
            var favorite = !star.Selected;
            host.SongPrefs.Edit()!.PutBoolean("favorite:" + song.LibraryId, favorite)!.Apply();
            if (host.libraryFilter == LibraryFilter.Favorites && !favorite) host.RefreshLibrary();
            else UpdateStar(favorite);
        }

        private void UpdateStar(bool favorite)
        {
            star.Selected = favorite;
            star.SetImageResource(favorite ? Resource.Drawable.studio_starred : Resource.Drawable.studio_star);
            star.ContentDescription = favorite ? Localizer.Format("Usuń {0} z ulubionych", name.Text)
                : Localizer.Format("Dodaj {0} do ulubionych", name.Text);
        }
    }

    private void ChooseBackupFile()
    {
        var intent = new Intent(Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("application/json");
        intent.PutExtra(Intent.ExtraTitle, Localizer.Format("PianoApp-kopia-{0:yyyy-MM-dd}.json", DateTime.Now));
        StartActivityForResult(intent, BackupRequestCode);
    }

    private async Task ExportBackup(global::Android.Net.Uri destination)
    {
        try
        {
            var songs = LibrarySongs().ToList();
            var bookmarks = new Dictionary<string, PracticeBookmark>(StringComparer.Ordinal);
            foreach (var song in songs)
                if (FindBookmark(song.LibraryId) is { } bookmark) bookmarks.Add(song.LibraryId, bookmark);
            var snapshot = new LibraryBackup(1, DateTimeOffset.UtcNow, songs, bookmarks,
                songs.Where(IsFavorite).Select(song => song.LibraryId).ToList());
            using (var output = ContentResolver!.OpenOutputStream(destination, "wt") ?? throw new IOException(Localizer.Text("Nie można otworzyć pliku.")))
                await JsonSerializer.SerializeAsync(output, snapshot, LibraryJson.Default.LibraryBackup);
            if (!IsDestroyed) ShowNotice(Localizer.Text("Zapisano kopię biblioteki."), warning: false);
        }
        catch (Exception error)
        {
            if (!IsDestroyed) Alert(Localizer.Text("Nie udało się zapisać kopii"), error.Message, warning: true);
        }
    }
}
