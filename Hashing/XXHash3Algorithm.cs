using System;
using System.IO.Hashing;
using System.Security.Cryptography;

namespace Hashing
{
    internal sealed class XXHash3Algorithm : HashAlgorithm
    {
        private readonly XxHash3 _hash = new XxHash3();

        internal XXHash3Algorithm()
        {
            HashSizeValue = 64;
        }

        public override void Initialize()
        {
            _hash.Reset();
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            _hash.Append(new ReadOnlySpan<byte>(array, ibStart, cbSize));
        }

        protected override byte[] HashFinal()
        {
            // System.IO.Hashing writes persisted hash values in big-endian order.
            return _hash.GetHashAndReset();
        }
    }
}
