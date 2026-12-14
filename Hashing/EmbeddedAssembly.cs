using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace Hashing
{
    internal static class EmbeddedAssembly
    {
        private sealed class EmbeddedResource
        {
            internal readonly string ResourceName;
            internal readonly string FileName;

            internal EmbeddedResource(string resourceName, string fileName)
            {
                ResourceName = resourceName;
                FileName = fileName;
            }
        }

        private static readonly object SyncRoot = new object();
        private static readonly Dictionary<string, Assembly> LoadedAssemblies =
            new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, EmbeddedResource> Resources =
            new Dictionary<string, EmbeddedResource>(StringComparer.OrdinalIgnoreCase)
            {
                { "Newtonsoft.Json", new EmbeddedResource("Hashing.EmbeddedDlls.Newtonsoft.Json.dll", "Newtonsoft.Json.dll") },
                { "Crc32.NET", new EmbeddedResource("Hashing.EmbeddedDlls.Crc32.NET.dll", "Crc32.NET.dll") },
                { "System.Runtime.CompilerServices.Unsafe", new EmbeddedResource("Hashing.EmbeddedDlls.System.Runtime.CompilerServices.Unsafe.dll", "System.Runtime.CompilerServices.Unsafe.dll") },
                { "System.Numerics.Vectors", new EmbeddedResource("Hashing.EmbeddedDlls.System.Numerics.Vectors.dll", "System.Numerics.Vectors.dll") },
                { "System.Buffers", new EmbeddedResource("Hashing.EmbeddedDlls.System.Buffers.dll", "System.Buffers.dll") },
                { "System.Memory", new EmbeddedResource("Hashing.EmbeddedDlls.System.Memory.dll", "System.Memory.dll") },
                { "System.IO.Hashing", new EmbeddedResource("Hashing.EmbeddedDlls.System.IO.Hashing.dll", "System.IO.Hashing.dll") }
            };

        /// <summary>
        /// Loads all seven embedded dependencies during application startup. Missing or
        /// invalid resources fail immediately so an incomplete portable build is not
        /// allowed to start and fail later when a particular algorithm is selected.
        /// </summary>
        public static void LoadAll()
        {
            // Load prerequisites before assemblies that depend on them. This preserves
            // deterministic startup resolution for both the GUI and command-line entry points.
            LoadEmbedded("System.Runtime.CompilerServices.Unsafe", true);
            LoadEmbedded("System.Numerics.Vectors", true);
            LoadEmbedded("System.Buffers", true);
            LoadEmbedded("System.Memory", true);
            LoadEmbedded("System.IO.Hashing", true);
            LoadEmbedded("Crc32.NET", true);
            LoadEmbedded("Newtonsoft.Json", true);
        }

        private static void LoadEmbedded(string assemblyName, bool required)
        {
            lock (SyncRoot)
            {
                Assembly existing;
                if (LoadedAssemblies.TryGetValue(assemblyName, out existing))
                    return;

                EmbeddedResource resource;
                if (!Resources.TryGetValue(assemblyName, out resource))
                {
                    if (required)
                        throw new InvalidOperationException("Embedded assembly configuration is missing for " + assemblyName + ".");

                    return;
                }

                Assembly assembly = LoadResource(resource);
                if (assembly == null)
                {
                    if (required)
                        throw new InvalidOperationException(resource.ResourceName + " is not found in Embedded Resources.");

                    return;
                }

                AssemblyName loadedName = assembly.GetName();
                if (!string.Equals(loadedName.Name, assemblyName, StringComparison.OrdinalIgnoreCase))
                    throw new BadImageFormatException("Embedded resource " + resource.ResourceName + " contains an unexpected assembly: " + loadedName.FullName + ".");

                LoadedAssemblies[assemblyName] = assembly;
            }
        }

        /// <summary>
        /// Resolves an assembly request against the already preloaded embedded dependencies.
        /// If a dependency was not present during startup (developer builds), it can still
        /// be loaded here when the requested identity matches the packaged resource.
        /// </summary>
        public static Assembly Get(string assemblyFullName)
        {
            AssemblyName requestedName;
            try
            {
                requestedName = new AssemblyName(assemblyFullName);
            }
            catch
            {
                return null;
            }

            if (string.IsNullOrEmpty(requestedName.Name))
                return null;

            lock (SyncRoot)
            {
                Assembly loaded;
                if (LoadedAssemblies.TryGetValue(requestedName.Name, out loaded))
                    return IsCompatible(requestedName, loaded.GetName()) ? loaded : null;

                EmbeddedResource resource;
                if (!Resources.TryGetValue(requestedName.Name, out resource))
                    return null;

                Assembly assembly = LoadResource(resource);
                if (assembly == null)
                    return null;

                AssemblyName embeddedName = assembly.GetName();
                if (!IsCompatible(requestedName, embeddedName))
                    return null;

                LoadedAssemblies[embeddedName.Name] = assembly;
                return assembly;
            }
        }

        private static Assembly LoadResource(EmbeddedResource resource)
        {
            Assembly executingAssembly = Assembly.GetExecutingAssembly();
            using (Stream stream = executingAssembly.GetManifestResourceStream(resource.ResourceName))
            {
                // Keep optional resources absent in developer builds; release builds
                // supply all seven DLLs as embedded resources.
                if (stream == null)
                    return null;

                byte[] assemblyBytes;
                using (MemoryStream buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    assemblyBytes = buffer.ToArray();
                }

                try
                {
                    return Assembly.Load(assemblyBytes);
                }
                catch
                {
                    // Retain the prior disk-loading fallback for environments where the
                    // CLR cannot load the managed image directly from a byte array.
                }

                string hash;
                using (SHA256 sha256 = SHA256.Create())
                    hash = BitConverter.ToString(sha256.ComputeHash(assemblyBytes)).Replace("-", string.Empty);

                string tempFile = Path.Combine(Path.GetTempPath(),
                    "Hashing-Embedded-" + hash + "-" + resource.FileName);

                if (!File.Exists(tempFile))
                {
                    string temporaryFile = tempFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        File.WriteAllBytes(temporaryFile, assemblyBytes);
                        try
                        {
                            File.Move(temporaryFile, tempFile);
                        }
                        catch (IOException)
                        {
                            // Another Hashing process may have created the same content-addressed file.
                            if (!File.Exists(tempFile))
                                throw;
                        }
                    }
                    finally
                    {
                        if (File.Exists(temporaryFile))
                            File.Delete(temporaryFile);
                    }
                }

                return Assembly.LoadFile(tempFile);
            }
        }

        private static bool IsCompatible(AssemblyName requested, AssemblyName embedded)
        {
            if (!string.Equals(requested.Name, embedded.Name, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!TokensMatch(requested.GetPublicKeyToken(), embedded.GetPublicKeyToken()))
                return false;

            if (!string.Equals(requested.CultureName ?? string.Empty,
                embedded.CultureName ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                return false;

            Version requestedVersion = requested.Version;
            Version embeddedVersion = embedded.Version;
            return requestedVersion == null ||
                (embeddedVersion != null && embeddedVersion >= requestedVersion);
        }

        private static bool TokensMatch(byte[] left, byte[] right)
        {
            if (left == null || left.Length == 0)
                return right == null || right.Length == 0;

            if (right == null || left.Length != right.Length)
                return false;

            for (int i = 0; i < left.Length; i++)
            {
                if (left[i] != right[i])
                    return false;
            }

            return true;
        }
    }
}
