namespace Liero.Core;

/// <summary>Boils many numbers down to one (FNV-1a), to compare two games cheaply.</summary>
internal struct Checksum()
{
    public uint Value { get; private set; } = 2166136261;

    public void Add(int number) => Value = unchecked((Value ^ (uint)number) * 16777619);
}
