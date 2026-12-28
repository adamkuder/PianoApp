using Android.Graphics;
using PianoApp.Core;

namespace PianoApp.Mobile;

public sealed partial class PracticeView
{
    private float StaffBeatWidth => Math.Clamp((Width - D(108)) / 6, D(40), D(88)) * StaffScale.Spacing;
    private static readonly Color CorrectPressColor = Color.Rgb(0xAD, 0xFF, 0x2F);
    private static readonly Color UnmatchedPressColor = Color.Rgb(255, 215, 0);
    private Color StaffPaper => NightMode ? Color.Rgb(24, 37, 55) : Color.Rgb(251, 248, 239);
    private Color StaffInk => NightMode ? Color.Rgb(245, 242, 231) : Color.Rgb(25, 41, 57);
    private Color StaffRule => NightMode ? Color.Rgb(152, 168, 187) : Color.Rgb(100, 112, 122);
    private Color HitOutlineColor => NightMode ? Color.Rgb(112, 220, 164) : Color.Rgb(0, 132, 58);
    private static readonly Color HitHighlightColor = Color.Argb(78, 70, 235, 98);
    private readonly HashSet<int> visibleHeldHits = [];
    private Color StaffColor(Hand hand) => NightMode ? HandColor(hand) : hand == Hand.Left
        ? Color.Rgb(24, 53, 117) : Color.Rgb(0, 72, 49);
    private void DrawStaff(Canvas canvas)
    {
        if (Session is not { } session) return;
        PrepareNotation();
        var top = D(4) + staffPanY;
        var hands = staffHands;
        if (hands.Length == 0) return;
        var beatWidth = StaffBeatWidth;
        var playbackBeat = Timeline.Beat;
        var now = staffViewport.GetBeat(playbackBeat);
        // Fit both staves together rather than leaving unused space in equal-height rows.
        // Stem direction keeps high notes from reserving another six steps above the staff.
        var extents = staffExtents;
        var gap = D(10);
        var singleStaffHeight = KeyTop - D(12);
        float FitStep(float height, int steps) => Math.Max(.5f, Math.Min(D(12), Math.Max(1, height) / steps));
        var fittedStep = FitStep(singleStaffHeight - gap * (hands.Length - 1), extents.Sum(e => e.High - e.Low));
        var largeLandscapeNotes = hands.Length == 2 && IsLandscape;
        var scale = StaffScale;
        var largestSymbolStep = (largeLandscapeNotes ? FitStep(singleStaffHeight, extents.Min(e => e.High - e.Low)) : fittedStep) * scale.Notes;
        var header = StaffHeaderLayout.Fit(Width, density, fittedStep * scale.Lines, largestSymbolStep, maxKeyFifths, maxTimeDigits);
        var cursor = header.Cursor;
        if (retryFeedback is { } retry)
        {
            // A late press can land after the notehead has scrolled behind the clef.
            var x = StaffX(retry.TriggerNote.Beat, cursor, now);
            var padding = largestSymbolStep * 1.7f + D(4);
            if (x < header.MusicLeft + padding || x > Width - padding) now = retry.TriggerNote.Beat;
        }
        var visibleBeats = (Width - cursor) / beatWidth + 1;
        gap *= scale.Lines;
        var staffTop = top + D(4) * scale.Lines;
        var playhead = cursor + (float)(playbackBeat - now) * beatWidth;
        if (CurrentMeasure is { } measure)
        {
            var left = Math.Max(header.MusicLeft, BarX(measure.Start, header, now));
            var right = Math.Min(Width, BarX(measure.End, header, now));
            if (right > left)
            {
                paint.Color = NightMode ? Color.Argb(29, 137, 222, 194) : Color.Argb(26, 34, 157, 125);
                canvas.DrawRoundRect(left, D(3), right, KeyTop - D(3), D(8), D(8), paint);
            }
        }
        var showTarget = PlaybackActive && session.Mode == PracticeMode.Wait && !session.Finished
            && ShowPitchHints && !staffViewport.IsBrowsing;
        var pulse = showTarget ? .5 + .5 * Math.Sin(global::Android.OS.SystemClock.UptimeMillis() * Math.Tau / 1500) : 0;
        if (playhead >= header.MusicLeft && playhead <= Width)
        {
            paint.Color = NightMode ? Color.Rgb(202, 186, 255) : Color.Rgb(180, 108, 0);
            paint.StrokeWidth = D(1.5f);
            canvas.DrawLine(playhead, top, playhead, KeyTop - D(5), paint);
        }
        visibleHeldHits.Clear();
        for (var staffIndex = 0; staffIndex < hands.Length; staffIndex++)
        {
            var hand = hands[staffIndex];
            var handColor = StaffColor(hand);
            var extent = extents[staffIndex];
            // Keep the larger single-hand symbols when two staves share the landscape view.
            var fittedSymbolStep = largeLandscapeNotes
                ? FitStep(singleStaffHeight, extent.High - extent.Low)
                : fittedStep;
            var (halfStep, symbolStep) = scale.ApplyTo(fittedStep, fittedSymbolStep);
            var staffHeight = (extent.High - extent.Low) * halfStep;
            var staffBottom = staffTop + staffHeight;
            var bottomLine = staffTop + extent.High * halfStep;
            paint.Color = StaffRule;
            paint.StrokeWidth = D(1);
            for (var line = 0; line < 5; line++)
            {
                var y = bottomLine - line * 2 * halfStep;
                canvas.DrawLine(D(12), y, Width, y, paint);
            }
            DrawMeasureHeader(canvas, hand, bottomLine, halfStep, now, header);
            var clipLeft = header.MusicLeft;
            canvas.Save();
            canvas.ClipRect(clipLeft, 0, Width, KeyTop);
            DrawMeasuresAndRests(canvas,hand,bottomLine,halfStep,symbolStep,header,now,visibleBeats);
            var beamed = DrawBeams(canvas, hand, bottomLine, halfStep, symbolStep, cursor, now, visibleBeats,
                (staffTop, staffBottom));
            var end = staffWindow.End(now+visibleBeats);
            for (var i = staffWindow.First(now-.5); i < end; i++)
            {
                var note = staffNotes[i];
                if (note.Hand != hand || note.Beat + note.Duration < now - .5 || note.Beat > now + visibleBeats) continue;
                var x = cursor + (float)(note.Beat - now) * beatWidth;
                var step = WrittenStep(writtenNotes[i]);
                var y = bottomLine - step * halfStep;
                var rhythm = StaffNotation.Rhythm(writtenNotes[i].DisplayDuration ?? note.Duration);
                var radius = symbolStep * (rhythm.Stem ? 1.18f : 1.688f);
                DrawLedgerLines(canvas, x, bottomLine, halfStep, step, radius);
                var playbackIndex = playbackIndices[i];
                var isRetry = retryFeedback?.IsTrigger(note) == true;
                var noteColor = isRetry ? RetryColor : handColor;
                var hit = !isRetry && playbackIndex >= 0 && session.WasHit(playbackIndex);
                var glyph = !rhythm.Stem ? 0xE0A2 : rhythm.Hollow ? 0xE0A3 : 0xE0A4;
                var heldHere = hit && session.HeldHitIndex(note.Pitch) == playbackIndex
                    && Math.Abs(note.Beat - session.Notes[playbackIndex].Beat) < .000001
                    && x >= clipLeft + radius && x <= Width - radius && y >= 0 && y <= KeyTop;
                if (isRetry || hit) DrawNoteOutline(canvas, x, y, radius, symbolStep, isRetry);
                else if (showTarget && playbackIndex >= 0 && Math.Abs(note.Beat - session.TargetBeat) < .001
                    && Math.Abs(note.Beat - session.Notes[playbackIndex].Beat) < .000001)
                {
                    var halo = radius + D(3) + (float)pulse * D(2);
                    var alpha = (int)(38 + pulse * 50);
                    paint.Color = NightMode ? Color.Argb(alpha, 202, 186, 255) : Color.Argb(alpha, 238, 162, 46);
                    canvas.DrawCircle(x, y, halo, paint);
                }
                if (heldHere)
                {
                    visibleHeldHits.Add(note.Pitch);
                    DrawPressedGlyph(canvas, glyph, x - radius, y, symbolStep, CorrectPressColor);
                }
                else DrawMusicGlyph(canvas, glyph, x - radius, y, symbolStep, hit ? HitOutlineColor : noteColor);
                paint.Color = noteColor;
                if (rhythm.Stem && !beamed.Contains(i))
                {
                    var direction = step < 4 ? -1 : 1;
                    var stemX = x - direction * radius;
                    // Oversized symbols must not push stems into the other hand's highlight.
                    var stemEnd = Math.Clamp(y + direction * symbolStep * 7, staffTop, staffBottom);
                    paint.StrokeWidth = Math.Max(D(.8f), symbolStep * .24f);
                    canvas.DrawLine(stemX, y + direction * symbolStep * .336f, stemX, stemEnd, paint);
                    if (rhythm.Flags > 0)
                    {
                        var flagCode = 0xE240 + (rhythm.Flags - 1) * 2 + (direction > 0 ? 1 : 0);
                        DrawMusicGlyph(canvas, flagCode, stemX,
                            stemEnd + (direction < 0 ? -.08f : .264f) * symbolStep, symbolStep, noteColor);
                    }
                }
                if (rhythm.Dotted) DrawMusicGlyph(canvas, 0xE1E7, x + radius + symbolStep * .7f,
                    y - (step % 2 == 0 ? halfStep : 0), symbolStep, noteColor);
                if (noteAccidentals[i] is { } alteration)
                    DrawMusicGlyph(canvas, AccidentalGlyph(alteration), x - radius - symbolStep * 2.6f, y, symbolStep, noteColor);
                if (note.Finger is >= 1 and <= 5)
                {
                    paint.TextSize = Math.Max(D(10) * scale.Notes, symbolStep * 1.8f);
                    canvas.DrawText(note.Finger.ToString(),x-radius*.3f,y-symbolStep*2,paint);
                }
            }
            DrawTies(canvas,hand,bottomLine,halfStep,symbolStep,cursor,now,visibleBeats);
            if (playhead >= clipLeft && playhead <= Width)
                DrawPressedStaffKeys(canvas, session, hand, bottomLine, halfStep, symbolStep, playhead, clipLeft, extent);
            canvas.Restore();
            staffTop = staffBottom + gap;
        }
    }

    private void DrawLedgerLines(Canvas canvas, float x, float bottom, float halfStep, int step, float radius)
    {
        paint.Color = StaffRule;
        paint.StrokeWidth = D(1);
        for (var ledger = -2; ledger >= step; ledger -= 2)
            canvas.DrawLine(x - radius * 1.8f, bottom - ledger * halfStep, x + radius * 1.8f, bottom - ledger * halfStep, paint);
        for (var ledger = 10; ledger <= step; ledger += 2)
            canvas.DrawLine(x - radius * 1.8f, bottom - ledger * halfStep, x + radius * 1.8f, bottom - ledger * halfStep, paint);
    }

    private void DrawNoteOutline(Canvas canvas, float x, float y, float radius, float unit, bool retry = false)
    {
        // Keep the tint translucent so staff lines and hollow noteheads remain readable.
        var stroke = Math.Clamp(unit * .36f, D(2.4f), D(5));
        var padding = stroke * .65f + unit * .24f + (retry ? D(2) * retryFrame.Pulse : 0);
        var rx = radius + padding;
        var ry = unit + padding;
        paint.Color = retry ? Color.Argb((int)(55 + 40 * retryFrame.Pulse), 255, 65, 78) : HitHighlightColor;
        canvas.DrawOval(x - rx, y - ry, x + rx, y + ry, paint);
        paint.Color = retry ? RetryColor : HitOutlineColor;
        paint.StrokeWidth = stroke;
        paint.SetStyle(Paint.Style.Stroke);
        canvas.DrawOval(x - rx, y - ry, x + rx, y + ry, paint);
        paint.SetStyle(Paint.Style.Fill);
    }

    private void DrawPressedStaffKeys(Canvas canvas, PracticeSession session, Hand hand, float bottom,
        float halfStep, float symbolStep, float cursor, float clipLeft, (int Low, int High) extent)
    {
        foreach (var pitch in session.Held)
        {
            if (visibleHeldHits.Contains(pitch)) continue;
            var hitIndex = session.HeldHitIndex(pitch);
            if (retryFeedback != null && hitIndex < 0) continue;
            var playedHand = staffHands.Length == 1 ? staffHands[0]
                : hitIndex >= 0 ? session.Notes[hitIndex].Hand : pitch < 60 ? Hand.Left : Hand.Right;
            if (playedHand != hand) continue;
            var (_, alteration) = ScoreNotation.FromMidi(pitch);
            var step = StaffNotation.StaffStep(pitch, hand);
            var y = bottom - step * halfStep;
            if (step < extent.Low || step > extent.High || y < symbolStep || y > KeyTop - symbolStep)
            {
                var edgeY = bottom - Math.Clamp(step, extent.Low, extent.High) * halfStep;
                DrawPressedPitchLabel(canvas, pitchNames[pitch], cursor, edgeY, clipLeft, hitIndex >= 0);
                continue;
            }
            var leftOffset = alteration == 0 ? 1.6f : 4.1f;
            const float rightOffset = 1.6f;
            var unit = Math.Min(symbolStep, (Width - clipLeft) / (leftOffset + rightOffset));
            if (unit <= 0) continue;
            var right = Width - unit * rightOffset;
            var x = Math.Clamp(cursor, Math.Min(right, clipLeft + unit * leftOffset), right);
            var radius = unit * 1.18f;
            DrawLedgerLines(canvas, x, bottom, halfStep, step, radius);
            if (hitIndex >= 0) DrawNoteOutline(canvas, x, y, radius, unit);
            var color = hitIndex >= 0 ? CorrectPressColor : UnmatchedPressColor;
            DrawPressedGlyph(canvas, 0xE0A4, x - radius, y, unit, color);
            if (alteration != 0)
                DrawPressedGlyph(canvas, AccidentalGlyph(alteration), x - radius - unit * 2.6f, y, unit, color);
        }
    }

    private void DrawPressedPitchLabel(Canvas canvas, string pitchName, float x, float y, float clipLeft, bool hit)
    {
        var halfHeight = D(8);
        if (KeyTop < 2 * halfHeight) return;
        y = Math.Clamp(y, halfHeight, KeyTop - halfHeight);
        paint.TextSize = D(11);
        var width = paint.MeasureText(pitchName) + D(8);
        var left = Math.Clamp(x - width / 2, clipLeft, Math.Max(clipLeft, Width - width));
        paint.Color = hit ? HitOutlineColor : Color.Black;
        canvas.DrawRoundRect(left, y - halfHeight, left + width, y + halfHeight, D(4), D(4), paint);
        paint.Color = hit ? CorrectPressColor : UnmatchedPressColor;
        canvas.DrawRoundRect(left + D(1.5f), y - halfHeight + D(1.5f), left + width - D(1.5f),
            y + halfHeight - D(1.5f), D(3), D(3), paint);
        paint.Color = Color.Black;
        canvas.DrawText(pitchName, left + D(4), y + D(4), paint);
    }

    private void DrawPressedGlyph(Canvas canvas, int glyph, float x, float y, float unit, Color color)
    {
        musicPaint.SetStyle(Paint.Style.Stroke);
        musicPaint.StrokeWidth = Math.Max(D(1), unit * .14f);
        DrawMusicGlyph(canvas, glyph, x, y, unit, Color.Black);
        musicPaint.SetStyle(Paint.Style.Fill);
        DrawMusicGlyph(canvas, glyph, x, y, unit, color);
    }

    private Typeface? musicTypeface;
    private readonly Paint musicPaint = new(PaintFlags.AntiAlias);
    private PracticeSession? notationSession;
    private IReadOnlyList<int[]> beamGroups = [];
    private readonly Dictionary<int,string> glyphs = [];
    private readonly HashSet<int> visibleBeamed = [];
    private float[] beamXs = [], beamYs = [];
    private int[] beamFlags = [];

    private void DrawMusicGlyph(Canvas canvas, int codepoint, float x, float y, float unit, Color color)
    {
        if (musicTypeface == null)
        {
            musicTypeface = Typeface.CreateFromAsset(Context!.Assets!, "fonts/Bravura.otf");
            musicPaint.SetTypeface(musicTypeface);
        }
        // SMuFL: one em spans four staff spaces; unit is half a staff space.
        musicPaint.TextSize = unit * 8;
        musicPaint.Color = color;
        if (!glyphs.TryGetValue(codepoint,out var glyph)) glyphs[codepoint] = glyph = char.ConvertFromUtf32(codepoint);
        canvas.DrawText(glyph, x, y, musicPaint);
    }

    private HashSet<int> DrawBeams(Canvas canvas, Hand hand, float bottom, float pitchUnit,
        float symbolUnit, float cursor, double now, double visibleBeats, (float Top, float Bottom) bounds)
    {
        var beamed = visibleBeamed;
        beamed.Clear();
        var space = symbolUnit * 2;
        foreach (var group in beamGroups)
        {
            var first = staffNotes[group[0]];
            var last = staffNotes[group[^1]];
            if (first.Hand != hand || last.Beat + last.Duration < now - .5
                || first.Beat > now + visibleBeats) continue;
            if (beamXs.Length < group.Length)
            {
                beamXs = new float[group.Length]; beamYs = new float[group.Length]; beamFlags = new int[group.Length];
            }
            var xs = beamXs; var ys = beamYs; var flags = beamFlags;
            var sum = 0;
            foreach (var index in group) sum += WrittenStep(writtenNotes[index]);
            var direction = (double)sum/group.Length < 4 ? -1 : 1;
            float low = float.MaxValue, high = float.MinValue;
            var maxFlags = 0;
            var beatWidth = StaffBeatWidth;
            for (var i = 0; i < group.Length; i++)
            {
                var index = group[i];
                ys[i] = bottom-WrittenStep(writtenNotes[index])*pitchUnit;
                xs[i] = cursor+(float)(staffNotes[index].Beat-now)*beatWidth-direction*.59f*space;
                low = Math.Min(low,ys[i]); high = Math.Max(high,ys[i]);
                flags[i] = StaffNotation.Rhythm(writtenNotes[index].DisplayDuration ?? staffNotes[index].Duration).Flags;
                maxFlags = Math.Max(maxFlags,flags[i]);
            }
            var end = direction < 0 ? Math.Max(bounds.Top, low - space * 3.5f) : Math.Min(bounds.Bottom, high + space * 3.5f);
            var beamColor = StaffColor(hand);
            paint.StrokeWidth = Math.Max(D(.8f), space * .12f);
            for (var i = 0; i < group.Length; i++)
            {
                paint.Color = retryFeedback?.IsTrigger(staffNotes[group[i]]) == true ? RetryColor : beamColor;
                canvas.DrawLine(xs[i], ys[i] + direction * .168f * space, xs[i], end, paint);
                beamed.Add(group[i]);
            }
            paint.Color = beamColor;
            for (var level = 0; level < maxFlags; level++)
            {
                var y = end - direction * level * .75f * space;
                for (var i = 0; i < group.Length; i++)
                {
                    if (flags[i] <= level) continue;
                    float other;
                    if (i + 1 < group.Length && flags[i + 1] > level) other = xs[i + 1];
                    else if (i > 0 && flags[i - 1] > level) continue;
                    else
                    {
                        var neighbor = i + 1 < group.Length ? i + 1 : i - 1;
                        other = xs[i] + Math.Sign(xs[neighbor] - xs[i])
                            * Math.Min(space * .8f, Math.Abs(xs[neighbor] - xs[i]) / 3);
                    }
                    canvas.DrawRect(Math.Min(xs[i], other) - paint.StrokeWidth / 2,
                        Math.Min(y, y - direction * space * .5f),
                        Math.Max(xs[i], other) + paint.StrokeWidth / 2,
                        Math.Max(y, y - direction * space * .5f), paint);
                }
            }
        }
        return beamed;
    }
}

