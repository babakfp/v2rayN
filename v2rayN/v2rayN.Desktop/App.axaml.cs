using v2rayN.Desktop.Common;
using v2rayN.Desktop.Views;

namespace v2rayN.Desktop;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);

        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var viewLocator = SimpleViewLocator.Instance;
        DataTemplates.Add(viewLocator);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (!Design.IsDesignMode && Program.StartupErrorMessage is { } startupErrorMessage)
            {
                desktop.MainWindow = new StartupErrorWindow(startupErrorMessage);
                base.OnFrameworkInitializationCompleted();
                return;
            }

            if (!Design.IsDesignMode)
            {
                AppManager.Instance.InitComponents();
                DataContext = StatusBarViewModel.Instance;
                InitializeTraySelectionMenus(StatusBarViewModel.Instance);
            }

            var mainWindowViewModel = new MainWindowViewModel();
            var mainWindow = (MainWindow)viewLocator.Build(mainWindowViewModel);
            mainWindow.ViewModel = mainWindowViewModel;
            desktop.MainWindow = mainWindow;

            if (OperatingSystem.IsMacOS())
            {
                Current?.TryGetFeature<IActivatableLifetime>()?.Activated += OnMacOSActivated;
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void InitializeTraySelectionMenus(StatusBarViewModel viewModel)
    {
        var trayIcon = TrayIcon.GetIcons(Current).FirstOrDefault();
        if (trayIcon?.Menu is not NativeMenu trayMenu)
        {
            return;
        }

        var routingMenu = new NativeMenu();
        var routingItem = new NativeMenuItem
        {
            Header = ResUI.menuRouting,
            Menu = routingMenu
        };
        var serverMenu = new NativeMenu();
        var serverItem = new NativeMenuItem
        {
            Header = ResUI.menuServers,
            Menu = serverMenu
        };

        trayMenu.Items.Insert(0, routingItem);
        trayMenu.Items.Insert(1, serverItem);

        void RefreshMenus()
        {
            routingMenu.Items.Clear();
            foreach (var routing in viewModel.RoutingItems)
            {
                var item = new NativeMenuItem { Header = routing.Remarks };
                item.Click += (_, _) => viewModel.SelectedRouting = routing;
                routingMenu.Items.Add(item);
            }

            serverMenu.Items.Clear();
            foreach (var server in viewModel.Servers)
            {
                var item = new NativeMenuItem { Header = server.Text };
                item.Click += (_, _) => viewModel.SelectedServer = server;
                serverMenu.Items.Add(item);
            }

            routingItem.IsVisible = viewModel.BlRouting && routingMenu.Items.Count > 0;
            serverItem.IsVisible = viewModel.BlServers && serverMenu.Items.Count > 0;
        }

        viewModel.RoutingItems.CollectionChanged += (_, _) => Dispatcher.UIThread.Post(RefreshMenus);
        viewModel.Servers.CollectionChanged += (_, _) => Dispatcher.UIThread.Post(RefreshMenus);
        viewModel.WhenAnyValue(x => x.BlRouting, x => x.BlServers)
            .Subscribe(_ => Dispatcher.UIThread.Post(RefreshMenus));
        RefreshMenus();
    }

    #region MacOS Activation

    private void OnMacOSActivated(object? sender, ActivatedEventArgs args)
    {
        if (args.Kind != ActivationKind.Reopen)
        {
            return;
        }

        if ((ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow is not MainWindow mainWindow)
        {
            return;
        }

        var isMiniaturized = MacAppUtils.IsWindowMiniaturized(mainWindow);

        Dispatcher.UIThread.Post(() =>
        {
            if (isMiniaturized)
            {
                RestoreMacOSAccessoryPolicyAfterMiniaturize(mainWindow);
                mainWindow.ShowHideWindow(true);
                return;
            }

            if (!AppManager.Instance.Config.UiItem.MacOSShowInDock)
            {
                MacAppUtils.SetActivationPolicyAccessory();
            }

            mainWindow.ShowHideWindow(true);
        });
    }

    private static void RestoreMacOSAccessoryPolicyAfterMiniaturize(MainWindow mainWindow)
    {
        if (AppManager.Instance.Config.UiItem.MacOSShowInDock)
        {
            return;
        }

        mainWindow
            .GetObservable(Window.WindowStateProperty)
            .Skip(1)
            .Where(state => state != WindowState.Minimized)
            .Take(1)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => QueueMacOSAccessoryPolicyRestore(mainWindow));
    }

    private static void QueueMacOSAccessoryPolicyRestore(MainWindow mainWindow)
    {
        // AppKit may keep isMiniaturized set until the Dock restore animation finishes.
        DispatcherTimer.RunOnce(() => RestoreMacOSAccessoryPolicy(mainWindow), TimeSpan.FromMilliseconds(300));
    }

    private static void RestoreMacOSAccessoryPolicy(MainWindow mainWindow)
    {
        if (AppManager.Instance.Config.UiItem.MacOSShowInDock || MacAppUtils.IsWindowMiniaturized(mainWindow))
        {
            return;
        }

        MacAppUtils.SetActivationPolicyAccessory();
        mainWindow.Activate();
        mainWindow.Focus();
    }

    #endregion MacOS Activation

    #region App Event

    private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject != null)
        {
            Logging.SaveLog("CurrentDomain_UnhandledException", (Exception)e.ExceptionObject);
        }
    }

    private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Logging.SaveLog("TaskScheduler_UnobservedTaskException", e.Exception);
    }

    private async void MenuAddServerViaClipboardClick(object? sender, EventArgs e)
    {
        try
        {
            if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: not null })
            {
                AppEvents.AddServerViaClipboardRequested.Publish();
                await Task.Delay(1000);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog("MenuAddServerViaClipboardClick", ex);
        }
    }

    private async void MenuExit_Click(object? sender, EventArgs e)
    {
        await AppManager.Instance.AppExitAsync(false);
        AppManager.Instance.Shutdown(true);
    }

    #endregion App Event
}
