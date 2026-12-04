using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace ITWorkboard.App;

public partial class MainWindow : Window
{
    private readonly ShellViewModel model;
    private string? railLayout;
    private bool pointerNavigation;
    private bool sidebarCollapsed;
    private readonly DispatcherTimer calendarTimer = new() { Interval = TimeSpan.FromMinutes(1) };

    internal MainWindow(ShellViewModel model)
    {
        this.model = model;
        InitializeComponent();
        DataContext = model;
        model.PropertyChanged += OnModelChanged;
        Loaded += OnLoaded;
        SizeChanged += (_, _) =>
        {
            UpdateRail();
            LayoutDetail();
        };
        Closing += ConfirmWindowClosing;
        calendarTimer.Tick += (_, _) =>
        {
            if (model.IsReady) model.Board.CheckCalendar();
            if (model.IsReady && model.SelectedPage == WorkboardPage.Reports) model.Reports.CheckCalendar();
            if (model.IsReady && model.SelectedPage == WorkboardPage.Insights) model.Insights.CheckCalendar();
        };
        Closed += (_, _) =>
        {
            calendarTimer.Stop();
            model.PropertyChanged -= OnModelChanged;
            model.Dispose();
        };
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        UpdateRail();
        calendarTimer.Start();
        await model.InitializeCommand.ExecuteAsync(null);
    }

    private void OnModelChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ShellViewModel.IsReady) or nameof(ShellViewModel.IsTicketBusy)
            or nameof(ShellViewModel.IsSavingAppearance))
        {
            CommandManager.InvalidateRequerySuggested();
        }

        if (model.IsReady && e.PropertyName is nameof(ShellViewModel.IsReady) or nameof(ShellViewModel.SelectedPage))
        {
            LayoutDetail();
            UpdateTicketToast();
            if (pointerNavigation && e.PropertyName == nameof(ShellViewModel.SelectedPage))
            {
                WorkspaceMotion.Page(PageViewport, PageOffset);
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
                {
                    if (NavigationList.ItemContainerGenerator.ContainerFromIndex((int)model.SelectedPage) is ListBoxItem item &&
                        item.Template.FindName("ActiveLine", item) is UIElement line)
                        WorkspaceMotion.Feedback(line);
                });
                pointerNavigation = false;
            }
            RestoreNavigationFocus();
        }
        else if (e.PropertyName == nameof(ShellViewModel.StartupMessage))
        {
            RaiseLiveRegion(StartupStatus);
        }
    }

    private void TrackPointerNavigation(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source &&
            ItemsControl.ContainerFromElement(NavigationList, source) is ListBoxItem { IsSelected: false })
        {
            pointerNavigation = true;
            Dispatcher.BeginInvoke(() => pointerNavigation = false, DispatcherPriority.Input);
        }
    }

    private void RestoreNavigationFocus()
    {
        Dispatcher.BeginInvoke(() =>
            (NavigationList.ItemContainerGenerator.ContainerFromIndex((int)model.SelectedPage) as ListBoxItem)?.Focus());
    }

    private void LiveFeedbackChanged(object sender, DataTransferEventArgs e)
    {
        RaiseLiveRegion((UIElement)sender);
    }

    internal static void RaiseLiveRegion(UIElement element)
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged))
        {
            UIElementAutomationPeer.CreatePeerForElement(element)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }

    internal void AnimateTheme()
    {
        if (IsLoaded) WorkspaceMotion.Flash(ThemeVeil, 0.30, 280);
    }

    private void AnimateCount(object sender, DataTransferEventArgs e)
    {
        if (sender is UIElement { IsVisible: true } count) WorkspaceMotion.Feedback(count);
    }

    private void ShowTicketToast(object sender, DataTransferEventArgs e)
    {
        UpdateTicketToast();
        if (TicketToast.Visibility != Visibility.Visible) return;
        WorkspaceMotion.Feedback(TicketToast);
        RaiseLiveRegion(TicketToastText);
    }

    private void UpdateTicketToast()
    {
        TicketToast.Visibility = model.IsReady && model.SelectedPage is (WorkboardPage.Board or WorkboardPage.Insights) &&
            !string.IsNullOrWhiteSpace(TicketToastText.Text) ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateStartupMotion(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (StartupSweep is not null) WorkspaceMotion.Shimmer(StartupSkeleton, StartupSweep);
    }

    private void ToggleRail(object sender, RoutedEventArgs e)
    {
        sidebarCollapsed = !sidebarCollapsed;
        UpdateRail(animate: true);
    }

    private void UpdateRail(bool animate = false)
    {
        var top = ActualWidth < 900;
        var canToggle = ActualWidth >= 1200;
        var layout = top ? "Top" : canToggle && !sidebarCollapsed ? "Full" : "Icon";
        if (layout == railLayout)
        {
            return;
        }

        railLayout = layout;
        var full = layout == "Full";
        DockPanel.SetDock(Rail, top ? Dock.Top : Dock.Left);
        WorkspaceMotion.Sidebar(Rail, top ? double.NaN : full ? 248 : 72, animate);
        Rail.BorderThickness = top ? new Thickness(0, 0, 0, 1) : new Thickness(0, 0, 1, 0);
        Brand.Visibility = top ? Visibility.Collapsed : Visibility.Visible;
        BrandMark.Visibility = full || !canToggle ? Visibility.Visible : Visibility.Collapsed;
        BrandName.Visibility = full ? Visibility.Visible : Visibility.Collapsed;
        RailToggle.Visibility = canToggle ? Visibility.Visible : Visibility.Collapsed;
        RailToggle.Content = full ? "\uE700" : "\uE76C";
        PaletteButton.Visibility = Brand.Visibility;
        PaletteShortcut.Visibility = BrandName.Visibility;
        PaletteLabel.Visibility = BrandName.Visibility;
        PaletteGlyph.Margin = full ? new Thickness(0, 0, 8, 0) : new Thickness(0);
        NavigationList.Tag = layout;
        var panel = (ItemsPanelTemplate)FindResource(top ? "HorizontalNavigation" : "VerticalNavigation");
        if (NavigationList.ItemsPanel != panel)
        {
            var hadFocus = NavigationList.IsKeyboardFocusWithin;
            NavigationList.ItemsPanel = panel;
            if (hadFocus)
            {
                RestoreNavigationFocus();
            }
        }
    }

    private void CloseWorkspace(object sender, RoutedEventArgs e) => Close();

    private void CanFocusSearch(object sender, CanExecuteRoutedEventArgs e) =>
        e.CanExecute = model.IsReady && PageViewport.IsEnabled && model.SelectedPage is WorkboardPage.Board or WorkboardPage.Handoff;

    private void FocusSearch(object sender, ExecutedRoutedEventArgs e)
    {
        var name = model.SelectedPage == WorkboardPage.Handoff ? "HandoffSearchInput" : "BoardSearchInput";
        var search = VisualChildren<TextBox>(PageViewport).FirstOrDefault(box => box.Name == name);
        if (search is null) return;

        search.Focus();
        search.SelectAll();
    }
}
