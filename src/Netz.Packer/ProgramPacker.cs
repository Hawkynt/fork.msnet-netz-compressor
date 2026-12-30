using System.Runtime.InteropServices;
using Microsoft.NET.HostModel.AppHost;
using Microsoft.NET.HostModel.Bundle;

namespace Netz.Packer;

/// <summary>Packs a program into one executable that uses the installed runtime.</summary>
public static class ProgramPacker {
  private const string _STARTER = "netz.starter";

  public static FileInfo Pack(DirectoryInfo program, FileInfo output, string runtimeIdentifier) {
    var folder = ProgramFolder.Read(program);
    var (system, host) = _FindHost(runtimeIdentifier, folder.TargetFramework);

    var work = Directory.CreateTempSubdirectory("netz-");
    try {
      string At(string name) => Path.Combine(work.FullName, name);

      var hostName = output.Name;
      HostWriter.CreateAppHost(
        host.FullName,
        At(hostName),
        _STARTER + ".dll",
        system == OSPlatform.Windows && folder.IsGraphical,
        system == OSPlatform.Windows ? folder.Assemblies[0].File.FullName : null
      );
      PayloadAssembly.Write(new(At(PayloadAssembly.NAME + ".dll")), folder.Assemblies);
      File.WriteAllText(At(_STARTER + ".deps.json"), _Dependencies(folder.TargetFramework));

      var bundler = new Bundler(hostName, At("bundle"), BundleOptions.None, system, Architecture.X64, folder.TargetFramework, appAssemblyName: _STARTER);
      var bundle = bundler.GenerateBundle([
        new(At(hostName), hostName),
        new(Path.Combine(AppContext.BaseDirectory, "starter", _STARTER + ".dll"), _STARTER + ".dll"),
        new(At(PayloadAssembly.NAME + ".dll"), PayloadAssembly.NAME + ".dll"),
        new(At(_STARTER + ".deps.json"), _STARTER + ".deps.json"),
        new(folder.RuntimeConfig.FullName, _STARTER + ".runtimeconfig.json")
      ]);

      output.Directory!.Create();
      File.Copy(bundle, output.FullName, true);
      output.Refresh();
      return output;
    } finally {
      work.Delete(true);
    }
  }

  private static (OSPlatform System, FileInfo Host) _FindHost(string runtimeIdentifier, Version targetFramework) {
    var isWindows = runtimeIdentifier.StartsWith("win-", StringComparison.Ordinal);
    var host = new FileInfo(Path.Combine(AppContext.BaseDirectory, "hosts", runtimeIdentifier, targetFramework.Major < 5 ? "3.1" : "", isWindows ? "apphost.exe" : "apphost"));
    return host.Exists ? (isWindows ? OSPlatform.Windows : OSPlatform.Linux, host) : throw new PackException($"{runtimeIdentifier} is not supported");
  }

  private static string _Dependencies(Version targetFramework) {
    var target = $".NETCoreApp,Version=v{targetFramework.ToString(2)}";
    return $$"""
      {
        "runtimeTarget": { "name": "{{target}}" },
        "targets": {
          "{{target}}": {
            "{{_STARTER}}/1.0.0": {
              "dependencies": { "{{PayloadAssembly.NAME}}": "1.0.0" },
              "runtime": { "{{_STARTER}}.dll": {} }
            },
            "{{PayloadAssembly.NAME}}/1.0.0": { "runtime": { "{{PayloadAssembly.NAME}}.dll": {} } }
          }
        },
        "libraries": {
          "{{_STARTER}}/1.0.0": { "type": "project", "serviceable": false, "sha512": "" },
          "{{PayloadAssembly.NAME}}/1.0.0": { "type": "project", "serviceable": false, "sha512": "" }
        }
      }
      """;
  }
}
