using System.Runtime.InteropServices;
using Netz.Packer;

namespace Netz.Tests;

/// <summary>Given a program, when it is packed and started, then it behaves like the unpacked one.</summary>
[TestFixture("netcoreapp3.1")]
[TestFixture("net5.0")]
[TestFixture("net6.0")]
[TestFixture("net7.0")]
[TestFixture("net8.0")]
[TestFixture("net9.0")]
[TestFixture("net10.0")]
[TestFixture("net11.0")]
[FixtureLifeCycle(LifeCycle.SingleInstance)]
public sealed class PackedProgramTests(string targetFramework) {
  private static readonly string _suffix = OperatingSystem.IsWindows() ? ".exe" : "";

  private DirectoryInfo _folder = null!;
  private DirectoryInfo _published = null!;
  private FileInfo _packed = null!;

  /// <summary>RUN-05: these versions offer no way to set the entry assembly.</summary>
  private static readonly string[] _withoutEntryAssembly = ["netcoreapp3.1", "net5.0", "net6.0", "net7.0"];

  private Run _Start(string file, string[] arguments, string input = "") => Sample.Start(file, arguments, input, this._folder.FullName, targetFramework == "netcoreapp3.1");

  private string _Unpacked => Path.Combine(this._published.FullName, "Echo" + _suffix);

  [OneTimeSetUp]
  public void Pack() {
    if (!Sample.HasRuntime(targetFramework))
      Assert.Ignore($"No runtime for {targetFramework} in {Sample.Runtimes}");

    this._folder = Directory.CreateTempSubdirectory("netz-");
    this._published = Sample.Publish("Echo", targetFramework, this._folder);
    this._packed = ProgramPacker.Pack(this._published, new(Path.Combine(this._folder.FullName, "packed", "Echo" + _suffix)), RuntimeInformation.RuntimeIdentifier);
  }

  [OneTimeTearDown]
  public void Clean() => this._folder?.Delete(true);

  [Test(Description = "PACK-01")]
  public void IsOneSmallerFile() {
    Assert.That(this._packed.Directory!.GetFileSystemInfos(), Has.Length.EqualTo(1));
    Assert.That(this._packed.Length, Is.LessThan(this._published.EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length)));
  }

  [Test(Description = "RUN-01, RUN-04, RUN-05, RUN-07")]
  public void BehavesLikeTheUnpackedProgram() {
    string[] arguments = ["one", "two words", "ünï\"cödé", ""];

    var expected = this._Start(this._Unpacked, arguments, "some input");
    var actual = this._Start(this._packed.FullName, arguments, "some input");

    Assert.That(expected.ExitCode, Is.EqualTo(4), expected.Error);
    Assert.That(expected.Output, Does.Contain("Hallo").And.Contain("\"entry\":\"Echo\"").And.Contain("\"setting\":\"kept\""));
    Assert.That(actual.ExitCode, Is.EqualTo(expected.ExitCode), actual.Error);
    Assert.That(actual.Error, Is.EqualTo(expected.Error));
    var wanted = expected.Output.Replace(this._published.FullName, this._packed.DirectoryName);
    if (_withoutEntryAssembly.Contains(targetFramework))
      wanted = wanted.Replace("\"entry\":\"Echo\"", "\"entry\":\"netz.starter\"");
    Assert.That(actual.Output, Is.EqualTo(wanted));
  }

  [Test(Description = "RUN-02")]
  public void ReportsAnUnhandledExceptionOfTheProgram() {
    var expected = this._Start(this._Unpacked, ["fail", "on purpose"]);
    var actual = this._Start(this._packed.FullName, ["fail", "on purpose"]);

    Assert.That(actual.ExitCode, Is.EqualTo(expected.ExitCode).And.Not.Zero);
    Assert.That(actual.Error, Does.StartWith("Unhandled exception. System.InvalidOperationException: on purpose"));
    Assert.That(actual.Error, Does.Contain("at EchoLibrary.Greeting.Fail(String message)"));
    Assert.That(actual.Error, Does.Not.Contain("TargetInvocationException"));
  }

  [Test(Description = "RUN-09")]
  public void ReportsADamagedPayload() {
    var content = File.ReadAllBytes(this._packed.FullName);
    var metadata = content.AsSpan().LastIndexOf("BSJB"u8);
    content[metadata + 4096] ^= 1; // the payload follows the metadata of its assembly
    var damaged = Path.Combine(this._folder.FullName, "Damaged" + _suffix);
    File.Copy(this._packed.FullName, damaged, true);
    File.WriteAllBytes(damaged, content);

    var run = this._Start(damaged, []);

    Assert.That(run.ExitCode, Is.EqualTo(126), run.Error);
    Assert.That(run.Error, Does.StartWith("The packed program is damaged: "));
  }
}
