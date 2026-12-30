using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using Netz.Starter;

namespace Netz.Packer;

/// <summary>Writes <c>netz.payload.dll</c>: no code, one resource with the compressed files.</summary>
internal static class PayloadAssembly {
  public const string NAME = "netz.payload";
  private const string _RESOURCE = "payload";
  private const int _FORMAT_VERSION = 1;

  public static void Write(FileInfo target, IReadOnlyList<ProgramFile> files) => File.WriteAllBytes(target.FullName, _Wrap(_AddChecksum(_Compress(files))));

  private static byte[] _Compress(IReadOnlyList<ProgramFile> files) {
    using var result = new MemoryStream();
    using (var writer = new BinaryWriter(new BrotliStream(result, new BrotliCompressionOptions { Quality = 11 }, true))) {
      writer.Write(_FORMAT_VERSION);
      writer.Write(files.Count);
      foreach (var (path, file) in files) {
        var content = File.ReadAllBytes(file.FullName);
        writer.Write(path);
        writer.Write(content.Length);
        writer.Write(content);
      }
    }
    return result.ToArray();
  }

  private static byte[] _AddChecksum(byte[] packed) => [.. BitConverter.GetBytes(Crc32.Of(packed)), .. packed];

  private static byte[] _Wrap(byte[] payload) {
    var metadata = new MetadataBuilder();
    metadata.AddModule(0, metadata.GetOrAddString(NAME + ".dll"), metadata.GetOrAddGuid(new(SHA256.HashData(payload).AsSpan(0, 16))), default, default);
    metadata.AddAssembly(metadata.GetOrAddString(NAME), new(1, 0, 0, 0), default, default, default, AssemblyHashAlgorithm.None);
    metadata.AddTypeDefinition(default, default, metadata.GetOrAddString("<Module>"), default, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
    metadata.AddManifestResource(ManifestResourceAttributes.Public, metadata.GetOrAddString(_RESOURCE), default, 0);

    var resources = new BlobBuilder();
    resources.WriteInt32(payload.Length);
    resources.WriteBytes(payload);

    var image = new ManagedPEBuilder(
      new(imageCharacteristics: Characteristics.Dll | Characteristics.ExecutableImage),
      new(metadata),
      new(),
      managedResources: resources,
      deterministicIdProvider: content => BlobContentId.FromHash(SHA256.HashData(content.SelectMany(b => b.GetBytes()).ToArray()))
    );
    var result = new BlobBuilder();
    image.Serialize(result);
    return result.ToArray();
  }
}
