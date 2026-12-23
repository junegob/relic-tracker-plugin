using System.Collections.Generic;
using System.Text.Json;

namespace RelicTracker;

/// <summary>What the website receives. Collections are sorted so equal contents give equal JSON.</summary>
public sealed class Snapshot
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public string Format => "relic-tracker-sync";
    public int Version => 1;
    public required string Character { get; init; }
    public SortedSet<uint> Weapons { get; } = [];
    public SortedSet<uint> Achievements { get; } = [];
    public SortedDictionary<uint, int> Materials { get; } = [];
    public SourceStatus Sources { get; } = new();

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    public sealed class SourceStatus
    {
        public bool Achievements { get; set; }
        public bool Saddlebag { get; set; }
        public bool Dresser { get; set; }
        public int Retainers { get; set; }
    }
}
