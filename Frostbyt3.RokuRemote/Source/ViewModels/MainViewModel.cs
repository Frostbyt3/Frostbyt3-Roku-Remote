using System.Diagnostics;
using Frostbyt3.RokuRemote.Source.Models;
using Frostbyt3.RokuRemote.Source.Services;

namespace Frostbyt3.RokuRemote.Source.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly RokuDiscoveryService _discoveryService = new();
    private readonly RokuRemoteService _remoteService = new();
    private readonly SettingsService _settingsService = new();

    private readonly SemaphoreSlim _settingsLock = new(1, 1);

    private AppSettings _settings = new();
    private ViewModelBase? _currentView;
    private RokuDevice? _connectedDevice;
    private bool _isInitializing;
    private bool _isInitialized;

    public ViewModelBase? CurrentView
    {
        get => _currentView;
        private set => SetProperty(ref _currentView, value);
    }

    public RokuDevice? ConnectedDevice
    {
        get => _connectedDevice;
        private set
        {
            if (SetProperty(ref _connectedDevice, value))
            {
                OnPropertyChanged(nameof(IsConnected));
                OnPropertyChanged(nameof(WindowTitle));
            }
        }
    }

    public bool IsConnected => ConnectedDevice != null;

    public bool IsInitializing
    {
        get => _isInitializing;
        private set => SetProperty(ref _isInitializing, value);
    }

    public string WindowTitle => ConnectedDevice != null
        ? $"Frostbyt3 Roku Remote - {ConnectedDevice.Name}"
        : "Frostbyt3 Roku Remote";

    public bool AutoReconnect
    {
        get => _settings.AutoReconnect;
        set
        {
            if (_settings.AutoReconnect == value)
                return;

            _settings.AutoReconnect = value;

            OnPropertyChanged();
        }
    }

    public RokuDevice? LastDevice => _settings.LastDevice;

    public RokuDiscoveryService DiscoveryService => _discoveryService;

    public RokuRemoteService RemoteService => _remoteService;

    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        if (IsInitializing || _isInitialized)
            return;

        IsInitializing = true;

        try
        {
            _settings = await _settingsService.LoadAsync(
                cancellationToken
            );

            OnPropertyChanged(nameof(AutoReconnect));
            OnPropertyChanged(nameof(LastDevice));

            cancellationToken.ThrowIfCancellationRequested();

            await ShowDeviceSelectionAsync(true);

            _isInitialized = true;

            Debug.WriteLine("MainViewModel initialized.");
        }
        finally
        {
            IsInitializing = false;
        }
    }

    public async Task<bool> ConnectAsync(
        RokuDevice device,
        CancellationToken cancellationToken = default)
    {
        var verifiedDevice = await _discoveryService.GetDeviceInfoAsync(
            device.IpAddress,
            device.Port,
            cancellationToken
        );

        if (verifiedDevice == null)
        {
            Debug.WriteLine($"Unable to connect to {device.Name}.");

            return false;
        }

        if (!string.Equals(
            verifiedDevice.DeviceId,
            device.DeviceId,
            StringComparison.OrdinalIgnoreCase))
        {
            Debug.WriteLine("Roku device identity mismatch.");

            return false;
        }

        cancellationToken.ThrowIfCancellationRequested();

        ConnectedDevice = verifiedDevice;

        _settings.LastDevice = verifiedDevice;

        OnPropertyChanged(nameof(LastDevice));

        var saved = await SaveSettingsAsync();

        if (!saved)
            Debug.WriteLine("Unable to save last connected device.");

        Debug.WriteLine(
            $"Connected to {verifiedDevice.Name} " +
            $"({verifiedDevice.IpAddress})."
        );

        return true;
    }

    public void Disconnect()
    {
        if (CurrentView is RemoteViewModel remoteViewModel)
            remoteViewModel.Deactivate();

        if (ConnectedDevice != null)
        {
            Debug.WriteLine(
                $"Disconnected from {ConnectedDevice.Name}."
            );
        }

        ConnectedDevice = null;
    }

    public void NavigateTo(ViewModelBase viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        if (ReferenceEquals(CurrentView, viewModel))
            return;

        if (CurrentView is RemoteViewModel remoteViewModel)
        {
            remoteViewModel.Deactivate();

            remoteViewModel.ChangeDeviceRequested -= OnChangeDeviceRequested;
            remoteViewModel.SettingsRequested -= OnSettingsRequested;
        }

        if (CurrentView is DeviceSelectionViewModel selectionViewModel)
        {
            selectionViewModel.DeviceConnected -= OnDeviceConnected;
        }

        CurrentView = viewModel;
    }

    public async Task ShowDeviceSelectionAsync(
        bool attemptAutoReconnect = false)
    {
        Disconnect();

        var viewModel = new DeviceSelectionViewModel(this);

        viewModel.DeviceConnected += OnDeviceConnected;

        NavigateTo(viewModel);

        if (attemptAutoReconnect)
            await viewModel.InitializeAsync();
        else
            await viewModel.DiscoverDevicesAsync();
    }

    public void ShowRemote()
    {
        if (ConnectedDevice == null)
            return;

        var viewModel = new RemoteViewModel(this);

        viewModel.ChangeDeviceRequested += OnChangeDeviceRequested;
        viewModel.SettingsRequested += OnSettingsRequested;

        NavigateTo(viewModel);
    }

    private void OnDeviceConnected(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(sender, CurrentView))
            return;

        ShowRemote();
    }

    private async void OnChangeDeviceRequested(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(sender, CurrentView))
            return;

        try
        {
            await ShowDeviceSelectionAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Unable to change device: {ex}");
        }
    }

    private void OnSettingsRequested(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(sender, CurrentView))
            return;

        Debug.WriteLine("Settings requested.");
    }

    public async Task<bool> SaveSettingsAsync(
        CancellationToken cancellationToken = default)
    {
        await _settingsLock.WaitAsync(cancellationToken);

        try
        {
            return await _settingsService.SaveAsync(
                _settings,
                cancellationToken
            );
        }
        finally
        {
            _settingsLock.Release();
        }
    }
}