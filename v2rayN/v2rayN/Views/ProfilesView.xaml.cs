using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using v2rayN.Base;
using Point = System.Windows.Point;

namespace v2rayN.Views;

public partial class ProfilesView
{
    private static Config _config;
    private static readonly string _tag = "ProfilesView";
    private int _keyboardSelectionAnchorIndex = -1;
    private int _keyboardSelectionCurrentIndex = -1;
    private bool _changingSelectionFromKeyboard;

    public ProfilesView()
    {
        InitializeComponent();
        lstGroup.MaxHeight = Math.Floor(SystemParameters.WorkArea.Height * 0.20 / 40) * 40;

        _config = AppManager.Instance.Config;

        btnAutofitColumnWidth.Click += BtnAutofitColumnWidth_Click;
        txtServerFilter.PreviewKeyDown += TxtServerFilter_PreviewKeyDown;
        lstProfiles.PreviewMouseWheel += LstProfiles_PreviewMouseWheel;
        lstProfiles.SelectionChanged += LstProfiles_SelectionChanged;
        lstProfiles.LoadingRow += LstProfiles_LoadingRow;
        menuSelectAll.Click += menuSelectAll_Click;
        lstProfiles.ContextMenuOpening += LstProfiles_ContextMenuOpening;
        menuHideColumn.Click += MenuHideColumn_Click;

        if (_config.UiItem.EnableDragDropSort)
        {
            lstProfiles.AllowDrop = true;
            lstProfiles.PreviewMouseLeftButtonDown += LstProfiles_PreviewMouseLeftButtonDown;
            lstProfiles.MouseMove += LstProfiles_MouseMove;
            lstProfiles.DragEnter += LstProfiles_DragEnter;
            lstProfiles.Drop += LstProfiles_Drop;
        }

        this.WhenActivated(disposables =>
        {
            this.WhenAnyValue(v => v.ViewModel.HideProfileScrollBars)
                .Subscribe(ApplyProfileScrollBarVisibility)
                .DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.ProfileItems, v => v.lstProfiles.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedProfile, v => v.lstProfiles.SelectedItem).DisposeWith(disposables);

            this.OneWayBind(ViewModel, vm => vm.SubItems, v => v.lstGroup.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedSub, v => v.lstGroup.SelectedItem).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.ServerFilter, v => v.txtServerFilter.Text).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.AddSubCmd, v => v.btnAddSub).DisposeWith(disposables);

            //servers delete
            this.BindCommand(ViewModel, vm => vm.EditServerCmd, v => v.menuEditServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveServerCmd, v => v.menuRemoveServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveDuplicateServerCmd, v => v.menuRemoveDuplicateServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.CopyServerCmd, v => v.menuCopyServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SetDefaultServerCmd, v => v.menuSetDefaultServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.ShareServerCmd, v => v.menuShareServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GenGroupAllServerCmd, v => v.menuGenGroupAllServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.GenGroupRegionServerCmd, v => v.menuGenGroupRegionServer).DisposeWith(disposables);

            //servers move
            this.OneWayBind(ViewModel, vm => vm.SubItems, v => v.cmbMoveToGroup.ItemsSource).DisposeWith(disposables);
            this.Bind(ViewModel, vm => vm.SelectedMoveToGroup, v => v.cmbMoveToGroup.SelectedItem).DisposeWith(disposables);

            this.BindCommand(ViewModel, vm => vm.MoveTopCmd, v => v.menuMoveTop).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveUpCmd, v => v.menuMoveUp).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveDownCmd, v => v.menuMoveDown).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.MoveBottomCmd, v => v.menuMoveBottom).DisposeWith(disposables);

            //servers ping
            this.BindCommand(ViewModel, vm => vm.MixedTestServerCmd, v => v.menuMixedTestServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.TcpingServerCmd, v => v.menuTcpingServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RealPingServerCmd, v => v.menuRealPingServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.UdpTestServerCmd, v => v.menuUdpTestServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SpeedServerCmd, v => v.menuSpeedServer).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.SortServerResultCmd, v => v.menuSortServerResult).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.RemoveInvalidServerResultCmd, v => v.menuRemoveInvalidServerResult).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.FastRealPingCmd, v => v.btnFastRealPing).DisposeWith(disposables);

            //servers export
            this.BindCommand(ViewModel, vm => vm.Export2ClientConfigCmd, v => v.menuExport2ClientConfig).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ClientConfigClipboardCmd, v => v.menuExport2ClientConfigClipboard).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ShareUrlCmd, v => v.menuExport2ShareUrl).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2ShareUrlBase64Cmd, v => v.menuExport2ShareUrlBase64).DisposeWith(disposables);
            this.BindCommand(ViewModel, vm => vm.Export2InnerUriCmd, v => v.menuExport2InnerUri).DisposeWith(disposables);

            ViewModel.ShowYesNoInteraction.RegisterHandler(interaction =>
            {
                var message = interaction.Input;
                var result = UI.ShowYesNo(message) != MessageBoxResult.No;
                interaction.SetOutput(result);
            }).DisposeWith(disposables);

            ViewModel.SaveFileDialogInteraction.RegisterHandler(async interaction =>
            {
                var viewModel = ViewModel;
                if (viewModel is null)
                {
                    interaction.SetOutput(false);
                    return;
                }
                var profileItem = interaction.Input;
                if (UI.SaveFileDialog(out var fileName, "Config|*.json") != true)
                {
                    interaction.SetOutput(false);
                    return;
                }
                await viewModel.Export2ClientConfigResult(fileName, profileItem);
                interaction.SetOutput(true);
            }).DisposeWith(disposables);

            ViewModel.SetClipboardDataInteraction.RegisterHandler(interaction =>
            {
                var strData = interaction.Input;
                WindowsUtils.SetClipboardData(strData);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.ProfilesFocusInteraction.RegisterHandler(interaction =>
            {
                lstProfiles.Focus();
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.ShareServerInteraction.RegisterHandler(async interaction =>
            {
                var url = interaction.Input;
                if (url.IsNullOrEmpty())
                {
                    interaction.SetOutput(RxVoid.Default);
                    return;
                }
                await ShareServer(url);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.DispatcherRefreshServersBizInteraction.RegisterHandler(interaction =>
            {
                Application.Current?.Dispatcher.Invoke(RefreshServersBiz, DispatcherPriority.Normal);
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            ViewModel.AdjustMainLvColWidthInteraction.RegisterHandler(interaction =>
            {
                AutofitColumnWidth();
                interaction.SetOutput(RxVoid.Default);
            }).DisposeWith(disposables);

            AppEvents.AppExitRequested
              .AsObservable()
              .ObserveOn(RxSchedulers.MainThreadScheduler)
              .Subscribe(_ => StorageUI())
              .DisposeWith(disposables);
        });

        RestoreUI();
    }

    #region Event

    private void GroupContextMenu_Opening(object sender, ContextMenuEventArgs e)
    {
        if (sender is not ListBoxItem { DataContext: SubItem subItem } listBoxItem
            || subItem.Id.IsNullOrEmpty()
            || ViewModel is null)
        {
            e.Handled = true;
            return;
        }

        ViewModel.SelectedSub = subItem;
        listBoxItem.ContextMenu!.DataContext = ViewModel;
    }

    public async Task ShareServer(string url)
    {
        var img = QRCodeWindowsUtils.GetQRCode(url);
        var dialog = new QrcodeView()
        {
            imgQrcode = { Source = img },
            txtContent = { Text = url },
        };

        await DialogHost.Show(dialog, "RootDialog");
    }

    public void RefreshServersBiz()
    {
        if (lstProfiles.SelectedIndex > 0)
        {
            lstProfiles.ScrollIntoView(lstProfiles.SelectedItem, null);
        }
    }

    private void LstProfiles_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_changingSelectionFromKeyboard)
        {
            return;
        }

        if (ViewModel != null)
        {
            ViewModel.SelectedProfiles = lstProfiles.SelectedItems.Cast<ProfileItemModel>().ToList();
        }

        _keyboardSelectionAnchorIndex = lstProfiles.SelectedItems.Count == 0 ? -1 : lstProfiles.SelectedIndex;
        _keyboardSelectionCurrentIndex = _keyboardSelectionAnchorIndex;
    }

    private void LstProfiles_LoadingRow(object? sender, DataGridRowEventArgs e)
    {
        e.Row.Header = $" {e.Row.GetIndex() + 1}";
    }

    private void ApplyProfileScrollBarVisibility(bool hideScrollBars)
    {
        var visibility = hideScrollBars ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Auto;
        ScrollViewer.SetHorizontalScrollBarVisibility(lstProfiles, visibility);
        ScrollViewer.SetVerticalScrollBarVisibility(lstProfiles, visibility);
    }

    private void LstProfiles_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)
            || e.OriginalSource is not DependencyObject source
            || FindAncestor<ScrollViewer>(source) is not { ScrollableWidth: > 0 } scrollViewer)
        {
            return;
        }

        scrollViewer.ScrollToHorizontalOffset(scrollViewer.HorizontalOffset - e.Delta);
        e.Handled = true;
    }

    private void LstProfiles_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_config.UiItem.DoubleClick2Activate)
        {
            ViewModel?.SetDefaultServer();
        }
        else
        {
            ViewModel?.EditServerAsync();
        }
    }

    private async void LstProfiles_ColumnHeader_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not DataGridColumnHeader colHeader || colHeader.TabIndex < 0 || colHeader.Column == null)
        {
            return;
        }

        var colName = ((MyDGTextColumn)colHeader.Column).ExName;
        if (colName == nameof(EServerColName.DelayVal))
        {
            ViewModel?.SortDelayResults();
            if (lstProfiles.Items.Count > 0)
            {
                lstProfiles.ScrollIntoView(lstProfiles.Items[0]);
            }
            return;
        }

        if (ViewModel != null)
        {
            await ViewModel.SortServer(colName);
        }
    }

    private void menuSelectAll_Click(object sender, RoutedEventArgs e)
    {
        lstProfiles.SelectAll();
    }

    private void LstProfiles_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        menuHideColumn.Visibility = Visibility.Collapsed;
        menuHideColumn.IsEnabled = true;
        menuHideColumn.ToolTip = null;
        menuShowColumns.Items.Clear();
        menuShowColumns.Visibility = Visibility.Collapsed;
        menuColumnSeparator.Visibility = Visibility.Collapsed;

        if (FindAncestor<DataGridColumnHeader>(e.OriginalSource as DependencyObject)?.Column is MyDGTextColumn headerColumn)
        {
            if (IsSystemManagedColumn(headerColumn.ExName))
            {
                menuHideColumn.Visibility = Visibility.Visible;
                menuHideColumn.IsEnabled = false;
                menuHideColumn.ToolTip = GetManagedColumnMessage(headerColumn.ExName);
            }
            else
            {
                menuHideColumn.Tag = headerColumn;
                menuHideColumn.Visibility = Visibility.Visible;
            }
        }

        var hiddenColumns = lstProfiles.Columns
            .Cast<MyDGTextColumn>()
            .Where(column => column.Visibility == Visibility.Hidden)
            .ToList();

        foreach (var column in hiddenColumns)
        {
            var menuItem = new MenuItem
            {
                Header = column.Header,
                Height = (double)FindResource("MenuItemHeight"),
                IsEnabled = !IsSystemManagedColumn(column.ExName)
            };
            if (menuItem.IsEnabled)
            {
                menuItem.Tag = column;
                menuItem.Click += MenuShowColumn_Click;
            }
            else
            {
                menuItem.ToolTip = GetManagedColumnMessage(column.ExName);
                ToolTipService.SetShowOnDisabled(menuItem, true);
            }
            menuShowColumns.Items.Add(menuItem);
        }

        if (menuHideColumn.Visibility == Visibility.Visible
            || hiddenColumns.Count > 0)
        {
            menuColumnSeparator.Visibility = Visibility.Visible;
        }
        if (hiddenColumns.Count > 0)
        {
            menuShowColumns.Visibility = Visibility.Visible;
        }
    }

    private static bool IsSystemManagedColumn(string columnName)
    {
        return columnName.StartsWith("to", StringComparison.CurrentCultureIgnoreCase)
            || columnName.Equals("IpInfo", StringComparison.CurrentCultureIgnoreCase);
    }

    private static string GetManagedColumnMessage(string columnName)
    {
        var settingName = columnName.Equals("IpInfo", StringComparison.CurrentCultureIgnoreCase)
            ? ResUI.TbSettingsIPAPIUrl
            : ResUI.TbSettingsStatistics;
        return string.Format(ResUI.menuManagedColumnInfo, settingName);
    }

    private async void MenuHideColumn_Click(object sender, RoutedEventArgs e)
    {
        if (menuHideColumn.Tag is MyDGTextColumn column)
        {
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            column.Visibility = Visibility.Hidden;
            await SaveColumnSettingsAsync();
        }
    }

    private async void MenuShowColumn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: MyDGTextColumn column })
        {
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            var width = GetColumnWidth(column);
            if (width > 0)
            {
                column.Width = new DataGridLength(width);
            }
            else
            {
                column.Width = new DataGridLength(1, DataGridLengthUnitType.Auto);
            }
            column.Visibility = Visibility.Visible;
            await SaveColumnSettingsAsync();
        }
    }

    private async Task SaveColumnSettingsAsync()
    {
        StorageUI();
        if (await ConfigHandler.SaveConfig(_config) != 0)
        {
            Logging.SaveLog("Failed to save profile column settings");
        }
    }

    private int GetColumnWidth(MyDGTextColumn column)
    {
        if (column.ActualWidth > 0)
        {
            return (int)column.ActualWidth;
        }

        var savedWidth = _config.UiItem.MainColumnItem?
            .FirstOrDefault(item => item.Name == column.ExName)?.Width;
        if (savedWidth > 0)
        {
            return savedWidth.Value;
        }

        return column.Width.Value > 0 ? (int)column.Width.Value : 0;
    }

    internal bool HandleShortcut(KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBoxBase)
        {
            return false;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var modifiers = e.KeyboardDevice.Modifiers;

        var isSelectionNavigationKey = key is Key.Up or Key.Down or Key.Home or Key.End or Key.PageUp or Key.PageDown;
        var isCtrlHomeEnd = modifiers == ModifierKeys.Control && (key is Key.Home or Key.End);
        if (isSelectionNavigationKey
            && (modifiers is ModifierKeys.None or ModifierKeys.Shift || isCtrlHomeEnd))
        {
            if (lstProfiles.Items.Count == 0)
            {
                return false;
            }

            var currentIndex = _keyboardSelectionCurrentIndex >= 0
                ? _keyboardSelectionCurrentIndex
                : lstProfiles.SelectedIndex;
            var targetIndex = key switch
            {
                Key.Home => 0,
                Key.End => lstProfiles.Items.Count - 1,
                Key.Up => currentIndex < 0 ? lstProfiles.Items.Count - 1 : currentIndex - 1,
                Key.Down => currentIndex < 0 ? 0 : currentIndex + 1,
                Key.PageUp => MoveByPage(currentIndex, -1),
                Key.PageDown => MoveByPage(currentIndex, 1),
                _ => currentIndex
            };
            targetIndex = Math.Clamp(targetIndex, 0, lstProfiles.Items.Count - 1);
            SelectProfileRange(targetIndex, modifiers == ModifierKeys.Shift);
            lstProfiles.ScrollIntoView(lstProfiles.Items[targetIndex]);
            e.Handled = true;
            return true;
        }

        if (modifiers == ModifierKeys.Control && key == Key.Q)
        {
            ViewModel?.RemoveDuplicateServerCmd.Execute(RxVoid.Default).Subscribe();
            e.Handled = true;
            return true;
        }

        if (modifiers == ModifierKeys.Control && key == Key.I)
        {
            ViewModel?.RemoveInvalidServerResultCmd.Execute(RxVoid.Default).Subscribe();
            e.Handled = true;
            return true;
        }

        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            var handled = true;
            switch (key)
            {
                case Key.A:
                    lstProfiles.SelectAll();
                    break;
                case Key.C:
                    ViewModel?.Export2ShareUrlAsync(false);
                    break;
                case Key.D:
                    ViewModel?.EditServerAsync();
                    break;
                case Key.F:
                    ViewModel?.ShareServerAsync();
                    break;
                case Key.O:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Tcping);
                    break;
                case Key.R:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Realping);
                    break;
                case Key.T:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Speedtest);
                    break;
                case Key.E:
                    ViewModel?.ServerSpeedtest(ESpeedActionType.Mixedtest);
                    break;
                default:
                    handled = false;
                    break;
            }

            e.Handled = handled;
            return handled;
        }

        if (modifiers != ModifierKeys.None)
        {
            return false;
        }

        switch (key)
        {
            case Key.Enter:
                ViewModel?.SetDefaultServer();
                break;
            case Key.Delete:
            case Key.Back:
                ViewModel?.RemoveServerAsync();
                break;
            case Key.T:
                ViewModel?.MoveServer(EMove.Top);
                break;
            case Key.U:
                ViewModel?.MoveServer(EMove.Up);
                break;
            case Key.D:
                ViewModel?.MoveServer(EMove.Down);
                break;
            case Key.B:
                ViewModel?.MoveServer(EMove.Bottom);
                break;
            case Key.Escape:
                if (_keyboardSelectionCurrentIndex >= 0
                    && _keyboardSelectionCurrentIndex < lstProfiles.Items.Count)
                {
                    SelectProfileRange(_keyboardSelectionCurrentIndex, false);
                }
                else
                {
                    lstProfiles.UnselectAll();
                    _keyboardSelectionAnchorIndex = -1;
                    _keyboardSelectionCurrentIndex = -1;
                    if (ViewModel != null)
                    {
                        ViewModel.SelectedProfiles = [];
                    }
                }
                ViewModel?.ServerSpeedtestStop();
                return true;
            default:
                return false;
        }

        e.Handled = true;
        return true;
    }

    private int MoveByPage(int currentIndex, int direction)
    {
        var index = currentIndex < 0 ? (direction > 0 ? 0 : lstProfiles.Items.Count - 1) : currentIndex;
        var rowHeight = lstProfiles.RowHeight;
        if (double.IsNaN(rowHeight) || rowHeight <= 0)
        {
            rowHeight = lstProfiles.ItemContainerGenerator.ContainerFromIndex(index) is DataGridRow row
                && row.ActualHeight > 0
                    ? row.ActualHeight
                    : 24;
        }

        var headerHeight = double.IsNaN(lstProfiles.ColumnHeaderHeight) ? 28 : lstProfiles.ColumnHeaderHeight;
        var pageSize = Math.Max(1, (int)((lstProfiles.ActualHeight - headerHeight) / rowHeight));
        return index + direction * pageSize;
    }

    private void SelectProfileRange(int targetIndex, bool extendSelection)
    {
        if (!extendSelection || _keyboardSelectionAnchorIndex < 0)
        {
            _keyboardSelectionAnchorIndex = targetIndex;
        }

        _changingSelectionFromKeyboard = true;
        try
        {
            lstProfiles.SelectedItems.Clear();
            var startIndex = extendSelection
                ? Math.Min(_keyboardSelectionAnchorIndex, targetIndex)
                : targetIndex;
            var endIndex = extendSelection
                ? Math.Max(_keyboardSelectionAnchorIndex, targetIndex)
                : targetIndex;
            for (var index = startIndex; index <= endIndex; index++)
            {
                lstProfiles.SelectedItems.Add(lstProfiles.Items[index]);
            }
        }
        finally
        {
            _changingSelectionFromKeyboard = false;
        }

        _keyboardSelectionCurrentIndex = targetIndex;
        if (ViewModel != null)
        {
            ViewModel.SelectedProfiles = lstProfiles.SelectedItems.Cast<ProfileItemModel>().ToList();
        }
    }

    private void BtnAutofitColumnWidth_Click(object sender, RoutedEventArgs e)
    {
        AutofitColumnWidth();
    }

    private void AutofitColumnWidth()
    {
        try
        {
            foreach (var it in lstProfiles.Columns)
            {
                it.Width = new DataGridLength(1, DataGridLengthUnitType.Auto);
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private void TxtServerFilter_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Return)
        {
            ViewModel?.RefreshServers();
        }
    }

    #endregion Event

    #region UI

    private void RestoreUI()
    {
        try
        {
            var lvColumnItem = _config.UiItem.MainColumnItem.OrderBy(t => t.Index).ToList();
            var displayIndex = 0;
            foreach (var item in lvColumnItem)
            {
                foreach (var item2 in lstProfiles.Columns.Cast<MyDGTextColumn>())
                {
                    if (item2.ExName == item.Name)
                    {
                        if (item.Width < 0)
                        {
                            item2.Visibility = Visibility.Hidden;
                        }
                        else
                        {
                            item2.Width = item.Width;
                            item2.DisplayIndex = displayIndex++;
                        }
                        if (item.Name.StartsWith("to", StringComparison.CurrentCultureIgnoreCase))
                        {
                            item2.Visibility = _config.GuiItem.EnableStatistics ? Visibility.Visible : Visibility.Hidden;
                        }
                        if (item.Name.Equals("IpInfo", StringComparison.CurrentCultureIgnoreCase))
                        {
                            item2.Visibility = _config.SpeedTestItem.IPAPIUrl.IsNotEmpty() && !_config.UiItem.HideColumnIpInfo ? Visibility.Visible : Visibility.Hidden;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private void StorageUI()
    {
        try
        {
            List<ColumnItem> lvColumnItem = [];
            foreach (var item2 in lstProfiles.Columns.Cast<MyDGTextColumn>())
            {
                lvColumnItem.Add(new()
                {
                    Name = item2.ExName,
                    Width = item2.Visibility == Visibility.Visible ? GetColumnWidth(item2) : -1,
                    Index = item2.DisplayIndex
                });
            }
            _config.UiItem.MainColumnItem = lvColumnItem;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    #endregion UI

    #region Drag and Drop

    private Point startPoint = new();
    private int startIndex = -1;
    private readonly string formatData = "ProfileItemModel";

    /// <summary>
    /// Helper to search up the VisualTree
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="current"></param>
    /// <returns></returns>
    private static T? FindAncestor<T>(DependencyObject current) where T : DependencyObject
    {
        do
        {
            if (current is T)
            {
                return (T)current;
            }
            current = VisualTreeHelper.GetParent(current);
        }
        while (current != null);
        return null;
    }

    private void LstProfiles_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Get current mouse position
        startPoint = e.GetPosition(null);
    }

    private void LstProfiles_MouseMove(object sender, MouseEventArgs e)
    {
        // Get the current mouse position
        var mousePos = e.GetPosition(null);
        var diff = startPoint - mousePos;

        if (e.LeftButton == MouseButtonState.Pressed &&
            (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                   Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance))
        {
            // Get the dragged Item
            if (sender is not DataGrid listView)
            {
                return;
            }

            var listViewItem = FindAncestor<DataGridRow>((DependencyObject)e.OriginalSource);
            if (listViewItem == null)
            {
                return;           // Abort
            }
            // Find the data behind the ListViewItem
            var item = (ProfileItemModel)listView.ItemContainerGenerator.ItemFromContainer(listViewItem);
            if (item == null)
            {
                return;                   // Abort
            }
            // Initialize the drag & drop operation
            startIndex = lstProfiles.SelectedIndex;
            DataObject dragData = new(formatData, item);
            DragDrop.DoDragDrop(listViewItem, dragData, DragDropEffects.Copy | DragDropEffects.Move);
        }
    }

    private void LstProfiles_DragEnter(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(formatData) || sender != e.Source)
        {
            e.Effects = DragDropEffects.None;
        }
    }

    private void LstProfiles_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(formatData) && sender == e.Source)
        {
            // Get the drop Item destination
            if (sender is not DataGrid listView)
            {
                return;
            }

            var listViewItem = FindAncestor<DataGridRow>((DependencyObject)e.OriginalSource);
            if (listViewItem == null)
            {
                // Abort
                e.Effects = DragDropEffects.None;
                return;
            }
            // Find the data behind the Item
            var item = (ProfileItemModel)listView.ItemContainerGenerator.ItemFromContainer(listViewItem);
            if (item == null)
            {
                return;
            }
            // Move item into observable collection
            // (this will be automatically reflected to lstView.ItemsSource)
            e.Effects = DragDropEffects.Move;

            ViewModel?.MoveServerTo(startIndex, item);

            startIndex = -1;
        }
    }

    #endregion Drag and Drop
}
