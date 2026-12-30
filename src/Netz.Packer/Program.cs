using System.Runtime.InteropServices;
using Netz.Packer;

if (args.Length is < 2 or > 3) {
  Console.Error.WriteLine("Usage: netz <publish folder> <output file> [linux-x64 | win-x64]");
  return 2;
}

try {
  var packed = ProgramPacker.Pack(new(args[0]), new(args[1]), args.Length > 2 ? args[2] : RuntimeInformation.RuntimeIdentifier);
  Console.WriteLine($"{packed.FullName}: {packed.Length:N0} bytes");
  return 0;
} catch (PackException e) {
  Console.Error.WriteLine($"netz: {e.Message}");
  return 1;
}
