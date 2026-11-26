using System;
using System.Collections.Generic;
using System.Text;

namespace BeeWar.Logging
{
    // Подписчик, который печатает сообщения в консоль
    public class ConsoleLogWriter : ILogWriter
    {
        public string Name => "Console";
        public void OnLogMessage(object? sender, LogMessageEventArgs e)
        {
            Console.WriteLine(e.Format());
        }
    }
}
