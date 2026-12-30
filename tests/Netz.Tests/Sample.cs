using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Netz.Tests;

/// <summary>The result of a finished process.</summary>
internal sealed record Run(int ExitCode, string Output, string Error);

/// <summary>Builds and starts the sample programs.</summary>
internal static class Sample {
  private static string _SamplesFolder([CallerFilePath] string path = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", "samples"));

  private static string _Dotnet => Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";

  /// <summary>
  /// The folder with the runtimes to test with. Set NETZ_TEST_RUNTIMES to one that holds the older versions.
  /// </summary>
  public static string Runtimes => Environment.GetEnvironmentVariable("NETZ_TEST_RUNTIMES") ?? Path.GetFullPath(Path.Combine(Path.GetDirectoryName(typeof(object).Assembly.Location)!, "..", "..", ".."));

  public static bool HasRuntime(string targetFramework) => Directory
    .EnumerateDirectories(Path.Combine(Runtimes, "shared", "Microsoft.NETCore.App"))
    .Any(d => Path.GetFileName(d).StartsWith(targetFramework.Replace("netcoreapp", "").Replace("net", "") + ".", StringComparison.Ordinal));

  public static DirectoryInfo Publish(string name, string targetFramework, DirectoryInfo folder) {
    var output = new DirectoryInfo(Path.Combine(folder.FullName, $"{name}-{targetFramework}"));
    var run = Start(_Dotnet, ["publish", Path.Combine(_SamplesFolder(), name), "-c", "Release", "-v", "quiet", "-nologo", "-f", targetFramework, "-o", output.FullName]);
    Assert.That(run.ExitCode, Is.Zero, run.Output + run.Error);
    return output;
  }

  /// <param name="invariant">Without ICU: .NET Core 3.1 does not know the ICU versions of current systems.</param>
  public static Run Start(string file, string[] arguments, string input = "", string? workingDirectory = null, bool invariant = false) {
    var info = new ProcessStartInfo(file, arguments) {
      RedirectStandardInput = true,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      WorkingDirectory = workingDirectory ?? "",
      Environment = { ["DOTNET_ROOT"] = Runtimes, ["DOTNET_ROOT_X64"] = Runtimes, ["DOTNET_NOLOGO"] = "1", ["DOTNET_SYSTEM_GLOBALIZATION_INVARIANT"] = invariant ? "1" : "0" }
    };
    using var process = Process.Start(info)!;
    var error = process.StandardError.ReadToEndAsync();
    process.StandardInput.Write(input);
    process.StandardInput.Close();
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return new(process.ExitCode, output, error.Result);
  }
}
