using System;

namespace BeeWar.Exceptions
{
    // Ошибка при операции над ульем 
    public class HiveOperationException : BeeFarmException
    {
        public string? HiveId { get; }
        public string? Operation { get; }

        public HiveOperationException(string message, string? hiveId = null, string? operation = null) : base(message)
        {
            HiveId = hiveId;
            Operation = operation;
        }

        public HiveOperationException(string message, Exception inner, string? hiveId = null, string? operation = null) : base(message, inner)
        {
            HiveId = hiveId;
            Operation = operation;
        }

        public override string Details =>
            $"{Message} [улей: {HiveId ?? "-"}, операция: {Operation ?? "-"}]";

        public override string ToString()
        {
            string info = base.ToString();
            if (HiveId != null) info += $"\n  Улей: {HiveId}";
            if (Operation != null) info += $"\n  Операция: {Operation}";
            return info;
        }
    }
}