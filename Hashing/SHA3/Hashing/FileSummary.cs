namespace Hashing
{
    public sealed class FileSummary
    {
        public string File { get; set; }
        public string MD5 { get; set; }
        public string SHA1 { get; set; }
        public string SHA256 { get; set; }
        public string SHA384 { get; set; }
        public string SHA512 { get; set; }
        public string CRC32 { get; set; }
        public string RIPEMD160 { get; set; }
        public string SHA3_256 { get; set; }
        public string SHA3_384 { get; set; }
        public string SHA3_512 { get; set; }
        public string XXHash3 { get; set; }
        public string DropboxContentHash { get; set; }
    }
}
