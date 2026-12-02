using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ITWorkboard.App;

public enum MotionRole { None, Card, Press, Search, Dropdown, Filter, Modal }

public static class WorkspaceMotion
{
    private const int PressTime = 120;
    private const int HoverTime = 160;
    private const int DropdownTime = 200;
    private const int ModalTime = 280;
    private const int SidebarTime = 300;
    private const int PageTime = 320;

    public static bool Enabled => SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast;

    public static readonly DependencyProperty RoleProperty = DependencyProperty.RegisterAttached(
        "Role", typeof(MotionRole), typeof(WorkspaceMotion), new PropertyMetadata(MotionRole.None, RoleChanged));
    public static MotionRole GetRole(DependencyObject element) => (MotionRole)element.GetValue(RoleProperty);
    public static void SetRole(DependencyObject element, MotionRole value) => element.SetValue(RoleProperty, value);

    public static void Enter(UIElement element, TranslateTransform? offset = null)
        => Reveal(element, offset, offset is null ? PageTime : DropdownTime, offset is null ? 0 : 11, 0.80);

    internal static void Page(UIElement element, TranslateTransform offset) => Reveal(element, offset, PageTime, 8, 0.83);

    internal static void Feedback(UIElement element) => Reveal(element, null, DropdownTime, 0, 0.68);

    internal static void Flash(UIElement element, double opacity, int milliseconds)
    {
        element.BeginAnimation(UIElement.OpacityProperty, null);
        if (Enabled) element.BeginAnimation(UIElement.OpacityProperty, Animation(opacity, 0, milliseconds));
    }

    internal static void Sidebar(FrameworkElement rail, double width, bool animate)
    {
        var previous = rail.ActualWidth;
        rail.BeginAnimation(FrameworkElement.WidthProperty, null);
        rail.Width = width;
        if (animate && Enabled && previous > 0 && double.IsFinite(width))
            rail.BeginAnimation(FrameworkElement.WidthProperty, Animation(previous, width, SidebarTime));
    }

    internal static void Shimmer(FrameworkElement track, TranslateTransform offset)
    {
        offset.BeginAnimation(TranslateTransform.XProperty, null);
        if (!track.IsVisible || !Enabled) return;
        offset.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-80, 340, TimeSpan.FromMilliseconds(1050))
        {
            RepeatBehavior = RepeatBehavior.Forever
        });
    }

    private static void Reveal(UIElement element, TranslateTransform? offset, int duration, double distance, double opacity)
    {
        element.BeginAnimation(UIElement.OpacityProperty, null);
        offset?.BeginAnimation(TranslateTransform.XProperty, null);
        if (!Enabled) return;
        element.BeginAnimation(UIElement.OpacityProperty, Animation(opacity, 1, duration));
        offset?.BeginAnimation(TranslateTransform.XProperty, Animation(distance, 0, duration));
    }

    private static void RoleChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not FrameworkElement target) return;
        Hook(target, (MotionRole)e.OldValue, false);
        Hook(target, (MotionRole)e.NewValue, true);
    }

    private static void Hook(FrameworkElement element, MotionRole role, bool attach)
    {
        switch (role)
        {
            case MotionRole.Card:
                if (attach) { element.MouseEnter += OnHover; element.MouseLeave += OnHover; }
                else { element.MouseEnter -= OnHover; element.MouseLeave -= OnHover; }
                break;
            case MotionRole.Press:
                if (attach) { element.PreviewMouseLeftButtonDown += OnPress; element.PreviewMouseLeftButtonUp += OnPress; element.MouseLeave += OnRelease; }
                else { element.PreviewMouseLeftButtonDown -= OnPress; element.PreviewMouseLeftButtonUp -= OnPress; element.MouseLeave -= OnRelease; }
                break;
            case MotionRole.Search:
                if (attach) element.GotKeyboardFocus += OnSearchFocus;
                else element.GotKeyboardFocus -= OnSearchFocus;
                break;
            case MotionRole.Dropdown when element is ComboBox combo:
                if (attach) combo.DropDownOpened += OnDropDown;
                else combo.DropDownOpened -= OnDropDown;
                break;
            case MotionRole.Filter when element is Expander expander:
                if (attach) expander.Expanded += OnExpanded;
                else expander.Expanded -= OnExpanded;
                break;
            case MotionRole.Modal:
                if (attach) element.Loaded += OnModal;
                else element.Loaded -= OnModal;
                break;
        }
    }

    private static void OnHover(object sender, MouseEventArgs e)
    {
        if (sender is not Control { Template: { } template } card ||
            template.FindName("CardOffset", card) is not TranslateTransform offset) return;
        var to = Enabled && card.IsMouseOver ? -2 : 0;
        var from = offset.Y;
        offset.BeginAnimation(TranslateTransform.YProperty, null);
        offset.Y = to;
        if (Enabled && from != to) offset.BeginAnimation(TranslateTransform.YProperty, Animation(from, to, HoverTime));
    }

    private static void OnPress(object sender, MouseButtonEventArgs e) =>
        AnimatePress((FrameworkElement)sender, e.ButtonState == MouseButtonState.Pressed);

    private static void OnRelease(object sender, MouseEventArgs e) => AnimatePress((FrameworkElement)sender, false);

    private static void AnimatePress(FrameworkElement element, bool pressed)
    {
        if (element is not Control { Template: { } template } control ||
            template.FindName("PlateScale", control) is not ScaleTransform scale) return;
        var value = Enabled && pressed ? 0.975 : 1;
        Scale(scale, value, PressTime);
    }

    private static void OnSearchFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox { Template: { } template } search &&
            template.FindName("FocusGlow", search) is Border glow)
            Flash(glow, 0.65, HoverTime);
    }

    private static void OnDropDown(object? sender, EventArgs e)
    {
        if (sender is ComboBox { Template: { } template } combo &&
            template.FindName("PART_Popup", combo) is Popup { Child: UIElement content })
            Reveal(content, null, DropdownTime, 0, 0.72);
    }

    private static void OnExpanded(object sender, RoutedEventArgs e)
    {
        if (sender is Expander { Template: { } template } expander && ReferenceEquals(sender, e.Source) &&
            template.FindName("ExpandSite", expander) is UIElement content)
            Reveal(content, null, HoverTime, 0, 0.72);
    }

    private static void OnModal(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { RenderTransform: ScaleTransform scale } panel || !Enabled ||
            InputManager.Current.MostRecentInputDevice is not MouseDevice) return;
        Reveal(panel, null, ModalTime, 0, 0.73);
        var settle = Animation(0.965, 1, ModalTime);
        settle.EasingFunction = new BackEase { Amplitude = 0.22, EasingMode = EasingMode.EaseOut };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, settle);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, settle);
    }

    private static void Scale(ScaleTransform scale, double value, int duration)
    {
        var previous = scale.ScaleX;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        scale.ScaleX = value;
        scale.ScaleY = value;
        if (!Enabled || previous == value) return;
        var animation = Animation(previous, value, duration);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private static DoubleAnimation Animation(double from, double to, int milliseconds) =>
        new(from, to, TimeSpan.FromMilliseconds(milliseconds))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
}
