using System;
using System.Globalization;

namespace Hourglass.Meta.Save
{
    /// <summary>
    /// The stored form of a save: <c>hgs1:&lt;checksum&gt;:&lt;payload&gt;</c>. The checksum (FNV-1a, 32 bits, over the
    /// payload's characters) catches a write cut short, a truncated value and bit rot. It is not a defence against a
    /// player editing the save on purpose; that needs a server.
    /// </summary>
    public static class SaveRecord
    {
        private const string Header = "hgs1:";
        private const int ChecksumLength = 8; // 32 bits as hex digits, the width of ChecksumFormat
        private const string ChecksumFormat = "x8";
        private const uint FnvOffset = 2166136261u;
        private const uint FnvPrime = 16777619u;

        public static string Wrap(string payload) => Header + Checksum(payload) + ":" + payload;

        /// <summary>The payload when the record is well formed and its checksum matches; otherwise false.</summary>
        public static bool TryUnwrap(string record, out string payload)
        {
            payload = null;
            int separator = Header.Length + ChecksumLength;
            if (record == null || record.Length <= separator || !record.StartsWith(Header, StringComparison.Ordinal)
                || record[separator] != ':')
            {
                return false;
            }

            string stored = record.Substring(Header.Length, ChecksumLength);
            string body = record.Substring(separator + 1);
            if (stored != Checksum(body))
            {
                return false;
            }

            payload = body;
            return true;
        }

        public static string Checksum(string payload)
        {
            uint hash = FnvOffset;
            unchecked
            {
                foreach (char c in payload)
                {
                    hash = (hash ^ c) * FnvPrime;
                }
            }

            return hash.ToString(ChecksumFormat, CultureInfo.InvariantCulture);
        }
    }
}
