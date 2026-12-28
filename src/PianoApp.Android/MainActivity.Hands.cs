using Android.Views;
using Android.Text;
using Android.Widget;
using PianoApp.Core;
using System.Globalization;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private void ShowHandEditor()
    {
        Pause();
        var popup = new StudioPopup(this, Localizer.Text("Podział lewej i prawej ręki"),
            Resource.Drawable.dialog_hands, Localizer.PieceTitle(score), width: 580, editor: true);
        var parts = OptionsCard(popup.Body, Localizer.Text("Partia / ścieżka"));
        var groups = score.Notes.GroupBy(HandAssignment.Group).ToArray();
        var labels = new[] { Localizer.Text("Wszystkie partie") }
            .Concat(groups.Select(item => HandAssignment.DisplayGroup(item.First()))).ToArray();
        var selected = 0;
        var group = new Button(this) { Text = labels[0], TextSize = 15 };
        StyleButton(group);
        group.SetPadding(D(14), D(10), D(14), D(10));
        group.Click += (_, _) => ChoosePart();
        group.Gravity = GravityFlags.Left | GravityFlags.CenterVertical;
        group.SetCompoundDrawablesWithIntrinsicBounds(0, 0, Resource.Drawable.studio_right, 0);
        group.CompoundDrawablePadding = D(10);
        parts.AddView(group, new LinearLayout.LayoutParams(-1, -2));
        void ChoosePart()
        {
            var picker = new StudioPopup(this, Localizer.Text("Partia / ścieżka"), Resource.Drawable.dialog_score);
            for (var i = 0; i < labels.Length; i++)
            {
                var index = i;
                picker.Item(Resource.Drawable.dialog_staff, labels[i], () =>
                {
                    selected = index;
                    group.Text = labels[index];
                }, selected: index == selected);
            }
            picker.Show();
        }

        PopupMessage(parts, Localizer.Text("Przypisz do ręki"), true);
        var chosenHand = AddChoices(parts, Hand.Right, [(Hand.Left, Localizer.Text("Lewa")), (Hand.Right, Localizer.Text("Prawa"))]);
        var timing = OptionsCard(popup.Body);
        PopupMessage(timing, Localizer.Format("Zakres czasu w sekundach przy {0} BPM (od włącznie, do wyłącznie)", tempo), true);
        var seconds = InputPair(timing);
        var from = PopupInput(seconds.Left, Localizer.Text("Od sekundy"), "0", InputTypes.ClassNumber | InputTypes.NumberFlagDecimal);
        var to = PopupInput(seconds.Right, Localizer.Text("Do sekundy"),
            (score.Length * 60 / tempo + .01).ToString("0.00", CultureInfo.CurrentCulture), InputTypes.ClassNumber | InputTypes.NumberFlagDecimal);
        var pitches = OptionsCard(popup.Body);
        PopupMessage(pitches, Localizer.Text("Zakres klawiszy MIDI: 60 = C4. 0–127 obejmuje wszystkie dźwięki."), true);
        var keys = InputPair(pitches);
        var low = PopupInput(keys.Left, Localizer.Text("Najniższy klawisz"), "0", InputTypes.ClassNumber);
        var high = PopupInput(keys.Right, Localizer.Text("Najwyższy klawisz"), "127", InputTypes.ClassNumber);
        PopupMessage(popup.Body, Localizer.Text("Przypisz całą partię albo tylko wybrany fragment i zakres klawiszy. Przy krzyżowaniu rąk popraw konkretny fragment zamiast przesuwać jeden próg dla całego utworu."), true);

        popup.Secondary(Localizer.Text("Anuluj"));
        popup.Primary(Localizer.Text("Zapisz podział"), () =>
        {
            try
            {
                var fromSeconds = ParseNumber(from.Text);
                var toSeconds = ParseNumber(to.Text);
                if (!int.TryParse(low.Text, out var lowPitch) || !int.TryParse(high.Text, out var highPitch))
                    throw new ArgumentException(Localizer.Text("Numery klawiszy muszą być liczbami całkowitymi 0–127."));
                var updated = HandAssignment.Assign(score, selected == 0 ? null : groups[selected - 1].Key,
                    chosenHand(),
                    fromSeconds * tempo / 60, toSeconds * tempo / 60, lowPitch, highPitch);
                SaveHandCorrection(updated);
                popup.Dismiss();
            }
            catch (Exception exception) { popup.Error(exception.Message); }
        }, dismiss: false);
        popup.Show();
    }

    private (LinearLayout Left, LinearLayout Right) InputPair(LinearLayout parent)
    {
        var pair = RowLayout();
        pair.SetGravity(GravityFlags.Bottom);
        var left = Column(0);
        var right = Column(0);
        pair.AddView(left, new LinearLayout.LayoutParams(0, -2, 1));
        pair.AddView(right, new LinearLayout.LayoutParams(0, -2, 1) { LeftMargin = D(10) });
        parent.AddView(pair);
        return (left, right);
    }

    private static double ParseNumber(string? text)
    {
        if (!double.TryParse(text?.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            || !double.IsFinite(value)) throw new ArgumentException(Localizer.Text("Podaj prawidłowy czas w sekundach."));
        return value;
    }

    private void SaveHandCorrection(Score updated)
    {
        if (updated.LibraryId.Length == 0) updated = updated with { LibraryId = Guid.NewGuid().ToString("N") };
        var isDemo = updated.LibraryId == Score.DemoId;
        var newLibrary = library.ToList();
        var index = newLibrary.FindIndex(item => ReferenceEquals(item, score));
        if (!isDemo)
        {
            if (index >= 0) newLibrary[index] = updated;
            else newLibrary.Add(updated);
        }
        WriteLibrary(newLibrary, isDemo ? updated : null);
        library.Clear();
        library.AddRange(newLibrary);
        if (isDemo) { demo = updated; demoEdited = true; }
        var position = Math.Max(0, practice.Timeline.Beat);
        score = updated;
        SeekTo(position);
        SavePracticeBookmark();
    }
}
