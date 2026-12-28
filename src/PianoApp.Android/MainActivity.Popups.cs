using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Views;
using Android.Views.InputMethods;
using Android.Widget;
using PianoApp.Core;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private readonly HashSet<StudioPopup> popups = [];
    private readonly Color coral = Color.Rgb(255, 166, 168);
    private readonly Color warningPanel = Color.Rgb(66, 39, 51);

    // Keep the title and actions in place. Only the form between them scrolls.
    private sealed class StudioPopup
    {
        private readonly MainActivity host;
        private readonly Dialog dialog;
        private readonly LinearLayout root, content, footer;
        private readonly ScrollView scroll;
        private readonly int maxWidth;
        private LinearLayout? tabs;
        private ScrollView? tabScroll;
        private TextView? validation;
        public LinearLayout Body { get; }
        public Action? Cancelled { get; set; }
        public Action? Closed { get; set; }

        public StudioPopup(MainActivity owner, string title, int icon, string? subtitle = null, int width = 496,
            bool warning = false, bool editor = false)
        {
            host = owner;
            maxWidth = width;
            dialog = new Dialog(owner, Resource.Style.StudioDialog);
            dialog.SetTitle(title);
            dialog.SetCanceledOnTouchOutside(true);
            dialog.CancelEvent += (_, _) => Cancelled?.Invoke();
            dialog.DismissEvent += (_, _) =>
            {
                owner.popups.Remove(this);
                Closed?.Invoke();
            };
            var window = dialog.Window!;
            window.SetBackgroundDrawable(new InsetDrawable(owner.Surface(owner.catalogBase, 22), owner.D(8)));
            window.SetSoftInputMode(SoftInput.AdjustResize | SoftInput.StateHidden);

            root = owner.Column(0);
            root.FocusableInTouchMode = true;
            var header = owner.RowLayout();
            header.SetPadding(owner.D(16), owner.D(6), owner.D(6), owner.D(6));
            var symbol = owner.PopupIcon(icon, warning);
            header.AddView(symbol, new LinearLayout.LayoutParams(owner.D(36), owner.D(36)));
            var labels = owner.Column(0);
            var heading = owner.Label(title, 19);
            heading.Typeface = Typeface.DefaultBold;
            heading.LetterSpacing = -.02f;
            heading.SetPadding(0, 0, 0, 0);
            heading.SetMaxLines(2);
            heading.Ellipsize = TextUtils.TruncateAt.End;
            labels.AddView(heading);
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                var sub = owner.CatalogText(false);
                sub.Text = subtitle;
                sub.SetSingleLine();
                labels.AddView(sub);
            }
            header.AddView(labels, new LinearLayout.LayoutParams(0, -2, 1) { LeftMargin = owner.D(12) });
            header.AddView(owner.Icon(Resource.Drawable.studio_close, Localizer.Text("Zamknij"), dialog.Cancel), owner.IconSize());
            root.AddView(header);

            Body = owner.Column(0);
            scroll = new ScrollView(owner) { ScrollBarStyle = ScrollbarStyles.InsideInset };
            var stack = owner.Column(0);
            stack.AddView(Body);
            scroll.AddView(stack);
            content = owner.Column(0);
            content.SetPadding(owner.D(16), 0, owner.D(16), 0);
            content.AddView(scroll);
            root.AddView(content, new LinearLayout.LayoutParams(-1, -2, 1));
            footer = owner.RowLayout();
            root.AddView(footer);
            if (editor)
            {
                // On short landscape windows the IME can leave less than one field
                // visible. Let the buttons scroll too, without reparenting the input.
                root.LayoutChange += (_, _) =>
                {
                    if (root.Height == 0) return;
                    var density = host.Resources!.DisplayMetrics!.Density;
                    var scrollActions = PopupLayout.ScrollActions(root.Height / density, header.Height / density,
                        footer.Height / density, host.Resources.Configuration!.FontScale);
                    var destination = scrollActions ? stack : root;
                    if (footer.Parent == destination) return;
                    root.Post(() =>
                    {
                        if (!dialog.IsShowing || footer.Parent == destination) return;
                        ((ViewGroup)footer.Parent!).RemoveView(footer);
                        var inset = scrollActions ? 0 : host.D(16);
                        footer.SetPadding(inset, host.D(10), inset, host.D(14));
                        destination.AddView(footer, new LinearLayout.LayoutParams(-1, -2));
                    });
                };
            }
            dialog.SetContentView(root);
        }

        public void Show()
        {
            if (host.IsDestroyed || host.IsFinishing) return;
            if (footer.ChildCount == 0) root.SetPadding(0, 0, 0, host.D(16));
            else footer.SetPadding(host.D(16), host.D(10), host.D(16), host.D(14));
            Resize();
            host.popups.Add(this);
            dialog.Show();
        }

        public void Dismiss() => dialog.Dismiss();

        public void Resize()
        {
            var configuration = host.Resources!.Configuration!;
            var layout = PopupLayout.ForScreen(configuration.ScreenWidthDp, configuration.ScreenHeightDp,
                configuration.FontScale, maxWidth);
            dialog.Window!.SetLayout(host.D(layout.Width), ViewGroup.LayoutParams.WrapContent);
            if (tabs == null || tabScroll == null) return;
            var wide = layout.SideTabs;
            content.Orientation = wide ? Orientation.Horizontal : Orientation.Vertical;
            tabs.Orientation = wide ? Orientation.Vertical : Orientation.Horizontal;
            tabScroll.LayoutParameters = wide
                ? new LinearLayout.LayoutParams(host.D(146), -2) { RightMargin = host.D(12) }
                : new LinearLayout.LayoutParams(-1, -2) { BottomMargin = host.D(10) };
            scroll.LayoutParameters = wide ? new LinearLayout.LayoutParams(0, -2, 1)
                : new LinearLayout.LayoutParams(-1, -2, 1);
            for (var i = 0; i < tabs.ChildCount; i++)
            {
                var tab = (Button)tabs.GetChildAt(i)!;
                tab.Gravity = wide ? GravityFlags.Left | GravityFlags.CenterVertical : GravityFlags.Center;
                tab.LayoutParameters = wide ? new LinearLayout.LayoutParams(-1, -2) { BottomMargin = host.D(5) }
                    : new LinearLayout.LayoutParams(0, -1, 1);
                tab.SetCompoundDrawablesWithIntrinsicBounds(wide ? sections[i].Icon : 0, 0, 0, 0);
            }
            // Avoid the dialog jumping between tall and short pages.
            content.SetMinimumHeight(host.D(layout.MinContentHeight));
        }

        private (string Title, int Icon, View Page)[] sections = [];

        public void Sections(params (string Title, int Icon, View Page)[] pages)
        {
            sections = pages;
            tabs = host.Column(0);
            tabScroll = new ScrollView(host);
            tabScroll.AddView(tabs);
            content.AddView(tabScroll, 0);
            foreach (var section in sections)
            {
                var tab = host.CatalogToggle(section.Title, () => Select(section.Page));
                tab.CompoundDrawablePadding = host.D(9);
                tabs.AddView(tab);
                Body.AddView(section.Page);
            }
            Select(sections[0].Page);

            void Select(View selected)
            {
                for (var i = 0; i < sections.Length; i++)
                {
                    var current = sections[i].Page == selected;
                    var tab = (Button)tabs.GetChildAt(i)!;
                    tab.Selected = current;
                    tab.Typeface = current ? Typeface.DefaultBold : Typeface.Default;
                    sections[i].Page.Visibility = current ? ViewStates.Visible : ViewStates.Gone;
                }
                scroll.ScrollTo(0, 0);
                if (dialog.IsShowing) host.EnterPage(selected, back: false);
            }
        }

        public void Secondary(string label, Action? action = null) => AddAction(label, action, false, false, true);
        public void Primary(string label, Action? action = null, bool destructive = false, bool dismiss = true)
            => AddAction(label, action, true, destructive, dismiss);

        private void AddAction(string label, Action? action, bool primary, bool destructive, bool dismiss)
        {
            var button = host.Button(label, () =>
            {
                if (!dialog.IsShowing) return;
                if (!primary && action == null) { dialog.Cancel(); return; }
                if (dismiss) dialog.Dismiss();
                action?.Invoke();
            });
            host.StyleButton(button, primary);
            button.TextSize = 14;
            button.Typeface = Typeface.DefaultBold;
            button.SetPadding(host.D(7), host.D(6), host.D(7), host.D(6));
            if (primary)
            {
                button.Background = host.ButtonRipple(host.Surface(destructive ? host.coral : host.accent, 14));
                if (destructive) button.SetTextColor(Color.Rgb(59, 23, 33));
            }
            footer.AddView(button, new LinearLayout.LayoutParams(0, -1, 1)
                { LeftMargin = footer.ChildCount == 0 ? 0 : host.D(10) });
        }

        public void Item(int icon, string title, Action action, string? detail = null, bool selected = false)
        {
            host.AddPopupItem(Body, icon, title, () =>
            {
                if (!dialog.IsShowing) return;
                dialog.Dismiss();
                action();
            }, detail, selected);
        }

        public void Error(string message)
        {
            if (validation == null)
            {
                validation = host.Label("", 14);
                validation.SetTextColor(host.coral);
                validation.Background = host.Surface(host.warningPanel, 12);
                validation.SetPadding(host.D(12), host.D(10), host.D(12), host.D(10));
                validation.AccessibilityLiveRegion = AccessibilityLiveRegion.Polite;
                Body.AddView(validation, host.PopupSpacing(Body));
            }
            validation.Text = message;
            root.RequestFocus();
            (host.GetSystemService(InputMethodService) as InputMethodManager)?.HideSoftInputFromWindow(root.WindowToken, 0);
            validation.Post(() => validation.RequestRectangleOnScreen(
                new Rect(0, 0, validation.Width, validation.Height), true));
        }
    }

    private LinearLayout.LayoutParams PopupSpacing(LinearLayout parent, int gap = 9)
        => new(-1, -2) { TopMargin = parent.ChildCount > 0 ? D(gap) : 0 };

    private ImageView PopupIcon(int drawable, bool warning = false)
    {
        var symbol = new ImageView(this) { Background = Surface(warning ? warningPanel : catalogTint, 12) };
        symbol.SetImageResource(drawable);
        symbol.ImageTintList = global::Android.Content.Res.ColorStateList.ValueOf(warning ? coral : accent);
        symbol.SetPadding(D(7), D(7), D(7), D(7));
        return symbol;
    }

    private void AddPopupItem(LinearLayout body, int icon, string title, Action action,
        string? detail = null, bool selected = false)
    {
        var item = RowLayout();
        item.Focusable = true;
        item.Click += (_, _) => action();
        item.SetPadding(D(12), D(9), D(12), D(9));
        item.SetMinimumHeight(D(56));
        item.Background = ButtonRipple(Surface(selected ? catalogTint : panelColor, 14));
        item.Selected = selected;
        item.StateListAnimator = global::Android.Animation.AnimatorInflater.LoadStateListAnimator(this, Resource.Animator.press);
        item.AddView(PopupIcon(icon), new LinearLayout.LayoutParams(D(36), D(36)));
        var labels = Column(0);
        var name = Label(title, 15);
        name.Typeface = Typeface.DefaultBold;
        name.SetPadding(0, 0, 0, 0);
        labels.AddView(name);
        if (!string.IsNullOrEmpty(detail))
        {
            var caption = CatalogText(false);
            caption.Text = detail;
            labels.AddView(caption);
        }
        item.AddView(labels, new LinearLayout.LayoutParams(0, -2, 1) { LeftMargin = D(12), RightMargin = D(8) });
        var next = new ImageView(this);
        next.SetImageResource(selected ? Resource.Drawable.studio_check : Resource.Drawable.studio_right);
        item.AddView(next);
        body.AddView(item, PopupSpacing(body));
    }

    private TextView PopupMessage(LinearLayout body, string message, bool secondary = false)
    {
        var text = Label(message, secondary ? 13 : 15);
        text.SetLineSpacing(D(2), 1.06f);
        text.SetTextColor(secondary ? catalogSub : foreground);
        text.SetPadding(D(2), D(4), D(2), D(5));
        body.AddView(text, PopupSpacing(body, 6));
        return text;
    }

    private LinearLayout OptionsCard(LinearLayout form, string? title = null)
    {
        var card = Column(12);
        card.Background = Surface(panelColor, 15);
        if (!string.IsNullOrEmpty(title))
        {
            var heading = Label(title, 15);
            heading.Typeface = Typeface.DefaultBold;
            heading.SetPadding(D(2), 0, 0, D(8));
            card.AddView(heading);
        }
        form.AddView(card, PopupSpacing(form, 10));
        return card;
    }

    private EditText PopupInput(LinearLayout parent, string label, string value, InputTypes type = InputTypes.ClassText)
    {
        var name = Label(label, 13);
        name.SetTextColor(catalogSub);
        parent.AddView(name, PopupSpacing(parent, 5));
        var input = new EditText(this)
        {
            Id = View.GenerateViewId(), Text = value, InputType = type, TextSize = 15,
            BackgroundTintList = null, ImeOptions = (ImeAction)ImeFlags.NoExtractUi
        };
        name.LabelFor = input.Id;
        input.SetTextColor(foreground);
        input.SetHintTextColor(muted);
        var active = Surface(catalogBase, 12);
        active.SetStroke(D(2), accent);
        var background = new StateListDrawable();
        background.AddState([global::Android.Resource.Attribute.StateFocused], active);
        background.AddState([], Surface(catalogBase, 12));
        input.Background = background;
        input.SetMinimumHeight(D(48));
        input.SetPadding(D(12), D(9), D(12), D(9));
        parent.AddView(input);
        return input;
    }

    private void ShowGuide(string title, string message, int icon)
    {
        var popup = new StudioPopup(this, title, icon, width: 580);
        foreach (var paragraph in message.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var card = OptionsCard(popup.Body);
            if (paragraph.Length > 3 && char.IsDigit(paragraph[0]) && paragraph[1..3] == ". ")
            {
                var row = RowLayout();
                var number = Label(paragraph[..1], 15);
                number.Gravity = GravityFlags.Center;
                number.Typeface = Typeface.DefaultBold;
                number.SetTextColor(accent);
                number.Background = Surface(catalogTint, 17);
                number.SetPadding(0, 0, 0, 0);
                row.AddView(number, new LinearLayout.LayoutParams(D(34), D(34)) { Gravity = GravityFlags.Top });
                var copy = Label(paragraph[3..], 14);
                copy.SetLineSpacing(D(2), 1.06f);
                row.AddView(copy, new LinearLayout.LayoutParams(0, -2, 1) { LeftMargin = D(12) });
                card.AddView(row);
            }
            else PopupMessage(card, paragraph, popup.Body.ChildCount > 1);
        }
        popup.Primary(Localizer.Text("Zamknij"));
        popup.Show();
    }

    private void Alert(string title, string message, int? icon = null, bool warning = false)
    {
        var popup = new StudioPopup(this, title, warning ? Resource.Drawable.dialog_warning : icon ?? Resource.Drawable.dialog_info, warning: warning);
        PopupMessage(popup.Body, message);
        popup.Primary("OK");
        popup.Show();
    }

    private TextView? notice;
    private int noticeVersion;

    private void ShowNotice(string message, bool warning = true)
    {
        if (IsDestroyed || IsFinishing || notice == null) return;
        var version = ++noticeVersion;
        var box = notice;
        box.Animate()!.Cancel();
        box.Background = Surface(warning ? warningPanel : catalogTint, 14);
        box.SetTextColor(warning ? coral : accent);
        box.SetCompoundDrawablesWithIntrinsicBounds(warning ? Resource.Drawable.dialog_warning : Resource.Drawable.studio_check, 0, 0, 0);
        box.Text = message;
        box.Visibility = ViewStates.Visible;
        box.Alpha = 0;
        box.TranslationY = D(10);
        box.Animate()!.Alpha(1)!.TranslationY(0)!.SetDuration(130)!.Start();
        handler.PostDelayed(() =>
        {
            if (version != noticeVersion || IsDestroyed) return;
            box.Animate()!.Alpha(0)!.SetDuration(115)!
                .WithEndAction(new Java.Lang.Runnable(() => { if (version == noticeVersion) box.Visibility = ViewStates.Gone; }))!.Start();
        }, warning ? 3800 : 2400);
    }
}
