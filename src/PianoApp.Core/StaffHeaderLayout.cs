namespace PianoApp.Core;

// Coordinates shared by both staves. Bravura's widths below are in half staff spaces.
public readonly record struct StaffHeaderLayout(float ClefX, float Unit, float MeterCenter, float MusicLeft,
    float Cursor, float BarInset, float AccidentalBarInset)
{
    // The wider bass clef spans 5.472 units, a sharp 1.992, and the widest time digit 3.76.
    private const float ClefWidth = 5.5f, SignWidth = 2f, SignAdvance = 2.5f, DigitWidth = 3.8f;
    private const float Gap = 1.75f;

    public float SignX(int index) => ClefX + (ClefWidth + Gap + index * SignAdvance) * Unit;
    public float DigitCenter(int index, int digits) => MeterCenter + (index - (digits - 1) / 2f) * DigitWidth * Unit;

    public static StaffHeaderLayout Fit(float width, float density, float staffStep, float symbolStep,
        int signCount, int meterDigits)
    {
        var meterLeft = ClefWidth + Gap;
        if (signCount > 0) meterLeft += (signCount - 1) * SignAdvance + SignWidth + Gap;
        var meterWidth = meterDigits * DigitWidth;
        var total = meterLeft + (meterDigits > 0 ? meterWidth + Gap : 0);

        // Shrink the header glyphs together on narrow screens. Pitches still use the full staff step.
        var clefX = Math.Min(16 * density, width * .08f);
        // Even at 250% zoom, leave room for the first barline, accidental and whole note.
        var available = Math.Clamp(width - 200 * density, width * .375f, width * .5f);
        var unit = Math.Min(staffStep, (available - clefX) / total);
        var musicLeft = clefX + total * unit;
        var rightMargin = Math.Min(52 * density, (width - musicLeft) * .3f);
        // A whole note extends 1.688 units left of the cursor, its accidental another 2.6.
        var barInset = Math.Max(2 * staffStep, 2.1f * symbolStep);
        var accidentalBarInset = Math.Max(barInset, 4.7f * symbolStep);
        var lead = Math.Max(20 * density, accidentalBarInset + Math.Max(density, staffStep * .2f));
        var cursor = Math.Min(musicLeft + lead, width - rightMargin);
        return new(clefX, unit, clefX + (meterLeft + meterWidth / 2) * unit, musicLeft, cursor, barInset, accidentalBarInset);
    }
}
