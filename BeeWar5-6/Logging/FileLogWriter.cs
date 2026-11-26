using System;
using System.IO;
using BeeWar.Exceptions;

namespace BeeWar.Logging
{
    // Подписчик, который пишет сообщения в файл
    public class FileLogWriter : ILogWriter
    {
        private readonly string _path;

        public string Name => $"File({_path})";

        public FileLogWriter(string path)
        {
            _path = path;
            // Создаём/очищаем файл при первом создании
            Write(() => File.WriteAllText(_path, $"=== Лог сессии {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===\n"));
        }

        public void OnLogMessage(object? sender, LogMessageEventArgs e)
        {
            Write(() => File.AppendAllText(_path, e.Format() + Environment.NewLine));
        }

        // Стандартные исключения записи переводятся в пользовательское
        private void Write(Action action)
        {
            try
            {
                action();
            }
            catch (IOException ex)
            {
                throw new LogFileException("Ошибка ввода-вывода при записи лога.", ex, _path);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new LogFileException("Нет доступа к файлу лога.", ex, _path);
            }
            catch (ArgumentException ex)
            {
                throw new LogFileException("Некорректный путь к файлу лога.", ex, _path);
            }
        }
    }
}