using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;

namespace Netz.Starter;

internal static class Program {
  private const int _DAMAGED = 126;

  private static int Main(string[] args) {
    Payload payload;
    Assembly program;
    try {
      payload = Payload.Read();
      program = payload.LoadMainAssembly();
    } catch (Exception e) when (e is InvalidDataException || e is InvalidOperationException || e is IOException || e is BadImageFormatException) {
      Console.Error.WriteLine($"The packed program is damaged: {e.Message}");
      return _DAMAGED;
    }

    AssemblyLoadContext.Default.Resolving += payload.Resolve;
    if (Environment.Version.Major < 5)
      _HelpNetCore3(payload);

    _MakeEntryAssembly(program);

    var main = program.EntryPoint!;
    var arguments = main.GetParameters().Length == 0 ? null : new object[] { args };
    var result = main.Invoke(null, BindingFlags.DoNotWrapExceptions, null, arguments, null);
    return result is int exitCode ? exitCode : Environment.ExitCode;
  }

  /// <summary>
  /// .NET Core 3.1 does not ask for translations of assemblies in memory, and takes the folder it unpacked the starter to
  /// for the one of the program.
  /// </summary>
  private static void _HelpNetCore3(Payload payload) {
    payload.LoadTranslations(AssemblyLoadContext.Default);
    using var process = Process.GetCurrentProcess();
    AppDomain.CurrentDomain.SetData("APP_CONTEXT_BASE_DIRECTORY", Path.GetDirectoryName(process.MainModule!.FileName) + Path.DirectorySeparatorChar);
  }

  /// <summary>
  /// Makes <see cref="Assembly.GetEntryAssembly"/> return the program. Versions before .NET 8 have no method for it.
  /// </summary>
  private static void _MakeEntryAssembly(Assembly program)
    => typeof(Assembly).GetMethod("SetEntryAssembly", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { program });
}
