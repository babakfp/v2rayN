using Avalonia.Win32.Input;
using GlobalHotKeys;

namespace v2rayN.Desktop.Manager;

public sealed class HotkeyManager
{
    private static readonly Lazy<HotkeyManager> _instance = new(() => new());
    public static HotkeyManager Instance = _instance.Value;
    private readonly Dictionary<int, List<EGlobalHotkey>> _hotkeyTriggerDic = new();

    [SupportedOSPlatform("windows")]
    private GlobalHotKeys.HotKeyManager? _hotKeyManager;

    private Config? _config;

    private event Action<EGlobalHotkey>? _updateFunc;

    private bool _isPause;

    public bool IsPause
    {
        get => _isPause;
        set
        {
            if (_isPause == value)
            {
                return;
            }

            _isPause = value;
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            if (value)
            {
                Stop();
            }
            else if (_config is not null && _updateFunc is not null)
            {
                Register();
            }
        }
    }

    [SupportedOSPlatform("windows")]
    public void Init(Config config, Action<EGlobalHotkey> updateFunc)
    {
        _config = config;
        _updateFunc = updateFunc;

        Register();
    }

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        Stop();
    }

    [SupportedOSPlatform("windows")]
    private void Register()
    {
        Stop();

        var registrations = new List<(VirtualKeyCode Key, Modifiers Modifiers, EGlobalHotkey Hotkey)>();
        foreach (var item in _config.GlobalHotkeys)
        {
            if (item.KeyCode is null or 0)
            {
                continue;
            }

            var key = (VirtualKeyCode)KeyInterop.VirtualKeyFromKey((Key)item.KeyCode);
            var modifiers = Modifiers.None;
            if (item.Control)
            {
                modifiers |= Modifiers.Control;
            }
            if (item.Shift)
            {
                modifiers |= Modifiers.Shift;
            }
            if (item.Alt)
            {
                modifiers |= Modifiers.Alt;
            }

            registrations.Add((key, modifiers, item.EGlobalHotkey));
        }

        if (registrations.Count == 0)
        {
            return;
        }

        _hotKeyManager = new GlobalHotKeys.HotKeyManager();
        foreach (var group in registrations.GroupBy(item => (item.Key, item.Modifiers)))
        {
            var result = _hotKeyManager.Register(group.Key.Key, group.Key.Modifiers);
            if (result?.IsSuccessful == true)
            {
                _hotkeyTriggerDic.Add(result.Id, group.Select(item => item.Hotkey).Distinct().ToList());
            }
        }

        _hotKeyManager.HotKeyPressed += OnNext;
    }

    [SupportedOSPlatform("windows")]
    private void Stop()
    {
        _hotKeyManager?.Dispose();
        _hotKeyManager = null;
        _hotkeyTriggerDic.Clear();
    }

    private void OnNext(HotKey key)
    {
        if (_updateFunc == null || IsPause)
        {
            return;
        }

        if (_hotkeyTriggerDic.TryGetValue(key.Id, out var values))
        {
            foreach (var value in values)
            {
                _updateFunc(value);
            }
        }
    }
}
