using System;
using System.IO;
using System.Text;
using TaleWorlds.Library;

namespace ReSpec
{
    /// <summary>
    /// Tiny file logger. Bannerlord swallows mod exceptions, so every entry point logs to
    /// "Documents\Mount and Blade II Bannerlord\Logs\ReSpec.log" and to the engine log.
    /// </summary>
    internal static class Log
    {
        private static readonly object Sync = new object();
        private static string _path;
        private static bool _pathResolved;

        internal static void Info(string message)
        {
            Write("INFO", message, null);
        }

        internal static void Error(string message, Exception exception = null)
        {
            Write("ERROR", message, exception);
        }

        private static void Write(string level, string message, Exception exception)
        {
            try
            {
                var line = new StringBuilder()
                    .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                    .Append(" [").Append(level).Append("] ")
                    .Append(message);

                if (exception != null)
                {
                    line.AppendLine().Append(exception);
                }

                Debug.Print("[ReSpec] " + line);

                lock (Sync)
                {
                    File.AppendAllText(GetPath(), line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
                // Logging must never break the game.
            }
        }

        private static string GetPath()
        {
            if (_pathResolved && !string.IsNullOrEmpty(_path))
            {
                return _path;
            }

            _pathResolved = true;
            try
            {
                var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                var dir = Path.Combine(documents, "Mount and Blade II Bannerlord", "Logs");
                Directory.CreateDirectory(dir);
                _path = Path.Combine(dir, "ReSpec.log");
            }
            catch
            {
                _path = Path.Combine(Path.GetTempPath(), "ReSpec.log");
            }

            return _path;
        }
    }
}
