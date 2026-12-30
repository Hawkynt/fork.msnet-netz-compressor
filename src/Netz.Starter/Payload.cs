using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Loader;

namespace Netz.Starter;

/// <summary>The unpacked files of the program, kept in memory. The format is described in README.md.</summary>
internal sealed class Payload {
  private const int _FORMAT_VERSION = 1;

  private const int _CHECKSUM_SIZE = sizeof(uint);

  private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();
  private readonly string _mainAssembly = "";

  private Payload(Stream stream) {
    using var reader = new BinaryReader(stream);
    var version = reader.ReadInt32();
    if (version != _FORMAT_VERSION)
      throw new InvalidDataException($"format version {version} is unknown");

    var count = reader.ReadInt32();
    for (var i = 0; i < count; ++i) {
      var path = reader.ReadString();
      var length = reader.ReadInt32();
      var content = reader.ReadBytes(length);
      if (content.Length != length)
        throw new InvalidDataException($"{path} is cut off");

      this._files.Add(path, content);
      if (i == 0)
        this._mainAssembly = path;
    }
  }

  public static Payload Read() {
    using var resource = Assembly.Load("netz.payload").GetManifestResourceStream("payload") ?? throw new InvalidDataException("the payload is missing");
    var packed = new byte[resource.Length];
    if (packed.Length < _CHECKSUM_SIZE || _ReadAll(resource, packed) != packed.Length)
      throw new InvalidDataException("the payload is cut off");
    if (BitConverter.ToUInt32(packed, 0) != Crc32.Of(packed, _CHECKSUM_SIZE))
      throw new InvalidDataException("the checksum of the payload is wrong");

    using var unpacked = new BrotliStream(new MemoryStream(packed, _CHECKSUM_SIZE, packed.Length - _CHECKSUM_SIZE), CompressionMode.Decompress);
    return new Payload(unpacked);
  }

  private static int _ReadAll(Stream stream, byte[] target) {
    var total = 0;
    for (int read; total < target.Length && (read = stream.Read(target, total, target.Length - total)) > 0;)
      total += read;
    return total;
  }

  public Assembly LoadMainAssembly() => this._Load(AssemblyLoadContext.Default, this._mainAssembly) ?? throw new InvalidDataException("the main assembly is missing");

  public Assembly? Resolve(AssemblyLoadContext context, AssemblyName name) => this._Load(context, string.IsNullOrEmpty(name.CultureName) ? $"{name.Name}.dll" : $"{name.CultureName}/{name.Name}.dll");

  public void LoadTranslations(AssemblyLoadContext context) {
    foreach (var path in this._files.Keys)
      if (path.EndsWith(".resources.dll", StringComparison.Ordinal))
        this._Load(context, path);
  }

  private Assembly? _Load(AssemblyLoadContext context, string path) => this._files.TryGetValue(path, out var content) ? context.LoadFromStream(new MemoryStream(content, false)) : null;
}
