using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace RelicTracker;

/// <summary>The item and achievement ids the website knows about, read from the shared data.js.</summary>
public sealed class RelicData
{
    public HashSet<uint> Weapons { get; } = [];
    public HashSet<uint> Achievements { get; } = [];
    public HashSet<uint> Materials { get; } = [];

    public static RelicData Load()
    {
        using var stream = typeof(RelicData).Assembly.GetManifestResourceStream("data.js")
                           ?? throw new InvalidOperationException("data.js is missing from the plugin.");
        using var reader = new StreamReader(stream);
        var text = reader.ReadToEnd();
        using var json = JsonDocument.Parse(text[text.IndexOf('{')..(text.LastIndexOf('}') + 1)]);

        var data = new RelicData();
        foreach (var material in json.RootElement.GetProperty("materials").EnumerateObject())
            data.Materials.Add(uint.Parse(material.Name));
        foreach (var series in json.RootElement.GetProperty("series").EnumerateArray())
        foreach (var stage in series.GetProperty("stages").EnumerateArray())
        {
            foreach (var weapon in stage.GetProperty("weapons").EnumerateObject())
                data.Weapons.Add(weapon.Value.GetProperty("id").GetUInt32());
            foreach (var achievement in stage.GetProperty("achievements").EnumerateObject())
                data.Achievements.Add(achievement.Value.GetUInt32());
        }

        return data;
    }
}
