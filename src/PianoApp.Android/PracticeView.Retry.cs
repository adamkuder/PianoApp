using Android.Animation;
using Android.Graphics;
using PianoApp.Core;

namespace PianoApp.Mobile;

public sealed partial class PracticeView
{
    private ValueAnimator? retryAnimator;
    private MeasureRetry? retryFeedback;
    private RetryFrame retryFrame;
    private Color RetryColor => NightMode ? Color.Rgb(255, 99, 108) : Color.Rgb(207, 32, 52);

    internal void PlayRetryFeedback(MeasureRetry retry, Action completed)
    {
        ClearRetryFeedback();
        retryFeedback = retry;
        if (!IsShown)
        {
            completed();
            return;
        }

        var animator = ValueAnimator.OfFloat(0, 1)!;
        retryAnimator = animator;
        animator.SetDuration(RetryFrame.DurationMs);
        animator.SetInterpolator(new global::Android.Views.Animations.LinearInterpolator());
        animator.Update += (_, _) =>
        {
            if (retryAnimator != animator) return;
            retryFrame = RetryFrame.At(animator.AnimatedFraction);
            Invalidate();
        };
        animator.AnimationEnd += (_, _) =>
        {
            if (retryAnimator != animator) return;
            retryAnimator = null;
            retryFrame = default;
            Invalidate();
            completed();
        };
        animator.Start();
    }

    internal void ClearRetryFeedback()
    {
        // Cancel also dispatches AnimationEnd. Invalidate the callback first.
        var active = retryAnimator;
        retryAnimator = null;
        retryFeedback = null;
        retryFrame = default;
        active?.Cancel();
        Invalidate();
    }
}
