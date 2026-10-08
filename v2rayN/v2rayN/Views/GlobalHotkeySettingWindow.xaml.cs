using System.Windows.Controls;
using v2rayN.Manager;

namespace v2rayN.Views;

public partial class GlobalHotkeySettingWindow
{
    private static readonly HashSet<Key> ModifierKeySet =
    [
        Key.LeftCtrl, Key.RightCtrl,
        Key.LeftShift, Key.RightShift,
        Key.LeftAlt, Key.RightAlt,
        Key.LWin, Key.RWin
    ];

    private static readonly HashSet<Key> ClearHotkeyKeys = [Key.Back, Key.Delete];

    private static readonly HashSet<Key> UnsupportedHotkeyKeys =
    [
        Key.None, Key.Escape, Key.Back, Key.Delete, Key.F12,
        Key.LWin, Key.RWin, Key.System, Key.ImeProcessed,
        Key.DeadCharProcessed, Key.Cancel, Key.Sleep
    ];

    private static readonly HashSet<Key> AltReservedHotkeyKeys = [Key.Tab, Key.F4, Key.Space];

    private readonly List<object> _textBoxKeyEventItem = [];
    private readonly Dictionary<EGlobalHotkey, KeyEventItem> _savedHotkeys;

    public GlobalHotkeySettingWindow()
    {
        InitializeComponent();

        var savedHotkeys = AppManager.Instance.Config.GlobalHotkeys;
        _savedHotkeys = Enum.GetValues<EGlobalHotkey>()
            .ToDictionary(
                key => key,
                key => CopyKeyEventItem(savedHotkeys.FirstOrDefault(item => item.EGlobalHotkey == key)
                    ?? new KeyEventItem { EGlobalHotkey = key }));

        btnReset.Click += btnReset_Click;

        HotkeyManager.Instance.Pause();
        Closed += (s, e) => HotkeyManager.Instance.Resume();

        this.WhenActivated(disposables =>
        {
            this.BindCommand(ViewModel, vm => vm.SaveCmd, v => v.btnSave).DisposeWith(disposables);
            BindingData();
        });
        WindowsUtils.SetDarkBorder(this, AppManager.Instance.Config.UiItem.CurrentTheme);

        Init();
    }

    private void Init()
    {
        _textBoxKeyEventItem.Add(txtGlobalHotkey0);
        _textBoxKeyEventItem.Add(txtGlobalHotkey1);
        _textBoxKeyEventItem.Add(txtGlobalHotkey2);
        _textBoxKeyEventItem.Add(txtGlobalHotkey3);
        _textBoxKeyEventItem.Add(txtGlobalHotkey4);

        for (var index = 0; index < _textBoxKeyEventItem.Count; index++)
        {
            var sender = _textBoxKeyEventItem[index];
            if (sender is not TextBox txtBox)
            {
                continue;
            }
            txtBox.Tag = (EGlobalHotkey)index;
            txtBox.PreviewKeyDown += TxtGlobalHotkey_PreviewKeyDown;
        }
    }

    private void TxtGlobalHotkey_PreviewKeyDown(object? sender, KeyEventArgs e)
    {
        e.Handled = true;
        if (sender is not TextBox txtBox)
        {
            return;
        }
        if (ViewModel == null)
        {
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            RestoreSavedHotkey((EGlobalHotkey)txtBox.Tag);
            return;
        }

        var item = ViewModel.GetKeyEventItem((EGlobalHotkey)txtBox.Tag);
        if (ClearHotkeyKeys.Contains(key))
        {
            ClearKeyEventItem(item);
            BindingData();
            return;
        }

        var modifiers = Keyboard.Modifiers;
        if (IsModifierKey(key))
        {
            return;
        }

        if (!IsAllowedHotkey(key, modifiers))
        {
            NoticeManager.Instance.Enqueue(ResUI.InvalidGlobalHotkey);
            BindingData();
            return;
        }

        var previous = CopyKeyEventItem(item);
        var conflictingItem = Enum.GetValues<EGlobalHotkey>()
            .Where(otherKey => otherKey != item.EGlobalHotkey)
            .Select(ViewModel.GetKeyEventItem)
            .FirstOrDefault(other => HasHotkey(other)
                && other.KeyCode == (int)key
                && other.Alt == modifiers.HasFlag(ModifierKeys.Alt)
                && other.Control == modifiers.HasFlag(ModifierKeys.Control)
                && other.Shift == modifiers.HasFlag(ModifierKeys.Shift));

        if (conflictingItem != null)
        {
            CopyKeyEventItem(previous, conflictingItem);
        }

        item.KeyCode = (int)key;
        item.Alt = modifiers.HasFlag(ModifierKeys.Alt);
        item.Control = modifiers.HasFlag(ModifierKeys.Control);
        item.Shift = modifiers.HasFlag(ModifierKeys.Shift);
        BindingData();
    }

    private void RestoreSavedHotkey(EGlobalHotkey hotkey)
    {
        if (ViewModel == null)
        {
            return;
        }

        CopyKeyEventItem(_savedHotkeys[hotkey], ViewModel.GetKeyEventItem(hotkey));
        BindingData();
    }

    private static bool IsModifierKey(Key key)
    {
        return ModifierKeySet.Contains(key);
    }

    private static bool IsAllowedHotkey(Key key, ModifierKeys modifiers)
    {
        if (UnsupportedHotkeyKeys.Contains(key))
        {
            return false;
        }

        if ((modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift)) == ModifierKeys.None)
        {
            return false;
        }

        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            return false;
        }

        return !modifiers.HasFlag(ModifierKeys.Alt) || !AltReservedHotkeyKeys.Contains(key);
    }

    private static bool HasHotkey(KeyEventItem item)
    {
        return item.KeyCode.HasValue && item.KeyCode.Value != (int)Key.None;
    }

    private static KeyEventItem CopyKeyEventItem(KeyEventItem item)
    {
        return new()
        {
            EGlobalHotkey = item.EGlobalHotkey,
            Alt = item.Alt,
            Control = item.Control,
            Shift = item.Shift,
            KeyCode = item.KeyCode
        };
    }

    private static void CopyKeyEventItem(KeyEventItem source, KeyEventItem destination)
    {
        destination.Alt = source.Alt;
        destination.Control = source.Control;
        destination.Shift = source.Shift;
        destination.KeyCode = source.KeyCode;
    }

    private static void ClearKeyEventItem(KeyEventItem item)
    {
        item.Alt = false;
        item.Control = false;
        item.Shift = false;
        item.KeyCode = null;
    }

    private void BindingData()
    {
        foreach (var sender in _textBoxKeyEventItem)
        {
            if (sender is not TextBox txtBox)
            {
                continue;
            }

            var item = ViewModel?.GetKeyEventItem((EGlobalHotkey)txtBox.Tag);
            txtBox.Text = KeyEventItemToString(item);
        }
    }

    private void btnReset_Click(object sender, RoutedEventArgs e)
    {
        ViewModel?.ResetKeyEventItem();
        BindingData();
    }

    private string KeyEventItemToString(KeyEventItem? item)
    {
        if (item == null)
        {
            return string.Empty;
        }
        var res = new StringBuilder();

        if (item.Control)
        {
            res.Append($"{ModifierKeys.Control} + ");
        }

        if (item.Shift)
        {
            res.Append($"{ModifierKeys.Shift} + ");
        }

        if (item.Alt)
        {
            res.Append($"{ModifierKeys.Alt} + ");
        }

        if (item.KeyCode != null && (Key)item.KeyCode != Key.None)
        {
            res.Append($"{(Key)item.KeyCode}");
        }

        return res.ToString();
    }
}
