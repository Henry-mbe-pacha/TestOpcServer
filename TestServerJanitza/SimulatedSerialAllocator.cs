using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace TestServerJanitza
{
    // Henry: Persist simulated product SNno values outside Base.xml so a TestServer restart
    // never silently reuses products that Cockpit has already received.
    sealed class SimulatedSerialAllocator
    {
        private readonly SerialSequenceConfig config;
        private readonly object syncRoot = new();

        public SimulatedSerialAllocator(SerialSequenceConfig config)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public string[] Allocate(int count)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (config.Width <= 0 || config.Width > 18)
            {
                throw new InvalidOperationException("SNno sequence Width must be between 1 and 18.");
            }

            lock (syncRoot)
            {
                string directory = Path.GetDirectoryName(config.PersistPath) ?? "";
                if (string.IsNullOrWhiteSpace(directory))
                {
                    throw new InvalidOperationException("SNno sequence PersistPath has no directory.");
                }

                Directory.CreateDirectory(directory);
                long maximum = GetMaximumValue(config.Width);
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    try
                    {
                        using FileStream stream = new(config.PersistPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                        long nextValue = ReadNextValue(stream);
                        if (nextValue > maximum || count > maximum - nextValue + 1)
                        {
                            throw new InvalidOperationException("SNno sequence exhausted; reset it explicitly only after cleaning Cockpit test data.");
                        }

                        long followingValue = checked(nextValue + count);
                        stream.SetLength(0);
                        stream.Position = 0;
                        byte[] nextBytes = Encoding.UTF8.GetBytes(followingValue.ToString(CultureInfo.InvariantCulture));
                        stream.Write(nextBytes, 0, nextBytes.Length);
                        stream.Flush(true);

                        string format = new('0', config.Width);
                        string[] serials = new string[count];
                        for (int index = 0; index < count; index++)
                        {
                            serials[index] = (nextValue + index).ToString(format, CultureInfo.InvariantCulture);
                        }

                        return serials;
                    }
                    catch (IOException) when (attempt < 19)
                    {
                        Thread.Sleep(50);
                    }
                }

                throw new IOException("SNno sequence is locked by another TestServer process.");
            }
        }

        private long ReadNextValue(FileStream stream)
        {
            if (stream.Length == 0) return config.InitialValue;
            stream.Position = 0;
            using StreamReader reader = new(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
            string storedValue = reader.ReadToEnd().Trim();
            if (!long.TryParse(storedValue, NumberStyles.None, CultureInfo.InvariantCulture, out long nextValue) || nextValue <= 0)
            {
                throw new InvalidOperationException("SNno sequence file is invalid; it was not reset to avoid duplicate test products.");
            }

            return nextValue;
        }

        private static long GetMaximumValue(int width)
        {
            long maximum = 0;
            for (int index = 0; index < width; index++) maximum = checked(maximum * 10 + 9);
            return maximum;
        }
    }
}
