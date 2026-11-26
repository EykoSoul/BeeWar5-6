using System;

namespace BeeWar.Exceptions
{
    // Ошибка записи в файл журнала
    public class LogFileException : BeeFarmException
    {
        public string LogPath { get; }

        public LogFileException(string message, Exception inner, string logPath) : base(message, inner)
        {
            LogPath = logPath;
        }

        public override string Details => $"{Message} [файл: {LogPath}]";
    }
}
