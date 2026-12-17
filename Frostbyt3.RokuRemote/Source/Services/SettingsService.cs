using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Frostbyt3.RokuRemote.Source.Models;

namespace Frostbyt3.RokuRemote.Source.Services;

public class SettingsService
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Frostbyt3",
        "RokuRemote"
    );

    private static readonly string SettingsFilePath = Path.Combine(
        SettingsDirectory,
        "settings.json"
    );

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        IgnoreReadOnlyProperties = true
    };

    public async Task<AppSettings> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                Debug.WriteLine("Settings file not found. Using defaults.");

                return new AppSettings();
            }

            var json = await File.ReadAllTextAsync(SettingsFilePath, cancellationToken);

            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);

            Debug.WriteLine($"Settings loaded from: {SettingsFilePath}");

            return settings ?? new AppSettings();
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to load settings: {ex.Message}");

            return new AppSettings();
        }
    }

    public async Task<bool> SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);

            var json = JsonSerializer.Serialize(settings, JsonOptions);

            await File.WriteAllTextAsync(SettingsFilePath, json,cancellationToken);

            Debug.WriteLine($"Settings saved to: {SettingsFilePath}");

            return true;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to save settings: {ex.Message}");

            return false;
        }
    }
}