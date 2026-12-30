using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using EchoLibrary;
using Newtonsoft.Json;

namespace Echo;

internal static class Program {
  private static async Task<int> Main(string[] args) {
    if (args.Length == 2 && args[0] == "fail")
      Greeting.Fail(args[1]);

    var input = Console.IsInputRedirected ? await Console.In.ReadToEndAsync() : "";
    Console.WriteLine(JsonConvert.SerializeObject(new {
      args,
      input,
      hello = Greeting.In("en"),
      hallo = Greeting.In("de"),
      entry = Assembly.GetEntryAssembly()?.GetName().Name,
      baseDirectory = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
      workingDirectory = Environment.CurrentDirectory,
      setting = AppContext.GetData("Echo.Setting"),
      runtime = Environment.Version.Major
    }));
    Console.Error.WriteLine("to the error stream");
    return args.Length;
  }
}
