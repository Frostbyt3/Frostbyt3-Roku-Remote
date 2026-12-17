using System.Diagnostics;
using System.Text;
using Frostbyt3.RokuRemote.Source.Models;

namespace Frostbyt3.RokuRemote.Source.ViewModels;

public class RemoteViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;
    private readonly SemaphoreSlim _commandLock = new(1, 1);

    private string _statusMessage = "Ready";
    private string _keyboardText = string.Empty;
    private bool _isKeyboardVisible;
    private bool _isActive = true;

    public RelayCommand KeyPressCommand { get; }
    public RelayCommand ToggleKeyboardCommand { get; }
    public AsyncRelayCommand SendTextCommand { get; }
    public RelayCommand ChangeDeviceCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }

    public event EventHandler? ChangeDeviceRequested;
    public event EventHandler? SettingsRequested;

    public RemoteViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;

        Device = mainViewModel.ConnectedDevice
            ?? throw new InvalidOperationException(
                "No Roku device is connected."
            );

        KeyPressCommand = new RelayCommand(
            parameter =>
            {
                if (parameter is string key)
                    _ = SendKeyPressAsync(key);
            },
            parameter =>
                _isActive &&
                parameter is string key &&
                !string.IsNullOrWhiteSpace(key)
        );

        ToggleKeyboardCommand = new RelayCommand(
            _ => IsKeyboardVisible = !IsKeyboardVisible,
            _ => _isActive
        );

        SendTextCommand = new AsyncRelayCommand(
            _ => SendTextAsync(),
            _ => _isActive && !string.IsNullOrEmpty(KeyboardText)
        );

        ChangeDeviceCommand = new RelayCommand(
            _ => ChangeDeviceRequested?.Invoke(this, EventArgs.Empty),
            _ => _isActive
        );

        OpenSettingsCommand = new RelayCommand(
            _ => SettingsRequested?.Invoke(this, EventArgs.Empty),
            _ => _isActive
        );
    }

    public RokuDevice Device { get; }

    public string DeviceName => Device.Name;

    public string DeviceModel => Device.ModelName;

    public string DeviceIpAddress => Device.IpAddress;

    public string SoftwareVersion => Device.SoftwareVersion;

    public bool IsTv => Device.IsTv;

    public bool SupportsVolumeControl => Device.IsTv;

    public bool SupportsPowerControl => Device.SupportsPowerControl;

    public bool SupportsFindRemote => Device.SupportsFindRemote;

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string KeyboardText
    {
        get => _keyboardText;
        set
        {
            if (SetProperty(ref _keyboardText, value))
                SendTextCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsKeyboardVisible
    {
        get => _isKeyboardVisible;
        private set => SetProperty(ref _isKeyboardVisible, value);
    }

    public async Task SendKeyPressAsync(string key)
    {
        if (!_isActive || string.IsNullOrWhiteSpace(key))
            return;

        await _commandLock.WaitAsync();

        try
        {
            if (!_isActive)
                return;

            StatusMessage = $"Sending {key}...";

            var success = await _mainViewModel.RemoteService
                .KeyPressAsync(Device, key);

            if (_isActive)
            {
                StatusMessage = success
                    ? "Ready"
                    : $"Unable to send {key}.";
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Remote command failed: {ex}");

            if (_isActive)
                StatusMessage = "Unable to communicate with Roku.";
        }
        finally
        {
            _commandLock.Release();
        }
    }

    private async Task SendTextAsync()
    {
        var text = KeyboardText;

        if (!_isActive || string.IsNullOrEmpty(text))
            return;

        var characters = text.EnumerateRunes().ToArray();
        var sentTextLength = 0;

        await _commandLock.WaitAsync();

        try
        {
            for (var index = 0; index < characters.Length; index++)
            {
                if (!_isActive)
                    return;

                StatusMessage = $"Typing {index + 1} of {characters.Length}...";

                var success = await _mainViewModel.RemoteService
                    .KeyPressAsync(Device, $"Lit_{characters[index]}");

                if (!success)
                {
                    if (_isActive)
                    {
                        // Keep only the unsent suffix so retrying cannot duplicate
                        // characters that the Roku already accepted.
                        if (KeyboardText == text && sentTextLength > 0)
                            KeyboardText = text[sentTextLength..];

                        StatusMessage = "Unable to finish typing on Roku.";
                    }

                    return;
                }

                sentTextLength += characters[index].Utf16SequenceLength;
            }

            if (_isActive)
            {
                // Preserve any edits made while the captured text was sending.
                if (KeyboardText == text)
                    KeyboardText = string.Empty;

                StatusMessage = "Ready";
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Roku text input failed: {ex}");

            if (_isActive)
                StatusMessage = "Unable to communicate with Roku.";
        }
        finally
        {
            _commandLock.Release();
        }
    }

    public void Deactivate()
    {
        _isActive = false;

        KeyPressCommand.RaiseCanExecuteChanged();
        ToggleKeyboardCommand.RaiseCanExecuteChanged();
        SendTextCommand.RaiseCanExecuteChanged();
        ChangeDeviceCommand.RaiseCanExecuteChanged();
        OpenSettingsCommand.RaiseCanExecuteChanged();
    }
}
