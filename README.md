# .NETZ

[![License](https://img.shields.io/github/license/Hawkynt/fork.msnet-netz-compressor)](https://github.com/Hawkynt/fork.msnet-netz-compressor/blob/main/LICENSE)
[![Language](https://img.shields.io/github/languages/top/Hawkynt/fork.msnet-netz-compressor?color=8957D5)](https://github.com/Hawkynt/fork.msnet-netz-compressor)

[![CI](https://github.com/Hawkynt/fork.msnet-netz-compressor/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Hawkynt/fork.msnet-netz-compressor/actions/workflows/ci.yml)
![Last Commit](https://img.shields.io/github/last-commit/Hawkynt/fork.msnet-netz-compressor?branch=main)
![Activity](https://img.shields.io/github/commit-activity/m/Hawkynt/fork.msnet-netz-compressor)

[![Stars](https://img.shields.io/github/stars/Hawkynt/fork.msnet-netz-compressor?color=FFD700)](https://github.com/Hawkynt/fork.msnet-netz-compressor/stargazers)
[![Forks](https://img.shields.io/github/forks/Hawkynt/fork.msnet-netz-compressor?color=008080)](https://github.com/Hawkynt/fork.msnet-netz-compressor/network/members)
[![Issues](https://img.shields.io/github/issues/Hawkynt/fork.msnet-netz-compressor)](https://github.com/Hawkynt/fork.msnet-netz-compressor/issues)
![Code Size](https://img.shields.io/github/languages/code-size/Hawkynt/fork.msnet-netz-compressor?color=4CAF50)
![Repo Size](https://img.shields.io/github/repo-size/Hawkynt/fork.msnet-netz-compressor?color=FF9800)

> Turns a program made with .NET into one portable executable to carry around: no DLLs beside it, no installer, and
> small, because it uses the runtime that is already installed.

![.NETZ](docs/hero.svg)

## 🧭 Vision

A small tool should be one small file. The .NET SDK can publish a single file, but compresses it only when the whole
runtime is packed in, and .NET Framework has no single-file publishing at all. .NETZ fills that gap for every .NET, from
.NET Framework 2.0 to .NET 11.

This continues [.NETZ](http://madebits.github.io/#r/msnet-netz-compressor.md) by Vasian Cepa, whose author stopped
maintaining it in 2011. This page is the specification: it says what the tool is meant to do, and
[Status](#-status) says what works today.

## ✨ Features

- **One executable** from the publish folder of a program
- **Compressed**, and starting from memory instead of unpacking to disk
- **Installed runtime** by default; including the runtime is planned as an option
- **Same behaviour**: arguments, streams, exit codes, translations and settings work as in the unpacked program
- **Nothing dropped**: what cannot be packed yet is refused with an error

## 🧩 Support matrix

| Family | Targets | Linux x64 | Windows x64 | macOS, arm64 |
| --- | --- | :---: | :---: | :---: |
| .NET | `netcoreapp3.1` `net5.0` `net6.0` `net7.0` `net8.0` `net9.0` `net10.0` `net11.0` | ✅ | ⚠️ written, not tested yet | — |
| .NET Framework | `net20` `net35` `net40` `net45` `net46` `net461` `net462` `net47` `net471` `net472` `net48` | — | — planned | — |
| Dependencies only | `netstandard2.0` `netstandard2.1` | ✅ | ⚠️ written, not tested yet | — |

`✅` full · `⚠️` partial, explained in the row · `—` unsupported.

A packed .NET program is native to one system and processor: one file each. .NET Framework is part of Windows; its
programs need no choice of processor.

## 📦 Installation

There is no release yet. [Build it](#%EF%B8%8F-building) with the .NET 11 SDK. A packed program needs the runtime it was
made for on the computer it runs on.

## 🚀 Quick start

```sh
dotnet publish MyProgram -c Release -o published
dotnet src/Netz.Packer/bin/Release/net11.0/netz.dll published MyProgram.packed linux-x64
./MyProgram.packed
```

The last argument is `linux-x64` or `win-x64`; without it, the file is for the system it is packed on.

## 📋 Status

Prototype. Works and is tested on Linux x64 with .NET Core 3.1 to .NET 11: PACK-01, 03 to 05 and RUN-01 to 07, 09. The
plan is in the [overview issue](https://github.com/Hawkynt/fork.msnet-netz-compressor/issues/16).

The code in the repository root is the original 0.4.8. It does not build with current SDKs and stays until `src` replaces
it.

## 📚 Specification

### Words

| Word | Meaning |
|---|---|
| **program** | the application to pack: its main assembly and everything beside it |
| **starter** | the small program inside the packed file that unpacks and starts the program |
| **payload** | the compressed files of the program |
| **host** | the native executable of a .NET runtime (*apphost*); it finds the runtime and runs the starter |
| **packed file** | host, starter and payload in one executable |

### Behaviour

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

### Format for .NET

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

## ⚠️ Limitations

- Not yet: programs with native libraries or content files, an included runtime (PACK-02), .NET Framework, macOS, arm64,
  `[STAThread]` for windows, and with it Windows Forms and WPF.
- `Assembly.Location` is empty for assemblies loaded from memory. Programs that need it cannot be packed unchanged.
- The starter becomes part of every packed program. It is written new, without code of the original, and is meant to get
  terms that allow packing any program ([#1](https://github.com/Hawkynt/fork.msnet-netz-compressor/issues/1)). Until then the GPL applies to it.

## 🛠️ Building

```sh
dotnet build src/Netz.Packer -c Release
dotnet test tests/Netz.Tests -c Release
```

The tests start the sample program on every runtime from .NET Core 3.1 on. `NETZ_TEST_RUNTIMES` names a .NET folder that
has them; versions missing there are skipped.

## ❤️ Support

If this project saves you time or money, consider supporting its development:

[![GitHub Sponsors](https://img.shields.io/badge/GitHub-Sponsor-EA4AAA?logo=githubsponsors)](https://github.com/sponsors/Hawkynt)
[![PayPal](https://img.shields.io/badge/PayPal-Donate-00457C?logo=paypal)](https://www.paypal.me/hawkynt)

## 📜 License

Licensed under GPL-3.0-or-later — see [LICENSE](LICENSE).
