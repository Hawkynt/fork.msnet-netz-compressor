using Netz.Packer;

namespace Netz.Tests;

/// <summary>Given a folder that cannot be packed, when it is packed, then the error names the reason.</summary>
public sealed class PackerTests {
  private DirectoryInfo _program = null!;

  private FileInfo _Output => new(Path.Combine(this._program.FullName, "..", this._program.Name + "-packed"));

  private void _Write(string name, byte[]? content = null) {
    var file = new FileInfo(Path.Combine(this._program.FullName, name));
    file.Directory!.Create();
    File.WriteAllBytes(file.FullName, content ?? []);
  }

  private void _WriteProgram(string name) {
    this._Write(name + ".dll", File.ReadAllBytes(typeof(PackerTests).Assembly.Location));
    this._Write(name + ".runtimeconfig.json", """{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}"""u8.ToArray());
  }

  private string _Refusal(string runtimeIdentifier = "linux-x64") {
    var error = Assert.Throws<PackException>(() => ProgramPacker.Pack(this._program, this._Output, runtimeIdentifier))!;
    Assert.That(this._Output.Exists, Is.False);
    return error.Message;
  }

  [SetUp]
  public void Create() => this._program = Directory.CreateTempSubdirectory("netz-");

  [TearDown]
  public void Clean() {
    this._program.Delete(true);
    this._Output.Delete();
  }

  [Test(Description = "PACK-03")]
  public void RefusesAFolderWithoutAProgram() => Assert.That(this._Refusal(), Does.Contain(this._program.FullName));

  [Test(Description = "PACK-03")]
  public void RefusesAFolderWithSeveralPrograms() {
    this._WriteProgram("First");
    this._WriteProgram("Second");
    Assert.That(this._Refusal(), Does.Contain("First").And.Contain("Second"));
  }

  [Test(Description = "PACK-04")]
  public void RefusesNativeLibrariesAndContentByName() {
    this._WriteProgram("App");
    this._Write("libnative.so", [0x7F, (byte)'E', (byte)'L', (byte)'F']);
    this._Write("data/list.txt");
    Assert.That(this._Refusal(), Does.Contain("libnative.so").And.Contain("data/list.txt"));
  }

  [Test(Description = "PACK-04")]
  public void RefusesAProgramWithItsRuntime() {
    this._WriteProgram("App");
    this._Write("App.runtimeconfig.json", """{"runtimeOptions":{"tfm":"net8.0","includedFrameworks":[{"name":"Microsoft.NETCore.App","version":"8.0.0"}]}}"""u8.ToArray());
    Assert.That(this._Refusal(), Does.Contain("runtime"));
  }

  [Test]
  public void RefusesAnUnknownSystem() {
    this._WriteProgram("App");
    Assert.That(this._Refusal("plan9-x64"), Does.Contain("plan9-x64"));
  }

  [Test(Description = "PACK-05")]
  public void PacksTheSameFolderToTheSameBytes() {
    this._WriteProgram("App");
    var first = File.ReadAllBytes(ProgramPacker.Pack(this._program, this._Output, "linux-x64").FullName);
    var second = File.ReadAllBytes(ProgramPacker.Pack(this._program, this._Output, "linux-x64").FullName);
    Assert.That(second, Is.EqualTo(first));
  }

  [Test(Description = "PACK-06")]
  public void PacksForWindowsAnywhere() {
    this._WriteProgram("App");
    var packed = File.ReadAllBytes(ProgramPacker.Pack(this._program, this._Output, "win-x64").FullName);
    Assert.That(packed.AsSpan(0, 2).ToArray(), Is.EqualTo("MZ"u8.ToArray()));
  }
}
