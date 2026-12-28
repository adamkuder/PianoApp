using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Views;
using Android.Widget;

namespace PianoApp.Mobile;

public partial class MainActivity
{
    private readonly Color catalogSub = Color.Rgb(179, 194, 213);
    private readonly Color catalogTint = Color.Rgb(36, 63, 69);
    private readonly Color catalogBase = Color.Rgb(16, 27, 42);

    private ListView CatalogList(IListAdapter adapter)
    {
        var list = new ListView(this)
        {
            Adapter = adapter,
            Divider = new ColorDrawable(Color.Transparent),
            DividerHeight = D(9),
            Selector = new ColorDrawable(Color.Transparent),
            ItemsCanFocus = true
        };
        list.SetPadding(0, 0, 0, D(12));
        list.SetClipToPadding(false);
        return list;
    }

    private LinearLayout CatalogPage()
    {
        var page = Column(0);
        page.FocusableInTouchMode = true;
        page.SetPadding(D(16), D(5), D(16), 0);
        return page;
    }

    private LinearLayout CatalogHeader(LinearLayout page, TextView heading, LinearLayout tools, TextView? caption = null)
    {
        var header = RowLayout();
        var labels = Column(0);
        heading.Typeface = Typeface.DefaultBold;
        heading.LetterSpacing = -.025f;
        heading.SetPadding(0, 0, 0, 0);
        labels.AddView(heading);
        if (caption != null) labels.AddView(caption);
        header.AddView(labels);
        header.AddView(tools);
        page.AddView(header, new LinearLayout.LayoutParams(-1, -2) { BottomMargin = D(10) });
        return header;
    }

    private void AdaptCatalogLayout()
    {
        var config = Resources!.Configuration!;
        var stacked = config.ScreenWidthDp < 610 * Math.Max(1f, config.FontScale);
        foreach (var header in new[] { libraryHeader, lessonHeader })
        {
            header.Orientation = stacked ? Orientation.Vertical : Orientation.Horizontal;
            var labels = (LinearLayout)header.GetChildAt(0)!;
            labels.LayoutParameters = stacked ? new LinearLayout.LayoutParams(-1, -2) { BottomMargin = D(6) }
                : new LinearLayout.LayoutParams(0, -2, 1);
            ((TextView)labels.GetChildAt(0)!).TextSize = stacked ? 20 : 23;
            header.GetChildAt(1)!.LayoutParameters = new LinearLayout.LayoutParams(stacked ? -1 : -2, -2);
        }
        favoritesButton.LayoutParameters = stacked ? new LinearLayout.LayoutParams(0, -2, 1) : new LinearLayout.LayoutParams(-2, -2);
        lessonTabs.LayoutParameters = stacked ? new LinearLayout.LayoutParams(0, -2, 1) : new LinearLayout.LayoutParams(-2, -2);
        for (var i = 0; i < lessonTabs.ChildCount; i++)
        {
            var tab = (Button)lessonTabs.GetChildAt(i)!;
            tab.LayoutParameters = stacked ? new LinearLayout.LayoutParams(0, -1, 1) : new LinearLayout.LayoutParams(-2, -1);
            var padding = D(stacked ? 3 : 10);
            tab.SetPadding(padding, D(4), padding, D(4));
        }
        lessonRows.NotifyDataSetChanged();
        libraryRows.NotifyDataSetChanged();
    }

    private Button CatalogToggle(string label, Action choose, bool standalone = false)
    {
        var tab = Button(label, choose);
        StyleButton(tab);
        tab.TextSize = 13;
        tab.SetPadding(D(10), D(4), D(10), D(4));
        var state = new StateListDrawable();
        state.AddState([global::Android.Resource.Attribute.StateSelected], Surface(catalogTint, 13));
        state.AddState([], standalone ? Surface(panelColor, 13) : new ColorDrawable(Color.Transparent));
        tab.Background = ButtonRipple(state);
        tab.SetTextColor(new global::Android.Content.Res.ColorStateList(
            [[global::Android.Resource.Attribute.StateSelected], []], [accent, foreground]));
        return tab;
    }

    private TextView CatalogText(bool title)
    {
        var text = Label("", title ? 15 : 12);
        text.SetPadding(0, title ? 0 : D(3), 0, 0);
        text.SetMaxLines(2);
        text.Ellipsize = TextUtils.TruncateAt.End;
        if (title)
        {
            text.Typeface = Typeface.DefaultBold;
            text.LetterSpacing = -.015f;
        }
        else text.SetTextColor(catalogSub);
        return text;
    }

    private void AddCatalogText(LinearLayout row, TextView title, TextView detail)
    {
        var labels = Column(0);
        labels.AddView(title);
        labels.AddView(detail);
        row.AddView(labels, new LinearLayout.LayoutParams(0, -2, 1) { LeftMargin = D(14), RightMargin = D(4) });
    }
}
