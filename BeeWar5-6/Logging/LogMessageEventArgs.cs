using System;

namespace BeeWar.Logging
{
    // Аргументы события логирования
    // Передаются подписчикам вместе с событием
    public class LogMessageEventArgs : EventArgs
    {
        public LogLevel Level { get; }
        public string Message { get; }
        public DateTime Timestamp { get; }

        public LogMessageEventArgs(LogLevel level, string message)
        {
            Level = level;
            Message = message;
            Timestamp = DateTime.Now;
        }

        public string Format()
        {
            string tag = Level switch
            {
                LogLevel.Info => "[INFO]",
                LogLevel.Success => "[OK]  ",
                LogLevel.Warning => "[WARN]",
                LogLevel.Error => "[ERR] ",
                _ => "[LOG] "
            };
            return $"{Timestamp:HH:mm:ss} {tag} {Message}";
        }
    }
}