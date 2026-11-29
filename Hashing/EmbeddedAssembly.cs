using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace Hashing
{
    internal static class EmbeddedAssembly
    {
        private static readonly Dictionary<string, Assembly> dic = new Dictionary<string, Assembly>();

        public static void Load(string embeddedResource, string fileName)
        {
            byte[] ba;
            Assembly asm;
            var curAsm = Assembly.GetExecutingAssembly();

            using (var stm = curAsm.GetManifestResourceStream(embeddedResource))
            {
                if (stm == null)
                    throw new InvalidOperationException(embeddedResource + " is not found in Embedded Resources.");

                using (var buffer = new MemoryStream())
                {
                    stm.CopyTo(buffer);
                    ba = buffer.ToArray();
                }
            }

            try
            {
                asm = Assembly.Load(ba);
                dic[asm.FullName] = asm;
                return;
            }
            catch
            {
                // Preserve the existing fallback for assemblies that the CLR cannot
                // load directly from a byte array.
            }

            var fileOk = false;
            var tempFile = "";

            using (var sha1 = new SHA1CryptoServiceProvider())
            {
                var fileHash = BitConverter.ToString(sha1.ComputeHash(ba)).Replace("-", string.Empty);
                ;

                tempFile = Path.Combine(Path.GetTempPath(), fileName);

                if (File.Exists(tempFile))
                {
                    var bb = File.ReadAllBytes(tempFile);
                    var fileHash2 = BitConverter.ToString(sha1.ComputeHash(bb)).Replace("-", string.Empty);

                    if (fileHash == fileHash2)
                    {
                        fileOk = true;
                    }
                }
                else
                {
                    fileOk = false;
                }
            }

            if (!fileOk)
            {
                File.WriteAllBytes(tempFile, ba);
            }

            asm = Assembly.LoadFile(tempFile);

            dic[asm.FullName] = asm;
        }

        public static bool LoadIfPresent(string embeddedResource, string fileName)
        {
            var assembly = Assembly.GetExecutingAssembly();
            using (var stream = assembly.GetManifestResourceStream(embeddedResource))
            {
                if (stream == null)
                    return false;
            }

            Load(embeddedResource, fileName);
            return true;
        }

        public static Assembly Get(string assemblyFullName)
        {
            Assembly assembly;
            if (dic.TryGetValue(assemblyFullName, out assembly))
                return assembly;

            // .NET Framework dependencies can request an older assembly version
            // than the version embedded in the application. This is common for
            // System.Memory -> System.Runtime.CompilerServices.Unsafe. Resolve that
            // request to the embedded assembly only when its strong-name identity
            // (name, public key token and culture) matches and its version is not
            // older than the requested version.
            AssemblyName requestedName;
            try
            {
                requestedName = new AssemblyName(assemblyFullName);
            }
            catch
            {
                return null;
            }

            Assembly compatibleAssembly = null;
            Version compatibleVersion = null;

            foreach (Assembly loadedAssembly in dic.Values)
            {
                AssemblyName loadedName = loadedAssembly.GetName();
                if (!string.Equals(loadedName.Name, requestedName.Name, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!TokensMatch(loadedName.GetPublicKeyToken(), requestedName.GetPublicKeyToken()))
                    continue;

                if (!string.Equals(loadedName.CultureName ?? string.Empty,
                    requestedName.CultureName ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                    continue;

                Version loadedVersion = loadedName.Version;
                Version requestedVersion = requestedName.Version;
                if (requestedVersion != null && (loadedVersion == null || loadedVersion < requestedVersion))
                    continue;

                if (compatibleAssembly == null ||
                    (loadedVersion != null && (compatibleVersion == null || loadedVersion > compatibleVersion)))
                {
                    compatibleAssembly = loadedAssembly;
                    compatibleVersion = loadedVersion;
                }
            }

            return compatibleAssembly;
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
