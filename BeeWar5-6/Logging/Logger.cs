using System;
using BeeWar.Exceptions;

namespace BeeWar.Logging
{
    // Класс-логгер. Публикует событие LogMessage
    public class Logger
    {
        private readonly object _sync = new(); // пишет только один поток за раз

        // Событие логирования. Подписчики получают аргументы
        public event EventHandler<LogMessageEventArgs>? LogMessage;

        // Обобщённый метод: логирует сообщение с указанием типа-категории
        public void Log<T>(string message, LogLevel level = LogLevel.Info)
        {
            Raise(level, $"[{typeof(T).Name}] {message}");
        }

        // Обобщённый метод: логирует сообщение категории по имени
        public void LogCategory<TCategory>(string message, LogLevel level = LogLevel.Info)
        {
            Raise(level, $"[{typeof(TCategory).Name}] {message}");
        }

        // Удобные обёртки
        public void Info(string message) => Raise(LogLevel.Info, message);
        public void Success(string message) => Raise(LogLevel.Success, message);
        public void Warning(string message) => Raise(LogLevel.Warning, message);
        public void Error(string message) => Raise(LogLevel.Error, message);

        // Поднять событие — передать всем подписчикам
        private void Raise(LogLevel level, string message)
        {
            lock (_sync)
            {
                var handlers = LogMessage;
                if (handlers == null) return;

                var args = new LogMessageEventArgs(level, message);
                foreach (EventHandler<LogMessageEventArgs> handler in handlers.GetInvocationList())
                {
                    try
                    {
                        handler(this, args);
                    }
                    catch (LogFileException ex)
                    {
                        // Сбой записи не должен останавливать программу:
                        // отключаем неисправный приёмник и сообщаем об этом остальным
                        LogMessage -= handler;
                        Console.Error.WriteLine(ex.Details);
                        ex.LogTo(this);
                    }
                }
            }
        }
    }
}