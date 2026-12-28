using Android.Graphics;
using ColorStateList = Android.Content.Res.ColorStateList;
using Android.Views;
using Android.Widget;
using PianoApp.Core;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private void ShowOptions()
    {
        var wasPlaying = playback.Active;
        var position = Math.Max(0, practice.Timeline.Beat);
        var waitTarget = CurrentWaitTarget();
        Pause();

        var popup = new StudioPopup(this, Localizer.Text("Opcje ćwiczenia"), Resource.Drawable.studio_gear,
            Localizer.PieceTitle(score), width: 764);
        var playPage = Column(0);
        var loopPage = Column(0);
        var viewPage = Column(0);
        var hands = OptionsCard(playPage, Localizer.Text("Ręka do ćwiczenia"));
        var selectedHand = AddChoices(hands, hand,
            [(Hand.Left, Localizer.Text("Lewa")), (Hand.Both, Localizer.Text("Obie")), (Hand.Right, Localizer.Text("Prawa"))]);
        PopupMessage(hands, Localizer.Text("Przy grze jedną ręką aplikacja odtwarza partię drugiej."), true);

        var selectedSection = AddMeasureRange(OptionsCard(loopPage, Localizer.Text("Zakres ćwiczenia")));

        var playOptions = OptionsCard(playPage, Localizer.Text("Tryb gry i tempo"));
        var modeHint = Label("", 13);
        modeHint.SetTextColor(catalogSub);
        var selectedMode = AddChoices(playOptions, mode,
            [(PracticeMode.Wait, Localizer.Text("Czekaj")), (PracticeMode.Flow, Localizer.Text("Płynnie")), (PracticeMode.Rhythm, Localizer.Text("Rytm"))],
            changed: value => modeHint.Text = value switch
            {
                PracticeMode.Wait => Localizer.Text("Utwór czeka na właściwą nutę."),
                PracticeMode.Flow => Localizer.Text("Utwór biegnie w wybranym tempie."),
                _ => Localizer.Text("Graj we właściwym momencie z metronomem.")
            });
        playOptions.AddView(modeHint);
        var speed = AddOptionSlider(playOptions, Localizer.Text("Tempo"), 210, tempo - 30, value => $"{value + 30} BPM");
        var countdown = AddCountdownSlider(playOptions);
        var saveRetry = AddRetrySliders(popup, playPage);

        AddPopupItem(playPage, Resource.Drawable.dialog_hands, Localizer.Text("Popraw przypisanie nut do rąk"),
            () => { popup.Dismiss(); ShowHandEditor(); });
        if (PianoLessons.Find(score.Source) is { } lesson)
            PopupMessage(playPage, Localizer.LessonInstructions(lesson), true);

        var notation = OptionsCard(viewPage, Localizer.Text("Wyświetlanie nut"));
        var staffOptions = Column(0);
        var selectedDisplay = AddChoices(notation, practice.DisplayMode,
            [(NoteDisplay.Bars, Localizer.Text("Opadające nuty")), (NoteDisplay.Staff, Localizer.Text("Pięciolinia"))],
            changed: value => staffOptions.Visibility = value == NoteDisplay.Staff ? ViewStates.Visible : ViewStates.Gone);
        notation.AddView(staffOptions);
        var editLandscape = practice.IsLandscape;
        var scale = practice.StaffScale;
        SeekBar ScaleSlider(string label, float value, int min, int max) =>
            AddOptionSlider(staffOptions, label, max - min, (int)Math.Round(value * 100) - min,
                progress => $"{progress + min}%");
        var noteSize = ScaleSlider(Localizer.Text("Rozmiar nut"), scale.Notes, StaffViewScale.MinSizePercent, StaffViewScale.MaxSizePercent);
        var lineSpacing = ScaleSlider(Localizer.Text("Rozstaw linii pięciolinii"), scale.Lines, StaffViewScale.MinSizePercent, StaffViewScale.MaxSizePercent);
        var spacing = ScaleSlider(Localizer.Text("Odstępy w poziomie"), scale.Spacing, StaffViewScale.MinSpacingPercent, StaffViewScale.MaxSpacingPercent);
        var resetScale = false;
        float ScaleValue(SeekBar slider, float original, int min)
        {
            var percent = slider.Progress + min;
            // Keep the exact value from a previous pinch if this slider was left in place.
            return !resetScale && percent == (int)Math.Round(original * 100) ? original : percent / 100f;
        }
        staffOptions.AddView(ActionButton(Localizer.Text("Przywróć domyślny widok"), () =>
        {
            resetScale = true;
            noteSize.Progress = lineSpacing.Progress = 100 - StaffViewScale.MinSizePercent;
            spacing.Progress = 100 - StaffViewScale.MinSpacingPercent;
        }));
        staffOptions.AddView(Label(Localizer.Text("Skala zapisuje się dla tego utworu osobno w pionie i poziomie. Użyj dwóch palców, aby powiększyć nuty lub przesunąć widok w pionie."), 12, true));
        if (score.Notation == null)
            staffOptions.AddView(Label(Localizer.Text("Pełną partyturę z pauzami, tonacją i ligaturami można wczytać z pliku MuseScore lub MusicXML."), 12, true));

        popup.Sections((Localizer.Text("Gra"), Resource.Drawable.dialog_tempo, playPage),
            (Localizer.Text("Pętla"), Resource.Drawable.studio_repeat, loopPage),
            (Localizer.Text("Widok"), Resource.Drawable.dialog_staff, viewPage));
        popup.Secondary(Localizer.Text("Od początku"), () =>
        {
            Reset();
            if (wasPlaying) TogglePlay();
            else SavePracticeBookmark();
        });
        popup.Primary(Localizer.Text("Zastosuj"), () =>
        {
            var chosenSection = selectedSection();
            var chosenHand = selectedHand();
            var chosenMode = selectedMode();
            var chosenTempo = speed.Progress + 30;
            if (countdown.Progress != CountdownSeconds) CountdownSeconds = countdown.Progress;
            saveRetry();
            var sectionChanged = chosenSection != section;
            var sameNotes = chosenHand == hand && chosenMode == mode;
            var settingsChanged = !sameNotes || chosenTempo != tempo;
            section = chosenSection;
            hand = chosenHand;
            mode = chosenMode;
            tempo = chosenTempo;
            practice.DisplayMode = selectedDisplay();
            practice.SetStaffView(new(
                ScaleValue(noteSize, scale.Notes, StaffViewScale.MinSizePercent),
                ScaleValue(lineSpacing, scale.Lines, StaffViewScale.MinSizePercent),
                ScaleValue(spacing, scale.Spacing, StaffViewScale.MinSpacingPercent)), editLandscape);
            if (sectionChanged) { repetition = 1; Reset(); }
            else if (settingsChanged) ReconfigureSession(position, sameNotes ? waitTarget : null);
            else RefreshQuickControls();
            practice.Invalidate();
            if (wasPlaying && !session.Finished) StartPlayback();
            else SavePracticeBookmark();
        });
        popup.Show();
    }

    private void ShowLoopOptions()
    {
        var resume = playback.Active;
        Pause();
        var popup = new StudioPopup(this, Localizer.Text("Zakres ćwiczenia"), Resource.Drawable.studio_repeat,
            Localizer.PieceTitle(score), width: 540);
        var getSection = AddMeasureRange(OptionsCard(popup.Body));
        void ResumeIfNeeded()
        {
            if (resume && currentPage == 2 && !session.Finished) StartPlayback();
        }
        popup.Cancelled = ResumeIfNeeded;
        popup.Secondary(Localizer.Text("Anuluj"));
        popup.Primary(Localizer.Text("Zastosuj"), () =>
        {
            var selection = getSection();
            if (selection != section)
            {
                section = selection;
                repetition = 1;
                Reset();
                SavePracticeBookmark();
            }
            ResumeIfNeeded();
        });
        popup.Show();
    }

    private Func<PracticeSection?> AddMeasureRange(LinearLayout card)
    {
        var measures = PracticeSection.Divide(score, 1);
        var startNumber = PianoLessons.MeasureOffset(score) + 1;
        if (measures.Count == 0)
        {
            card.AddView(Label(Localizer.Text("Utwór nie zawiera taktów do zapętlenia."), 12, true));
            return () => null;
        }

        var range = Column(0);
        var whole = Label(Localizer.Format("Liczba taktów: {0}", measures.Count), 13);
        whole.SetTextColor(catalogSub);
        whole.SetPadding(D(2), D(12), D(2), D(4));
        var wholeLabel = PianoLessons.Find(score.Source)?.Fragment != null ? Localizer.Text("Cały fragment") : Localizer.Text("Cały utwór");
        var useLoop = AddChoices(card, section != null, [(false, wholeLabel), (true, Localizer.Text("Pętla taktów"))],
            changed: enabled =>
            {
                range.Visibility = enabled ? ViewStates.Visible : ViewStates.Gone;
                whole.Visibility = enabled ? ViewStates.Gone : ViewStates.Visible;
            });
        card.AddView(whole);
        card.AddView(range);
        var first = AddOptionSlider(range, Localizer.Text("Od taktu"), measures.Count - 1, (section?.FirstMeasure ?? 1) - 1,
            value => (value + startNumber).ToString(), stepButtons: true);
        var last = AddOptionSlider(range, Localizer.Text("Do taktu"), measures.Count - 1, (section?.LastMeasure ?? Math.Min(4, measures.Count)) - 1,
            value => (value + startNumber).ToString(), stepButtons: true);
        var summary = Label("", 14);
        summary.Typeface = Typeface.DefaultBold;
        summary.Gravity = GravityFlags.Center;
        summary.Background = Surface(catalogTint, 12);
        summary.SetPadding(D(8), D(9), D(8), D(9));
        summary.SetTextColor(accent);
        range.AddView(summary, PopupSpacing(range));
        range.AddView(Label(Localizer.Text("Wybrany zakres powtarza się wraz z akompaniamentem."), 12, true));
        if (score.MeasureStarts is not { Count: > 0 })
            card.AddView(Label(Localizer.Text("Ten zapis ma umowny podział na takty po cztery uderzenia."), 12, true));

        void UpdateSummary()
        {
            summary.Text = first.Progress == last.Progress
                ? Localizer.Format("Pętla obejmuje takt {0}", first.Progress + startNumber)
                : Localizer.Format("Pętla obejmuje takty {0}–{1}", first.Progress + startNumber, last.Progress + startNumber);
        }

        first.ProgressChanged += (_, _) =>
        {
            if (first.Progress > last.Progress) last.Progress = first.Progress;
            UpdateSummary();
        };
        last.ProgressChanged += (_, _) =>
        {
            if (last.Progress < first.Progress) first.Progress = last.Progress;
            UpdateSummary();
        };
        UpdateSummary();
        return () => useLoop() ? PracticeSection.FromMeasures(score, first.Progress + 1, last.Progress + 1) : null;
    }

    private SeekBar AddCountdownSlider(LinearLayout parent)
    {
        var slider = AddOptionSlider(parent, Localizer.Text("Odliczanie przed grą"), PlaybackStart.MaxDelaySeconds,
            CountdownSeconds, value => value == 0 ? Localizer.Text("0 s · od razu") : $"{value} s");
        PopupMessage(parent, Localizer.Text("0–10 s dla wszystkich utworów i lekcji."), true);
        return slider;
    }

    private void SaveRetrySettings(RetrySettings settings, int volumePercent)
    {
        if (retrySettings == settings && retryVolumePercent == volumePercent) return;
        retrySettings = settings;
        retryVolumePercent = volumePercent;
        session.RetryOptions = settings;
        GetPreferences(global::Android.Content.FileCreationMode.Private)!.Edit()!
            .PutInt("retryMistakes", settings.Mistakes)!.PutInt("retryMeasures", settings.Measures)!
            .PutInt("retryVolumePercent", volumePercent)!.Apply();
    }

    private Action AddRetrySliders(StudioPopup popup, LinearLayout parent, bool saveImmediately = false)
    {
        var card = OptionsCard(parent, Localizer.Text("Powtórka po pomyłkach"));
        var mistakes = AddOptionSlider(card, $"{Localizer.Text("Błędne nuty z rzędu")} (0–{RetrySettings.MaxMistakes})", RetrySettings.MaxMistakes,
            retrySettings.Mistakes, value => value == 0 ? Localizer.Text("0 · wyłączone") : value.ToString());
        var measures = AddOptionSlider(card, $"{Localizer.Text("Takty do powtórki")} (1–{RetrySettings.MaxMeasures})", RetrySettings.MaxMeasures - 1,
            retrySettings.Measures - 1, value => (value + 1).ToString());
        PopupMessage(card, Localizer.Text("Każda nuta liczy się raz. Takty liczymy wstecz od pierwszego błędu. 0 wyłącza okno."), true);

        var volume = AddOptionSlider(card, Localizer.Text("Głośność efektu"), RetrySound.MaxPercent,
            retryVolumePercent, value => $"{value}%");
        PopupMessage(card, Localizer.Text("Przesuń suwak, aby odsłuchać efekt. 0% wycisza tylko dźwięk."), true);

        void Save() => SaveRetrySettings(new(mistakes.Progress, measures.Progress + 1), volume.Progress);
        measures.Enabled = mistakes.Progress > 0;
        mistakes.ProgressChanged += (_, args) =>
        {
            measures.Enabled = args.Progress > 0;
            if (saveImmediately) Save();
        };
        if (saveImmediately) measures.ProgressChanged += (_, _) => Save();

        var dragging = false;
        volume.StartTrackingTouch += (_, _) => dragging = true;
        volume.ProgressChanged += (_, args) =>
        {
            if (!args.FromUser) return;
            pianoSamples?.Retry.Play(args.Progress, dragging);
            // Keyboard and accessibility changes arrive without a touch gesture.
            if (saveImmediately && !dragging) Save();
        };
        volume.StopTrackingTouch += (_, _) =>
        {
            dragging = false;
            pianoSamples?.Retry.EndDrag();
            if (saveImmediately) Save();
        };
        popup.Closed += () => pianoSamples?.Retry.Stop();
        return Save;
    }

    private SeekBar AddOptionSlider(LinearLayout parent, string name, int max, int progress,
        Func<int, string> format, bool stepButtons = false)
    {
        var heading = RowLayout();
        var label = Label(name, 14);
        label.Typeface = Typeface.DefaultBold;
        heading.AddView(label, new LinearLayout.LayoutParams(0, -2, 1));
        var value = Label("", 13);
        value.Typeface = Typeface.DefaultBold;
        value.Gravity = GravityFlags.Center;
        value.Background = Surface(catalogTint, 10);
        value.SetPadding(D(10), D(5), D(10), D(5));
        value.SetMinimumWidth(D(52));
        value.SetTextColor(accent);
        heading.AddView(value, new LinearLayout.LayoutParams(-2, -2) { LeftMargin = D(6) });
        parent.AddView(heading, PopupSpacing(parent));
        var slider = new SeekBar(this)
        {
            Max = max,
            Progress = Math.Clamp(progress, 0, max),
            Enabled = max > 0,
            KeyProgressIncrement = 1,
            ProgressTintList = ColorStateList.ValueOf(accent),
            ThumbTintList = ColorStateList.ValueOf(accent),
            ProgressBackgroundTintList = ColorStateList.ValueOf(Color.Rgb(72, 92, 113))
        };
        var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical);
        parent.AddView(row);
        Button? decrease = null, increase = null;
        if (stepButtons)
        {
            decrease = Button("−", () => slider.Progress--);
            increase = Button("+", () => slider.Progress++);
            decrease.ContentDescription = Localizer.Format("Zmniejsz wartość „{0}” o jeden takt", name);
            increase.ContentDescription = Localizer.Format("Zwiększ wartość „{0}” o jeden takt", name);
            foreach (var step in new[] { decrease, increase })
            {
                StyleButton(step);
                step.TextSize = 21;
            }
            row.AddView(decrease, new LinearLayout.LayoutParams(D(48), D(48)));
        }
        row.AddView(slider, new LinearLayout.LayoutParams(0, D(48), 1));
        if (increase != null) row.AddView(increase, new LinearLayout.LayoutParams(D(48), D(48)));

        void RefreshValue()
        {
            value.Text = format(slider.Progress);
            slider.ContentDescription = $"{name}  ·  {value.Text}";
            if (decrease != null) decrease.Enabled = slider.Progress > 0;
            if (increase != null) increase.Enabled = slider.Progress < max;
        }

        slider.ProgressChanged += (_, _) => RefreshValue();
        RefreshValue();
        return slider;
    }
}
