namespace PandaPad.Engine.Connection;

/// <summary>A phone running PandaPad, as announced on the network (docs/protocol.md).</summary>
public sealed record PhoneInfo(string Id, string Name, string Host, int Port, int ProtocolVersion)
{
    /// <summary>
    /// Other ports announced for the same phone, tried if <see cref="Port"/> doesn't answer.
    /// The phone's OS can keep an old announcement after the app restarts (e.g. a hot restart),
    /// so one phone may be listed twice, once with a dead port.
    /// </summary>
    public IReadOnlyList<int> FallbackPorts { get; init; } = [];

    /// <summary><see cref="Port"/> first, then the fallbacks.</summary>
    public IEnumerable<int> AllPorts => FallbackPorts.Prepend(Port);

    // Compare the ports by value, so discovery only reports a change when something really changed.
    public bool Equals(PhoneInfo? other) =>
        other is not null && Id == other.Id && Name == other.Name && Host == other.Host && Port == other.Port
        && ProtocolVersion == other.ProtocolVersion && FallbackPorts.SequenceEqual(other.FallbackPorts);

    public override int GetHashCode() => HashCode.Combine(Id, Name, Host, Port, ProtocolVersion, FallbackPorts.Count);
}
