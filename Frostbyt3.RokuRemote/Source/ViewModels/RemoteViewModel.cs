using System.Diagnostics;
using Frostbyt3.RokuRemote.Source.Models;

namespace Frostbyt3.RokuRemote.Source.ViewModels;

public class RemoteViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;
    private readonly SemaphoreSlim _commandLock = new(1, 1);

    private string _statusMessage = "Ready";
    private bool _isActive = true;

    public RelayCommand KeyPressCommand { get; }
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

    public void Deactivate()
    {
        _isActive = false;

        KeyPressCommand.RaiseCanExecuteChanged();
        ChangeDeviceCommand.RaiseCanExecuteChanged();
        OpenSettingsCommand.RaiseCanExecuteChanged();
    }
}