using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MapGenerator.Core;

public static class ProfileJson
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    public static WorldProfile Read(string json)
    {
        var profile = JsonSerializer.Deserialize<WorldProfile>(json, Options)
            ?? throw new JsonException("Missing profile.");
        profile.Validate();
        return profile;
    }

    public static string Write(WorldProfile profile)
    {
        profile.Validate();
        return JsonSerializer.Serialize(profile, Options);
    }
}
