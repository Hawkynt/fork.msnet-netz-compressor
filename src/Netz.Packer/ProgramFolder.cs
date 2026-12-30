using System.Reflection.PortableExecutable;
using System.Text.Json;

namespace Netz.Packer;

/// <summary>A file of the program with its path inside the publish folder, written with <c>/</c>.</summary>
internal sealed record ProgramFile(string Path, FileInfo File);

/// <summary>The publish folder of a program.</summary>
internal sealed class ProgramFolder {
  private const string _RUNTIME_CONFIG = ".runtimeconfig.json";

  public required string Name { get; init; }
  public required FileInfo RuntimeConfig { get; init; }
  public required Version TargetFramework { get; init; }

  /// <summary>Whether the program has windows, thus no console on Windows.</summary>
  public required bool IsGraphical { get; init; }

  /// <summary>The assemblies, the main one first, the others by name.</summary>
  public required IReadOnlyList<ProgramFile> Assemblies { get; init; }

  public static ProgramFolder Read(DirectoryInfo folder) {
    var configs = folder.Exists ? folder.GetFiles("*" + _RUNTIME_CONFIG) : [];
    var names = configs.Select(c => c.Name[..^_RUNTIME_CONFIG.Length]).Order(StringComparer.Ordinal).ToArray();
    if (names.Length != 1)
      throw new PackException(names.Length == 0
        ? $"no program found, there is no *{_RUNTIME_CONFIG} in {folder.FullName}"
        : $"more than one program found: {string.Join(", ", names)}");

    var name = names[0];
    var files = folder
      .EnumerateFiles("*", SearchOption.AllDirectories)
      .Select(f => new ProgramFile(Path.GetRelativePath(folder.FullName, f.FullName).Replace('\\', '/'), f))
      .Where(f => !_IsLeftOut(f.Path, name))
      .OrderBy(f => f.Path != name + ".dll")
      .ThenBy(f => f.Path, StringComparer.Ordinal)
      .ToArray();

    var targetFramework = _ReadTargetFramework(configs[0]);
    var others = files.Where(f => !_IsAssembly(f.File)).Select(f => f.Path).ToArray();
    if (others.Length > 0)
      throw new PackException($"native libraries and content files cannot be packed yet: {string.Join(", ", others)}");
    if (files.Length == 0 || files[0].Path != name + ".dll")
      throw new PackException($"the main assembly {name}.dll is missing");

    using var main = new PEReader(files[0].File.OpenRead());
    return new() {
      Name = name,
      RuntimeConfig = configs[0],
      TargetFramework = targetFramework,
      IsGraphical = main.PEHeaders.PEHeader!.Subsystem == Subsystem.WindowsGui,
      Assemblies = files
    };
  }

  /// <summary>Files the packed program replaces or that serve only development.</summary>
  private static bool _IsLeftOut(string path, string name)
    => path == name
      || path == name + ".exe"
      || path == name + _RUNTIME_CONFIG
      || path == name + ".deps.json"
      || Path.GetExtension(path) is ".pdb"
      || Path.GetExtension(path) is ".xml" && File.Exists(Path.ChangeExtension(path, ".dll"));

  private static bool _IsAssembly(FileInfo file) {
    try {
      using var image = new PEReader(file.OpenRead());
      return image.HasMetadata;
    } catch (BadImageFormatException) {
      return false;
    }
  }

  private static Version _ReadTargetFramework(FileInfo config) {
    using var json = JsonDocument.Parse(File.ReadAllBytes(config.FullName));
    var options = json.RootElement.GetProperty("runtimeOptions");
    if (options.TryGetProperty("includedFrameworks", out _))
      throw new PackException("the program was published with its runtime, publish it with --self-contained false");

    var tfm = options.TryGetProperty("tfm", out var value) ? value.GetString() ?? "" : "";
    return Version.TryParse(tfm.Replace("netcoreapp", "").Replace("net", ""), out var version) && version >= new Version(3, 1)
      ? version
      : throw new PackException($"the target framework \"{tfm}\" is not supported");
  }
}
