using System;
using System.IO;
using System.Text;
using System.Threading;

namespace PipHop.Core
{
    /// <summary>
    /// Wallet file with replace-by-rename writes. Ordinary saves are queued on a worker thread so a save during
    /// play never blocks a frame; paid deliveries are written synchronously and always supersede queued saves.
    /// </summary>
    public sealed class FileWalletStorage : IWalletStorage
    {
        private readonly string path, temp;
        private readonly object ioLock = new object(), queueLock = new object();
        private string pending;
        private long pendingSequence, nextSequence, writtenSequence;
        private bool draining;
        private volatile bool faulted;

        public FileWalletStorage(string directory, string fileName)
        {
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, fileName);
            temp = path + ".tmp";
        }

        public string FilePath { get { return path; } }
        public bool Faulted { get { return faulted; } }

        public string Read()
        {
            Flush();
            lock (ioLock)
            {
                if (File.Exists(path)) return File.ReadAllText(path, Encoding.UTF8);
                // A replace was interrupted after the old file was removed: the temp file is the complete new one.
                if (File.Exists(temp)) return File.ReadAllText(temp, Encoding.UTF8);
                return null;
            }
        }

        public void Write(string json, bool wait)
        {
            long sequence;
            if (wait)
            {
                lock (queueLock)
                {
                    sequence = ++nextSequence;
                    pending = null;
                }
                WriteFile(json, sequence);
                return;
            }
            lock (queueLock)
            {
                sequence = ++nextSequence;
                pending = json;
                pendingSequence = sequence;
                if (draining) return;
                draining = true;
            }
            ThreadPool.QueueUserWorkItem(Drain);
        }

        /// <summary>Blocks until every queued save has reached the disk (call when the app goes to background).</summary>
        public void Flush()
        {
            while (true)
            {
                lock (queueLock)
                {
                    if (!draining && pending == null) return;
                }
                Thread.Sleep(1);
            }
        }

        private void Drain(object state)
        {
            while (true)
            {
                string json;
                long sequence;
                lock (queueLock)
                {
                    json = pending;
                    sequence = pendingSequence;
                    pending = null;
                    if (json == null)
                    {
                        draining = false;
                        return;
                    }
                }
                try { WriteFile(json, sequence); }
                catch (Exception) { faulted = true; }
            }
        }

        private void WriteFile(string json, long sequence)
        {
            lock (ioLock)
            {
                if (sequence < writtenSequence) return;
                byte[] bytes = new UTF8Encoding(false).GetBytes(json);
                using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                writtenSequence = sequence;
            }
        }
    }
}
