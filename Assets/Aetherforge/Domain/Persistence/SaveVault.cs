using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Aetherforge.Domain.Persistence
{
    public enum SaveStatus { None, Loaded, RecoveredFromBackup, Corrupted }

    public readonly struct SaveReadResult
    {
        public readonly SaveStatus Status;
        public readonly string Payload;

        public SaveReadResult(SaveStatus status, string payload)
        {
            Status = status;
            Payload = payload;
        }
    }

    /// <summary>
    /// One save slot on disk. Writes are atomic and checksummed, the last valid file becomes the backup,
    /// and a damaged file is set aside instead of replacing that backup.
    /// </summary>
    public sealed class SaveVault
    {
        private const string Header = "AETHERFORGE-SAVE ";
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        private readonly string _folder, _main, _backup;

        public SaveVault(string folder, string name)
        {
            _folder = folder;
            _main = Path.Combine(folder, name + ".save");
            _backup = Path.Combine(folder, name + ".backup");
        }

        public bool Exists => File.Exists(_main) || File.Exists(_backup);

        public SaveReadResult Read()
        {
            if (!Exists) return new SaveReadResult(SaveStatus.None, null);
            if (TryRead(_main, out string payload)) return new SaveReadResult(SaveStatus.Loaded, payload);
            return TryRead(_backup, out payload) ? new SaveReadResult(SaveStatus.RecoveredFromBackup, payload) : new SaveReadResult(SaveStatus.Corrupted, null);
        }

        public void Write(string payload)
        {
            Directory.CreateDirectory(_folder);
            string temporary = _main + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                {
                    byte[] bytes = Utf8.GetBytes(Header + Checksum(payload) + "\n" + payload);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (!TryRead(temporary, out string written) || written != payload) throw new IOException("The save could not be verified after writing.");

                if (TryRead(_main, out _)) File.Replace(temporary, _main, _backup);
                else
                {
                    if (File.Exists(_main)) File.Move(_main, _main + ".corrupt-" + Stamp());
                    File.Move(temporary, _main);
                }
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        /// <summary>Moves the current adventure aside, for a new game. Returns the archive path, or null when there was nothing.</summary>
        public string Archive()
        {
            SaveReadResult current = Read();
            string source = current.Status == SaveStatus.RecoveredFromBackup || !File.Exists(_main) ? _backup : _main;
            if (!File.Exists(source)) return null;
            string folder = Path.Combine(_folder, "archive");
            Directory.CreateDirectory(folder);
            string target = Path.Combine(folder, Path.GetFileNameWithoutExtension(_main) + "-" + Stamp() + ".save");
            File.Move(source, target);
            foreach (string leftover in new[] { _main, _backup }.Where(File.Exists))
                File.Move(leftover, target + "." + Path.GetExtension(leftover).TrimStart('.'));
            return target;
        }

        private static bool TryRead(string path, out string payload)
        {
            payload = null;
            if (!File.Exists(path)) return false;
            string text;
            try { text = File.ReadAllText(path, Utf8); }
            catch (IOException) { return false; }
            int line = text.IndexOf('\n');
            if (line < 0 || !text.StartsWith(Header, StringComparison.Ordinal)) return false;
            string body = text.Substring(line + 1);
            if (text.Substring(Header.Length, line - Header.Length) != Checksum(body)) return false;
            payload = body;
            return true;
        }

        private static string Checksum(string payload)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Utf8.GetBytes(payload))).Replace("-", string.Empty);
        }

        private static string Stamp() => DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 4);
    }
}
