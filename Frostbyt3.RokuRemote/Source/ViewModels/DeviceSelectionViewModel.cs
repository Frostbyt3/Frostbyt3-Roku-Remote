using System.Collections.ObjectModel;
using System.Net;
using System.Net.Sockets;
using Frostbyt3.RokuRemote.Source.Models;

namespace Frostbyt3.RokuRemote.Source.ViewModels;

public class DeviceSelectionViewModel : ViewModelBase
{
    private readonly MainViewModel _mainViewModel;

    private CancellationTokenSource? _operationCts;
    private RokuDevice? _selectedDevice;
    private string _manualIpAddress = string.Empty;
    private string _statusMessage = "Searching for Roku devices...";
    private bool _isBusy;

    public ObservableCollection<RokuDevice> Devices { get; } = new();

    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand ConnectCommand { get; }
    public AsyncRelayCommand ManualConnectCommand { get; }
    public AsyncRelayCommand SavePreferencesCommand { get; }
    public RelayCommand CancelCommand { get; }

    public event EventHandler? DeviceConnected;

    public DeviceSelectionViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;

        RefreshCommand = new AsyncRelayCommand(
            _ => DiscoverDevicesAsync(),
            _ => !IsBusy
        );

        ConnectCommand = new AsyncRelayCommand(
            _ => ConnectSelectedDeviceAsync(),
            _ => !IsBusy && SelectedDevice != null
        );

        ManualConnectCommand = new AsyncRelayCommand(
            _ => ConnectManuallyAsync(),
            _ => !IsBusy && IsValidManualIpAddress
        );

        SavePreferencesCommand = new AsyncRelayCommand(
            _ => SavePreferencesAsync()
        );

        CancelCommand = new RelayCommand(
            _ => _operationCts?.Cancel(),
            _ => IsBusy
        );
    }

    public RokuDevice? SelectedDevice
    {
        get => _selectedDevice;
        set
        {
            if (SetProperty(ref _selectedDevice, value))
                ConnectCommand.RaiseCanExecuteChanged();
        }
    }

    public string ManualIpAddress
    {
        get => _manualIpAddress;
        set
        {
            if (SetProperty(ref _manualIpAddress, value))
            {
                OnPropertyChanged(nameof(IsValidManualIpAddress));

                ManualConnectCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsValidManualIpAddress =>
        IPAddress.TryParse(ManualIpAddress.Trim(), out var address)
        && address.AddressFamily == AddressFamily.InterNetwork;

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                ConnectCommand.RaiseCanExecuteChanged();
                ManualConnectCommand.RaiseCanExecuteChanged();
                CancelCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool AutoReconnect
    {
        get => _mainViewModel.AutoReconnect;
        set
        {
            if (_mainViewModel.AutoReconnect == value)
                return;

            _mainViewModel.AutoReconnect = value;

            OnPropertyChanged();
        }
    }

    public bool HasDevices => Devices.Count > 0;

    public async Task InitializeAsync()
    {
        await RunOperationAsync(async cancellationToken =>
        {
            if (AutoReconnect && _mainViewModel.LastDevice != null)
            {
                StatusMessage =
                    $"Reconnecting to {_mainViewModel.LastDevice.Name}...";

                if (await TryConnectAsync(
                    _mainViewModel.LastDevice,
                    cancellationToken))
                {
                    return;
                }
            }

            await DiscoverDevicesCoreAsync(
                AutoReconnect,
                cancellationToken
            );
        });
    }

    public Task DiscoverDevicesAsync()
    {
        return RunOperationAsync(cancellationToken =>
            DiscoverDevicesCoreAsync(false, cancellationToken)
        );
    }

    private async Task DiscoverDevicesCoreAsync(
        bool attemptAutoReconnect,
        CancellationToken cancellationToken)
    {
        StatusMessage = "Searching for Roku devices...";

        var previousDeviceId = SelectedDevice?.DeviceId
            ?? _mainViewModel.LastDevice?.DeviceId;

        SelectedDevice = null;

        Devices.Clear();

        OnPropertyChanged(nameof(HasDevices));

        var devices = await _mainViewModel.DiscoveryService
            .DiscoverDevicesAsync(
                cancellationToken: cancellationToken
            );

        cancellationToken.ThrowIfCancellationRequested();

        foreach (var device in devices)
            Devices.Add(device);

        OnPropertyChanged(nameof(HasDevices));

        SelectedDevice = Devices.FirstOrDefault(device =>
            string.Equals(
                device.DeviceId,
                previousDeviceId,
                StringComparison.OrdinalIgnoreCase
            )
        );

        if (attemptAutoReconnect && SelectedDevice != null)
        {
            if (await TryConnectAsync(
                SelectedDevice,
                cancellationToken))
            {
                return;
            }
        }

        StatusMessage = Devices.Count switch
        {
            0 => "No Roku devices found on your network.",
            1 => "Found 1 Roku device.",
            _ => $"Found {Devices.Count} Roku devices."
        };
    }

    private Task ConnectSelectedDeviceAsync()
    {
        var device = SelectedDevice;

        if (device == null)
            return Task.CompletedTask;

        return RunOperationAsync(async cancellationToken =>
        {
            await TryConnectAsync(device, cancellationToken);
        });
    }

    private Task ConnectManuallyAsync()
    {
        if (!IsValidManualIpAddress)
            return Task.CompletedTask;

        var ipAddress = IPAddress.Parse(
            ManualIpAddress.Trim()
        ).ToString();

        return RunOperationAsync(async cancellationToken =>
        {
            StatusMessage = $"Connecting to {ipAddress}...";

            var device = await _mainViewModel.DiscoveryService
                .GetDeviceInfoAsync(
                    ipAddress,
                    cancellationToken: cancellationToken
                );

            if (device == null)
            {
                StatusMessage =
                    $"Unable to find a Roku device at {ipAddress}.";

                return;
            }

            await TryConnectAsync(device, cancellationToken);
        });
    }

    private async Task<bool> TryConnectAsync(
        RokuDevice device,
        CancellationToken cancellationToken)
    {
        StatusMessage = $"Connecting to {device.Name}...";

        var success = await _mainViewModel.ConnectAsync(
            device,
            cancellationToken
        );

        if (!success)
        {
            StatusMessage = $"Unable to connect to {device.Name}.";

            return false;
        }

        StatusMessage = $"Connected to {device.Name}.";

        DeviceConnected?.Invoke(this, EventArgs.Empty);

        return true;
    }

    private async Task SavePreferencesAsync()
    {
        var success = await _mainViewModel.SaveSettingsAsync();

        if (!success)
            StatusMessage = "Unable to save preferences.";
    }

    private async Task RunOperationAsync(
        Func<CancellationToken, Task> operation)
    {
        if (IsBusy)
            return;

        using var cts = new CancellationTokenSource();

        _operationCts = cts;

        IsBusy = true;

        try
        {
            await operation(cts.Token);
        }
        catch (OperationCanceledException)
            when (cts.IsCancellationRequested)
        {
            StatusMessage = "Operation canceled.";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Device selection operation failed: {ex}"
            );

            StatusMessage = "An unexpected error occurred.";
        }
        finally
        {
            _operationCts = null;

            IsBusy = false;
        }
    }
}