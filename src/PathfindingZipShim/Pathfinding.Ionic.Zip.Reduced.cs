using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Pathfinding.Ionic.Zip
{
    public enum ZipOption
    {
        Default = 0,
        Never = 0,
        AsNecessary = 1,
        Always = 2
    }

    public class ZipEntry
    {
        private readonly string _name;
        private byte[] _data;

        internal ZipEntry(string name, byte[] data)
        {
            _name = name;
            _data = data ?? Array.Empty<byte>();
        }

        public string FileName => _name;
        public DateTime AccessedTime { get; set; }
        public DateTime CreationTime { get; set; }
        public DateTime LastModified { get; set; }
        public DateTime ModifiedTime { get; set; }

        public void Extract(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            stream.Write(_data, 0, _data.Length);
        }

        internal byte[] GetBytes() => _data;
        internal void SetBytes(byte[] data) => _data = data ?? Array.Empty<byte>();
    }

    public class ZipFile : IEnumerable<ZipEntry>, IDisposable
    {
        private readonly Dictionary<string, ZipEntry> _entries = new Dictionary<string, ZipEntry>(StringComparer.Ordinal);
        private readonly List<ZipEntry> _entryList = new List<ZipEntry>();

        public Encoding AlternateEncoding { get; set; } = Encoding.UTF8;
        public ZipOption AlternateEncodingUsage { get; set; } = ZipOption.Default;

        public ICollection<ZipEntry> Entries => _entryList;

        public ZipEntry this[string fileName]
        {
            get
            {
                if (fileName == null) return null;
                if (_entries.TryGetValue(fileName, out var e)) return e;
                // Fallback case-insensitive / normalized slash lookup
                string norm = fileName.Replace('\\', '/');
                foreach (var kv in _entries)
                {
                    if (string.Equals(kv.Key.Replace('\\', '/'), norm, StringComparison.OrdinalIgnoreCase))
                        return kv.Value;
                }
                return null;
            }
        }

        public static ZipFile Read(Stream zipStream)
        {
            if (zipStream == null) throw new ArgumentNullException(nameof(zipStream));
            var zf = new ZipFile();
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true))
            {
                foreach (var entry in archive.Entries)
                {
                    using (var es = entry.Open())
                    using (var ms = new MemoryStream())
                    {
                        es.CopyTo(ms);
                        zf.AddEntry(entry.FullName, ms.ToArray());
                    }
                }
            }
            return zf;
        }

        public ZipEntry AddEntry(string entryName, byte[] byteContent)
        {
            if (_entries.TryGetValue(entryName, out var existing))
            {
                existing.SetBytes(byteContent);
                return existing;
            }
            var e = new ZipEntry(entryName, byteContent);
            _entries[entryName] = e;
            _entryList.Add(e);
            return e;
        }

        public void Save(Stream outputStream)
        {
            if (outputStream == null) throw new ArgumentNullException(nameof(outputStream));
            using (var archive = new ZipArchive(outputStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var e in _entryList)
                {
                    var ae = archive.CreateEntry(e.FileName);
                    using (var es = ae.Open())
                    {
                        byte[] data = e.GetBytes();
                        es.Write(data, 0, data.Length);
                    }
                }
            }
        }

        public IEnumerator<ZipEntry> GetEnumerator() => _entryList.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => _entryList.GetEnumerator();

        public void Dispose()
        {
        }
    }
}
