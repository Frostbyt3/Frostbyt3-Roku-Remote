using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Xml.Linq;
using Frostbyt3.RokuRemote.Source.Models;

namespace Frostbyt3.RokuRemote.Source.Services;

public class RokuDiscoveryService
{
    private const string MulticastAddress = "239.255.255.250";
    private const int MulticastPort = 1900;

    private const string DiscoveryMessage =
        "M-SEARCH * HTTP/1.1\r\n" +
        "HOST: 239.255.255.250:1900\r\n" +
        "MAN: \"ssdp:discover\"\r\n" +
        "MX: 3\r\n" +
        "ST: roku:ecp\r\n" +
        "\r\n";

    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(3)
    };

    public async Task<List<RokuDevice>> DiscoverDevicesAsync(int timeoutSeconds = 5, CancellationToken cancellationToken = default)
    {
        var addresses = NetworkInterface.GetAllNetworkInterfaces()
        .Where(adapter =>
            adapter.OperationalStatus == OperationalStatus.Up &&
            adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
            adapter.SupportsMulticast)
        .SelectMany(adapter =>
            adapter.GetIPProperties().UnicastAddresses)
        .Where(address =>
            address.Address.AddressFamily == AddressFamily.InterNetwork &&
            !IPAddress.IsLoopback(address.Address))
        .Select(address => address.Address)
        .Distinct()
        .ToList();

        Debug.WriteLine(
            $"Found {addresses.Count} eligible IPv4 interface(s)."
        );

        var discoveryTasks = addresses.Select(address =>
            Task.Run(
                () => DiscoverOnInterface(address, timeoutSeconds, cancellationToken), cancellationToken)
        );

        var results = await Task.WhenAll(discoveryTasks);

        var endpoints = results
            .SelectMany(result => result)
            .Distinct()
            .ToList();

        Debug.WriteLine(
            $"Discovered {endpoints.Count} unique Roku endpoint(s)."
        );

        var deviceTasks = endpoints.Select(uri =>
            GetDeviceInfoAsync(
                uri.Host,
                uri.Port,
                cancellationToken
            )
        );

        var devices = await Task.WhenAll(deviceTasks);

        return devices
            .OfType<RokuDevice>()
            .DistinctBy(device => device.DeviceId)
            .OrderBy(device => device.Name)
            .ToList();
    }

    private List<Uri> DiscoverOnInterface(IPAddress localAddress, int timeoutSeconds, CancellationToken cancellationToken)
    {
        var endpoints = new HashSet<Uri>();

        using var timeoutCts =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken
            );

        timeoutCts.CancelAfter(
            TimeSpan.FromSeconds(timeoutSeconds)
        );

        try
        {
            using var udpClient = new UdpClient(
                new IPEndPoint(localAddress, 0)
            );

            udpClient.Client.SetSocketOption(
                SocketOptionLevel.IP,
                SocketOptionName.MulticastInterface,
                localAddress.GetAddressBytes()
            );

            udpClient.Client.SetSocketOption(
                SocketOptionLevel.IP,
                SocketOptionName.MulticastTimeToLive,
                2
            );

            var endpoint = new IPEndPoint(
                IPAddress.Parse(MulticastAddress),
                MulticastPort
            );

            var message = Encoding.ASCII.GetBytes(
                DiscoveryMessage
            );

            const int maxAttempts = 3;
            const int retryIntervalMs = 1000;

            var attempts = 0;
            var stopwatch = Stopwatch.StartNew();

            udpClient.Client.ReceiveTimeout = 250;

            while (!timeoutCts.IsCancellationRequested)
            {
                if (attempts < maxAttempts &&
                    stopwatch.ElapsedMilliseconds >= attempts * retryIntervalMs)
                {
                    attempts++;

                    Debug.WriteLine(
                        $"Sending SSDP discovery through {localAddress} " +
                        $"(attempt {attempts}/{maxAttempts})..."
                    );

                    udpClient.Send(message, message.Length, endpoint);
                }

                if (!udpClient.Client.Poll(250_000, SelectMode.SelectRead))
                    continue;

                var remoteEndpoint = new IPEndPoint(IPAddress.Any, 0);

                var buffer = udpClient.Receive(ref remoteEndpoint);

                var response = Encoding.UTF8.GetString(buffer);

                var location = GetHeaderValue(response, "LOCATION");

                if (Uri.TryCreate(location, UriKind.Absolute, out var uri)
                    && uri.Scheme == Uri.UriSchemeHttp
                    && IPAddress.TryParse(uri.Host, out var address)
                    && address.Equals(remoteEndpoint.Address)
                    && uri.Port == 8060)
                {
                    if (endpoints.Add(uri))
                    {
                        Debug.WriteLine(
                            $"SSDP response received on {localAddress} " +
                            $"from {remoteEndpoint}:"
                        );

                        Debug.WriteLine(response);

                        Debug.WriteLine(
                            $"Discovered Roku endpoint: {uri}"
                        );
                    }
                }
            }
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            Debug.WriteLine(
                $"Discovery completed on {localAddress}."
            );
        }
        catch (SocketException ex)
        {
            Debug.WriteLine(
                $"Discovery failed on {localAddress}: {ex.Message}"
            );
        }

        cancellationToken.ThrowIfCancellationRequested();

        return endpoints.ToList();
    }

    public async Task<RokuDevice?> GetDeviceInfoAsync(
        string ipAddress,
        int port = 8060,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var uri = new UriBuilder(
                Uri.UriSchemeHttp,
                ipAddress,
                port,
                "/query/device-info"
            ).Uri;

            var response = await HttpClient.GetStringAsync(
                uri,
                cancellationToken
            );

            var document = XDocument.Parse(response);
            var root = document.Root;

            if (root?.Name.LocalName != "device-info")
                return null;

            string GetValue(string name)
            {
                return root.Element(name)?.Value ?? string.Empty;
            }

            bool GetBool(string name)
            {
                return bool.TryParse(GetValue(name), out var value)
                    && value;
            }

            var name = GetValue("user-device-name");

            if (string.IsNullOrWhiteSpace(name))
                name = GetValue("friendly-device-name");

            if (string.IsNullOrWhiteSpace(name))
                name = GetValue("model-name");

            var deviceId = GetValue("device-id");

            if (string.IsNullOrWhiteSpace(deviceId))
                deviceId = GetValue("serial-number");

            if (string.IsNullOrWhiteSpace(deviceId))
                deviceId = $"{ipAddress}:{port}";

            return new RokuDevice
            {
                DeviceId = deviceId,
                SerialNumber = GetValue("serial-number"),
                Name = name,
                ModelName = GetValue("model-name"),
                ModelNumber = GetValue("model-number"),
                IpAddress = ipAddress,
                Port = port,
                SoftwareVersion = GetValue("software-version"),
                IsTv = GetBool("is-tv"),
                SupportsFindRemote = GetBool("supports-find-remote"),
                SupportsPowerControl = GetBool("is-tv")
            };
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"Failed to retrieve Roku device information " +
                $"from {ipAddress}: {ex.Message}"
            );

            return null;
        }
    }

    private static string? GetHeaderValue(
        string response,
        string headerName)
    {
        foreach (var line in response.Split("\r\n"))
        {
            var separator = line.IndexOf(':');

            if (separator < 0)
                continue;

            var name = line[..separator].Trim();

            if (name.Equals(
                headerName,
                StringComparison.OrdinalIgnoreCase))
            {
                return line[(separator + 1)..].Trim();
            }
        }

        return null;
    }
}