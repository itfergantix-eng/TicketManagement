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
    private readonly DispatcherTimer calendarTimer = new() { Interval = TimeSpan.FromMinutes(1) };

    internal MainWindow(ShellViewModel model)
    {
        InitializeComponent();
        this.model = model;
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
            RestoreNavigationFocus();
        }
        else if (e.PropertyName == nameof(ShellViewModel.StartupMessage))
        {
            RaiseLiveRegion(StartupStatus);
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

    private void UpdateRail()
    {
        var layout = ActualWidth < 900 ? "Top" : ActualWidth < 1200 ? "Icon" : "Full";
        if (layout == railLayout)
        {
            return;
        }

        railLayout = layout;
        var top = layout == "Top";
        DockPanel.SetDock(Rail, top ? Dock.Top : Dock.Left);
        Rail.Width = top ? double.NaN : layout == "Full" ? 208 : 62;
        Rail.BorderThickness = top ? new Thickness(0, 0, 0, 1) : new Thickness(0, 0, 1, 0);
        Brand.Visibility = layout == "Full" ? Visibility.Visible : Visibility.Collapsed;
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
