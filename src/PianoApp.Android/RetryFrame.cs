namespace PianoApp.Mobile;

internal readonly record struct RetryFrame(float OffsetDp, float Pulse)
{
    public const int DurationMs = 300;

    public static RetryFrame At(float fraction)
    {
        var progress = Math.Clamp(fraction, 0f, 1f);
        // Two small, damped oscillations, then a short still frame before the dialog.
        var t = Math.Min(1f, progress / .8f);
        var offset = 3f * MathF.Sin(4 * MathF.PI * t) * (1 - t) * (1 - t);
        return new(offset, 4 * progress * (1 - progress));
    }
}
