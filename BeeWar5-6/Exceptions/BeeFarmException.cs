using System;
using BeeWar.Logging;

namespace BeeWar.Exceptions
{
    // Базовое пользовательское исключение для проекта BeeWar
    public class BeeFarmException : Exception
    {
        public DateTime OccurredAt { get; }

        public BeeFarmException(string message) : base(message)
        {
            OccurredAt = DateTime.Now;
        }

        public BeeFarmException(string message, Exception inner) : base(message, inner)
        {
            OccurredAt = DateTime.Now;
        }

        // Описание ситуации для журнала; наследники добавляют свой контекст
        public virtual string Details => Message;

        // Записывает внештатную ситуацию в журнал
        public void LogTo(Logger logger)
        {
            string text = $"{GetType().Name} ({OccurredAt:HH:mm:ss}): {Details}";
            if (InnerException != null)
                text += $" | причина: {InnerException.GetType().Name}: {InnerException.Message}";
            logger.Error(text);
        }
    }
}