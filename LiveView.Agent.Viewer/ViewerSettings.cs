using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LiveView.Agent.Viewer;

/// <summary>The port and the password, kept in the AppData folder of the Windows user.</summary>
public sealed class ViewerSettings
{
    public const int DefaultPort = 4444;
    public const int MinPasswordLength = 8;

    /// <summary>Without the letters and digits that are easy to mix up (0 and O, 1, I and L): the password is typed in on a phone.</summary>
    private const string PasswordCharacters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    private static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LiveView.Agent.Viewer", "settings.json");

    public int Port { get; set; } = DefaultPort;

    /// <summary>Only the same Windows user can decrypt it.</summary>
    public byte[] ProtectedPassword { get; set; } = [];

    /// <returns>The stored settings, or new ones with a random password.</returns>
    public static ViewerSettings Load(out string password)
    {
        try
        {
            if (File.Exists(FilePath) && JsonSerializer.Deserialize<ViewerSettings>(File.ReadAllText(FilePath)) is { ProtectedPassword.Length: > 0 } settings)
            {
                password = Encoding.UTF8.GetString(ProtectedData.Unprotect(settings.ProtectedPassword, null, DataProtectionScope.CurrentUser));
                return settings;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or CryptographicException)
        {
            // New ones are made.
        }

        password = String.Join("-", Enumerable.Range(0, 4).Select(_ => RandomNumberGenerator.GetString(PasswordCharacters, 4)));
        return new ViewerSettings();
    }

    public void Save(string password)
    {
        ProtectedPassword = ProtectedData.Protect(Encoding.UTF8.GetBytes(password), null, DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
    }
}
