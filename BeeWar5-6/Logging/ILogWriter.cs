using System;
using System.Collections.Generic;
using System.Text;

namespace BeeWar.Logging
{
    // Единый интерфейс для всех источников вывода лога
    public interface ILogWriter
    {
        void OnLogMessage(object? sender, LogMessageEventArgs e);
        string Name { get; }
    }
}
