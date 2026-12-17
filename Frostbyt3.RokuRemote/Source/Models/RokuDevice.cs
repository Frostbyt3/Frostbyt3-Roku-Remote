namespace Frostbyt3.RokuRemote.Source.Models;

public class RokuDevice
{
    public string DeviceId { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string SoftwareVersion { get; set; } = string.Empty;

    public int Port { get; set; } = 8060;

    public bool IsTv { get; set; }
    public bool SupportsFindRemote { get; set; }
    public bool SupportsPowerControl { get; set; }

    public string BaseUrl => $"http://{IpAddress}:{Port}";
}