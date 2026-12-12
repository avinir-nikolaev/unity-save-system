using System;
using System.Collections.Generic;

namespace Avinir.Journal
{
    using System.IO;
    using System.Security.Cryptography;
    using System.Text;

    public sealed class Journal
    {
        private const int MaxBytes = 4 * 1024 * 1024;
        private const int Format = 1;
        private readonly string folder;

        public Journal(string directory)
        {
            folder = Path.GetFullPath(directory);
            Directory.CreateDirectory(folder);
        }

        private string FileName(int index) => Path.Combine(folder, $"checkpoint-{index}.bin");

        public void Save(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            byte[] payload = Encoding.UTF8.GetBytes(json);
            if (payload.Length > MaxBytes) throw new ArgumentOutOfRangeException(nameof(json));
            var current = Latest();
            long next = checked(current.sequence + 1);
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(Format);
            writer.Write(next);
            writer.Write(payload);
            using var hash = SHA256.Create();
            byte[] checksum = hash.ComputeHash(stream.ToArray());
            writer.Write(checksum);
            // Never overwrite the newest valid record.
            using var file = File.Create(FileName(1 - current.index));
            stream.Position = 0;
            stream.CopyTo(file);
            file.Flush(true);
        }

        public bool TryLoad(out string json)
        {
            var record = Latest();
            json = record.json;
            return record.sequence > 0;
        }

        private (long sequence, int index, string json) Latest()
        {
            (long sequence, int index, string json) best = (0, 1, null);
            for (int i = 0; i < 2; i++)
            {
                byte[] bytes;
                try
                {
                    using var file = File.OpenRead(FileName(i));
                    if (file.Length < 44 || file.Length > MaxBytes + 44) continue;
                    using var input = new BinaryReader(file);
                    int length = (int)file.Length;
                    bytes = input.ReadBytes(length);
                    if (bytes.Length != length) continue;
                }
                catch (FileNotFoundException) { continue; }

                using var hash = SHA256.Create();
                int end = bytes.Length - 32;
                var digest = hash.ComputeHash(bytes, 0, end);
                bool valid = true;
                for (int j = 0; j < digest.Length; j++)
                    if (digest[j] != bytes[end + j]) valid = false;
                if (!valid) continue;

                using var reader = new BinaryReader(new MemoryStream(bytes));
                if (reader.ReadInt32() != Format)
                    throw new NotSupportedException("Unsupported checkpoint format");
                long seq = reader.ReadInt64();
                if (seq > best.sequence) best = (seq, i, Encoding.UTF8.GetString(bytes, 12, end - 12));
            }
            return best;
        }
    }
}
