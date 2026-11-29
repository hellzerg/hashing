# Embedded runtime dependencies

Place all seven DLLs listed below in this folder before creating a portable Release build. Use the exact filenames and package versions shown.

| File | NuGet package version | Package DLL location | Required |
|---|---:|---|---|
| `Newtonsoft.Json.dll` | 13.0.4 | `packages/Newtonsoft.Json.13.0.4/lib/net45/` | Yes |
| `Crc32.NET.dll` | 2.1.0 | `packages/Crc32.NET.2.1.0/lib/net40/` | Yes |
| `System.IO.Hashing.dll` | 8.0.0 | `packages/System.IO.Hashing.8.0.0/lib/net462/` | For xxHash3 |
| `System.Memory.dll` | 4.5.5 | `packages/System.Memory.4.5.5/lib/net461/` | For xxHash3 |
| `System.Buffers.dll` | 4.5.1 | `packages/System.Buffers.4.5.1/lib/net461/` | For xxHash3 |
| `System.Numerics.Vectors.dll` | 4.5.0 | `packages/System.Numerics.Vectors.4.5.0/lib/net46/` | For xxHash3 |
| `System.Runtime.CompilerServices.Unsafe.dll` | 6.0.0 | `packages/System.Runtime.CompilerServices.Unsafe.6.0.0/lib/net461/` | For xxHash3 |

The project references the NuGet package copies for compilation and embeds the DLLs from this folder as managed resources. Their resource names are explicitly set in `Hashing.csproj` and loaded by `Program.cs`. All seven files are embedded when present; `Newtonsoft.Json.dll` and `Crc32.NET.dll` are required for normal application startup, while the five `System.*` DLLs are required when xxHash3 is used.

The folder can remain empty in a source checkout, but the corresponding DLLs must be copied here before running the application from the resulting executable alone. The Release build does not copy these dependencies beside `Hashing.exe` (`Copy Local` is disabled on their NuGet references).

Do not rename the DLLs or substitute different versions without testing. Keep the versions aligned with `packages.config` and the reference paths in `Hashing.csproj`.

## System.Runtime.CompilerServices.Unsafe version compatibility

The application targets .NET Framework 4.8 and embeds NuGet package `System.Runtime.CompilerServices.Unsafe` 6.0.0. Its assembly identity is redirected to `6.0.0.0` in `App.config`. The embedded assembly resolver also supports compatible older version requests from dependent assemblies (same strong-name public key token and culture), which is required when the application is distributed as a single EXE without its `.exe.config` file. Do not substitute an arbitrary DLL with a different public key token.
