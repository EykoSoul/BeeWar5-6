using System;
using System.Collections.Concurrent;
using System.Threading;

namespace BeeWar.Logging
{
    // Журнал сортировки в отдельном потоке.
    // Поток сортировки (производитель) кладёт сообщения в очередь,
    // поток журнала (потребитель) забирает их и передаёт в Logger.
    public sealed class SortLogger : IDisposable
    {
        private readonly BlockingCollection<(LogLevel Level, string Text)> _queue = new();
        private readonly Logger _logger;
        private readonly Thread _thread;
        private bool _disposed;

        public SortLogger(Logger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _thread = new Thread(ProcessQueue) { Name = "SortLogThread", IsBackground = true };
            _thread.Start();
        }

        public void Started(int count)
            => Enqueue(LogLevel.Info, $"Старт сортировки: элементов {count}");

        public void Progress(long comparisons)
            => Enqueue(LogLevel.Info, $"Сортировка выполняется: сравнений {comparisons}");

        public void Finished(int count, long comparisons, TimeSpan elapsed)
            => Enqueue(LogLevel.Success,
                $"Сортировка завершена: обработано элементов {count}, " +
                $"сравнений {comparisons}, время {elapsed.TotalMilliseconds:F1} мс");

        public void Failed(string reason)
            => Enqueue(LogLevel.Error, $"Сортировка прервана: {reason}");

        // Вызывается из потока сортировки: только кладёт сообщение в очередь
        private void Enqueue(LogLevel level, string text)
            => _queue.Add((level, $"[поток-источник {Environment.CurrentManagedThreadId}] {text}"));

        // Работает в потоке журнала. Пока очередь пуста, поток спит
        private void ProcessQueue()
        {
            foreach (var (level, text) in _queue.GetConsumingEnumerable())
            {
                try
                {
                    _logger.Log<SortLogger>(
                        $"(поток журнала {Environment.CurrentManagedThreadId}) {text}", level);
                }
                catch (Exception ex)
                {
                    // Необработанное исключение в потоке завершило бы всю программу
                    Console.Error.WriteLine($"Ошибка потока журнала: {ex.Message}");
                }
            }
        }

        // Сообщаем, что новых записей не будет, и ждём, пока допишутся старые
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _queue.CompleteAdding();
            _thread.Join();
            _queue.Dispose();
        }
    }
}
