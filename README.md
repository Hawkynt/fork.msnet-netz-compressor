# .NETZ

Turns a program made with .NET into **one portable executable** to carry around: no DLLs beside it, no installer.

This is a continuation of [.NETZ](http://madebits.github.io/#r/msnet-netz-compressor.md) by Vasian Cepa, whose author
stopped maintaining it in 2011. This page is the specification: it says what the tool is meant to do. What works today is
listed under [Status](#status).

## Words

| Word | Meaning |
|---|---|
| **program** | the application to pack: its main assembly and everything beside it |
| **starter** | the small program inside the packed file that unpacks and starts the program |
| **payload** | the compressed files of the program |
| **host** | the native executable of a .NET runtime (*apphost*); it finds the runtime and runs the starter |
| **packed file** | host, starter and payload in one executable |

## What it does

| ID | Behaviour |
|---|---|
| PACK-01 | Given the publish folder of a program, when it is packed, then the result is one executable with nothing beside it. |
| PACK-02 | The packed file uses the installed runtime by default. Including the runtime is an option. |
| PACK-03 | A folder with several programs, or with none, is refused with a message that names them. |
| PACK-04 | A file that cannot be packed yet is named in an error. The tool never drops a file silently. |
| PACK-05 | Packing the same folder twice gives the same payload. |
| PACK-06 | Packing works on Windows and Linux, for either system. |
| RUN-01 | Given a packed file, when it is started, then arguments, standard streams, exit code and working directory behave as in the unpacked program. |
| RUN-02 | An unhandled exception looks and ends as in the unpacked program: same type, message and stack trace of the program. |
| RUN-03 | Assemblies are loaded from memory. Nothing is written to disk by .NET 5 and later; .NET Core 3.1 unpacks the starter to its own folder. |
| RUN-04 | Translations (satellite assemblies) are found as in the unpacked program. |
| RUN-05 | `Assembly.GetEntryAssembly()` is the program, not the starter. .NET Core 3.1 to .NET 7 offer no way to set it: there it is the starter. |
| RUN-06 | `AppContext.BaseDirectory` is the folder of the packed file. |
| RUN-07 | Settings of `runtimeconfig.json` apply unchanged, including the required frameworks and roll-forward. |
| RUN-08 | A missing runtime is reported by the host with the version that is needed. |
| RUN-09 | A damaged payload is reported as such, with an exit code other than 0. |

`Assembly.Location` is empty for assemblies loaded from memory. Programs that need it cannot be packed unchanged.

## Targets

| Family | Targets |
|---|---|
| .NET Framework | `net20` `net35` `net40` `net45` `net46` `net461` `net462` `net47` `net471` `net472` `net48` |
| .NET | `netcoreapp3.1` `net5.0` `net6.0` `net7.0` `net8.0` `net9.0` `net10.0` `net11.0` |
| Dependencies only | `netstandard2.0` `netstandard2.1` |

A packed .NET program is native to one system and processor: one file each for Windows, Linux, macOS, x64 and arm64.
.NET Framework is part of Windows; its programs need no choice of processor.

## When to use the SDK instead

`PublishSingleFile` of the .NET SDK also makes one file. It compresses only when the runtime is included. This tool is for
small files that use the installed runtime, and for .NET Framework, which has no single-file publishing at all.

## Format for .NET

The packed file is a single-file bundle of the .NET runtime, written with `Microsoft.NET.HostModel` (MIT). It holds:

| Entry | Content |
|---|---|
| `netz.starter.dll` | the starter, one build for all versions from .NET Core 3.1 |
| `netz.payload.dll` | an assembly without code, its only resource `payload` is the payload |
| `netz.starter.deps.json` | names the two assemblies |
| `netz.starter.runtimeconfig.json` | the one of the program, unchanged |

The payload is the CRC-32 (`uint32`, little endian) of the bytes that follow, then one Brotli stream. Unpacked, it is a sequence of values as `BinaryWriter` writes them: the format version
(`int32`, currently 1), the number of files (`int32`), then for each file its path with `/` (`string`), its length (`int32`)
and its bytes. The first file is the main assembly.

## Status

Prototype. Works and is tested on Linux x64 with .NET Core 3.1 to .NET 11: PACK-01, 03 to 05 and RUN-01 to 07, 09.

- Files for Windows are written, but not tested on Windows yet (PACK-06).
- Not yet: programs with native libraries or content files, an included runtime (PACK-02), .NET Framework, macOS, arm64,
  `[STAThread]` for windows, and with it Windows Forms and WPF.

```sh
dotnet build src/Netz.Packer
dotnet src/Netz.Packer/bin/Debug/net11.0/netz.dll <publish folder> <output file> [linux-x64 | win-x64]
```

The tests need the runtimes to test with. `NETZ_TEST_RUNTIMES` names a .NET folder that has them; versions missing there
are skipped.

```sh
dotnet test tests/Netz.Tests
```

## Licence

GPL-3.0-or-later. The starter becomes part of every packed program, so it is written new, without code of the original, and
gets terms that allow packing any program.
