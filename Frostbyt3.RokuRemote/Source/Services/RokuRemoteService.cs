using System.Diagnostics;
using System.Net.Http;
using Frostbyt3.RokuRemote.Source.Models;

namespace Frostbyt3.RokuRemote.Source.Services;

public class RokuRemoteService
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(3)
    };

    public Task<bool> KeyPressAsync(RokuDevice device, string key, CancellationToken cancellationToken = default)
    {
        return SendCommandAsync(device, $"keypress/{Uri.EscapeDataString(key)}", cancellationToken);
    }

    public Task<bool> KeyDownAsync(RokuDevice device, string key, CancellationToken cancellationToken = default)
    {
        return SendCommandAsync(device, $"keydown/{Uri.EscapeDataString(key)}", cancellationToken);
    }

    public Task<bool> KeyUpAsync(RokuDevice device, string key, CancellationToken cancellationToken = default)
    {
        return SendCommandAsync(device, $"keyup/{Uri.EscapeDataString(key)}", cancellationToken);
    }

    private async Task<bool> SendCommandAsync( RokuDevice device, string command, CancellationToken cancellationToken)
    {
        try
        {
            var uri = $"{device.BaseUrl}/{command}";

            using var response = await HttpClient.PostAsync(uri, null, cancellationToken);

            Debug.WriteLine(
                $"Roku command: {command} | " +
                $"{device.Name} | " +
                $"HTTP {(int)response.StatusCode}"
            );

            return response.IsSuccessStatusCode;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"Roku command failed: {command} | {ex.Message}"
            );

            return false;
        }
    }
}