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
            return dic.TryGetValue(assemblyFullName, out assembly) ? assembly : null;
        }
    }
}
