namespace Frostbyt3.RokuRemote.Source.Models;

public class AppSettings
{
    public bool AutoReconnect { get; set; } = false;

    public RokuDevice? LastDevice { get; set; }
}