using System;

namespace BeeWar.Exceptions
{
    // Ошибка при чтении или разборе конфигурации
    public class ConfigException : BeeFarmException
    {
        public string? ConfigPath { get; }
        public string? Key { get; }

        public ConfigException(string message, string? configPath = null, string? key = null) : base(message)
        {
            ConfigPath = configPath;
            Key = key;
        }

        public ConfigException(string message, Exception inner, string? configPath = null, string? key = null) : base(message, inner)
        {
            ConfigPath = configPath;
            Key = key;
        }

        public override string Details =>
            $"{Message} [файл: {ConfigPath ?? "-"}, ключ: {Key ?? "-"}]";

        public override string ToString()
        {
            string info = base.ToString();
            if (ConfigPath != null) info += $"\n  Файл конфигурации: {ConfigPath}";
            if (Key != null) info += $"\n  Ключ: {Key}";
            return info;
        }
    }
}