using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ringtone6.Core.Install;

[JsonConverter(typeof(JsonStringEnumConverter<RingtoneMode>))]
public enum RingtoneMode
{
    Normal,
    Safe,
}

public sealed record AppliedRingtone(string Name, DateTimeOffset AppliedAt);

public sealed record RingtoneState
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string? LarpDirectory { get; init; }

    public RingtoneMode Mode { get; init; } = RingtoneMode.Normal;

    public AppliedRingtone? NormalRingtone { get; init; }

    public AppliedRingtone? SafeRingtone { get; init; }

    public AppliedRingtone? RingtoneFor(RingtoneMode mode) => mode == RingtoneMode.Safe ? SafeRingtone : NormalRingtone;

    public RingtoneState WithRingtone(RingtoneMode mode, AppliedRingtone? ringtone) =>
        mode == RingtoneMode.Safe ? this with { SafeRingtone = ringtone } : this with { NormalRingtone = ringtone };

    public static RingtoneState Load(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<RingtoneState>(File.ReadAllText(path), JsonOptions) ?? new() : new();
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            return new();
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, JsonOptions));
        File.Move(temporary, path, overwrite: true);
    }
}
