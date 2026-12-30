namespace Netz.Packer;

/// <summary>The program cannot be packed; the message says why.</summary>
public sealed class PackException(string message) : Exception(message);
