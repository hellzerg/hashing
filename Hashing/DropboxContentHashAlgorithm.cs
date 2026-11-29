using System;
using System.Security.Cryptography;

namespace Hashing
{
    /// <summary>
    /// Computes the Dropbox API content_hash: SHA-256 of the concatenated SHA-256
    /// digests of consecutive 4 MiB blocks.
    /// </summary>
    internal sealed class DropboxContentHashAlgorithm : HashAlgorithm
    {
        internal const int BlockSize = 4 * 1024 * 1024;

        private readonly SHA256 _overallHasher;
        private readonly SHA256 _blockHasher;
        private int _blockPosition;

        internal DropboxContentHashAlgorithm()
        {
            _overallHasher = SHA256.Create();
            _blockHasher = SHA256.Create();
            HashSizeValue = 256;
        }

        protected override void HashCore(byte[] array, int ibStart, int cbSize)
        {
            int offset = ibStart;
            int end = ibStart + cbSize;

            while (offset < end)
            {
                if (_blockPosition == BlockSize)
                    FinishBlock();

                int bytesInBlock = Math.Min(end - offset, BlockSize - _blockPosition);
                _blockHasher.TransformBlock(array, offset, bytesInBlock, array, offset);
                _blockPosition += bytesInBlock;
                offset += bytesInBlock;
            }
        }

        protected override byte[] HashFinal()
        {
            // An empty file has no block digests. The outer SHA-256 is therefore
            // calculated over an empty byte sequence, as required by Dropbox.
            if (_blockPosition > 0)
                FinishBlock();

            _overallHasher.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            return _overallHasher.Hash;
        }

        public override void Initialize()
        {
            _blockHasher.Initialize();
            _overallHasher.Initialize();
            _blockPosition = 0;
        }

        private void FinishBlock()
        {
            _blockHasher.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            byte[] blockHash = _blockHasher.Hash;
            _overallHasher.TransformBlock(blockHash, 0, blockHash.Length, blockHash, 0);
            _blockHasher.Initialize();
            _blockPosition = 0;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _blockHasher.Dispose();
                _overallHasher.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
