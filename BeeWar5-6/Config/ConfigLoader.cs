using System;
using System.Collections.Generic;
using System.IO;
using BeeWar.Exceptions;
using BeeWar.Logging;

namespace BeeWar.Config
{
    // Загрузчик конфигурации из файла.
    public static class ConfigLoader
    {
        public static FarmConfig Load(string path, Logger? logger = null)
        {
            // === Пользовательское исключение: пустой путь ===
            if (string.IsNullOrWhiteSpace(path))
                throw new ConfigException("Путь к файлу конфигурации не задан.", configPath: path);

            // === Стандартное исключение: файл не найден ===
            if (!File.Exists(path))
            {
                logger?.Error($"Файл конфигурации не найден: {path}");
                throw new FileNotFoundException($"Файл конфигурации не найден: {path}", path);
            }

            Dictionary<string, string> dict;
            try
            {
                dict = ReadKeyValueFile(path);
            }
            catch (IOException ioEx)
            {
                // === Стандартное исключение ввода-вывода ===
                logger?.Error($"Ошибка чтения конфигурации: {ioEx.Message}");
                throw new ConfigException($"Не удалось прочитать файл конфигурации '{path}': {ioEx.Message}", ioEx, configPath: path);
            }

            catch (UnauthorizedAccessException accessEx)
            {
                logger?.Error($"Нет доступа к конфигурации: {accessEx.Message}");
                throw new ConfigException($"Нет доступа к файлу конфигурации '{path}'.", accessEx, configPath: path);
            }

            var config = new FarmConfig();

            // === Обработка каждого ключа с пользовательскими исключениями ===
            config.FarmName = GetString(dict, "FarmName", config.FarmName, path);
            config.BeekeeperName = GetString(dict, "BeekeeperName", config.BeekeeperName, path);
            config.SimulationDays = GetInt(dict, "SimulationDays", config.SimulationDays, path);

            config.HiveCount = GetInt(dict, "HiveCount", config.HiveCount, path);
            config.DefaultHiveCells = GetInt(dict, "DefaultHiveCells", config.DefaultHiveCells, path);
            config.DefaultWorkers = GetInt(dict, "DefaultWorkers", config.DefaultWorkers, path);
            config.DefaultDrones = GetInt(dict, "DefaultDrones", config.DefaultDrones, path);

            config.QueenEggsPerDay = GetInt(dict, "QueenEggsPerDay", config.QueenEggsPerDay, path);
            config.QueenMaxAge = GetInt(dict, "QueenMaxAge", config.QueenMaxAge, path);
            config.WorkerMaxAge = GetInt(dict, "WorkerMaxAge", config.WorkerMaxAge, path);
            config.DroneMaxAge = GetInt(dict, "DroneMaxAge", config.DroneMaxAge, path);

            config.BaseHatchPerDay = GetInt(dict, "BaseHatchPerDay", config.BaseHatchPerDay, path);
            config.MaxHatchPerDay = GetInt(dict, "MaxHatchPerDay", config.MaxHatchPerDay, path);
            config.MaxQueenHealthPenalty = GetInt(dict, "MaxQueenHealthPenalty",
                                                 config.MaxQueenHealthPenalty, path);

            config.LogFilePath = GetString(dict, "LogFilePath", config.LogFilePath, path);
            config.LogToConsole = GetBool(dict, "LogToConsole", config.LogToConsole, path);
            config.LogToFile = GetBool(dict, "LogToFile", config.LogToFile, path);

            Validate(config, path);

            logger?.Success($"Конфигурация загружена из '{path}'");
            return config;
        }

        // Читает файл как пары ключ=значение. Игнорирует пустые строки и #комментарии.
        private static Dictionary<string, string> ReadKeyValueFile(string path)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int lineNum = 0;

            foreach (var raw in File.ReadAllLines(path))
            {
                lineNum++;
                string line = raw.Trim();

                if (line.Length == 0 || line.StartsWith("#")) continue;

                int eq = line.IndexOf('=');
                if (eq < 0)
                {
                    // === Пользовательское исключение: неверная строка ===
                    throw new ConfigException($"Строка {lineNum}: ожидался формат 'ключ=значение', а получено '{line}'.", configPath: path);
                }

                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();

                if (key.Length == 0)
                    throw new ConfigException($"Строка {lineNum}: пустой ключ.", configPath: path);

                dict[key] = value;
            }

            return dict;
        }

        // ===== Хелперы с выбросом пользовательских исключений =====

        private static string GetString(Dictionary<string, string> d, string key,
                                        string fallback, string path)
        {
            return d.TryGetValue(key, out var v) ? v : fallback;
        }

        private static int GetInt(Dictionary<string, string> d, string key,
                                  int fallback, string path)
        {
            if (!d.TryGetValue(key, out var raw)) return fallback;

            // === Стандартное FormatException → пользовательское ConfigException ===
            try
            {
                return int.Parse(raw);
            }
            catch (FormatException fmtEx)
            {
                throw new ConfigException($"Ключ '{key}': не удалось разобрать число из '{raw}'.", fmtEx, configPath: path, key: key);
            }
            catch (OverflowException ovEx)
            {
                throw new ConfigException($"Ключ '{key}': число '{raw}' выходит за пределы int.", ovEx, configPath: path, key: key);
            }
        }

        private static bool GetBool(Dictionary<string, string> d, string key,
                                    bool fallback, string path)
        {
            if (!d.TryGetValue(key, out var raw)) return fallback;

            if (bool.TryParse(raw, out bool b)) return b;

            // === Пользовательское исключение: неверный bool ===
            throw new ConfigException($"Ключ '{key}': ожидалось true/false, получено '{raw}'.", configPath: path, key: key);
        }

        // Проверка диапазонов. Бросает ConfigException при нарушении
        private static void Validate(FarmConfig c, string path)
        {
            if (c.HiveCount <= 0)
                throw new ConfigException("HiveCount должен быть > 0.", path, "HiveCount");
            if (c.SimulationDays <= 0)
                throw new ConfigException("SimulationDays должен быть > 0.", path, "SimulationDays");
            if (c.DefaultWorkers < 0)
                throw new ConfigException("DefaultWorkers должен быть ≥ 0.", path, "DefaultWorkers");
            if (c.DefaultDrones < 0)
                throw new ConfigException("DefaultDrones должен быть ≥ 0.", path, "DefaultDrones");
            if (c.DefaultHiveCells <= 0)
                throw new ConfigException("DefaultHiveCells должен быть > 0.", path, "DefaultHiveCells");
            if (c.BaseHatchPerDay < 0 || c.MaxHatchPerDay < c.BaseHatchPerDay)
                throw new ConfigException("Некорректные значения BaseHatchPerDay/MaxHatchPerDay.", path, "BaseHatchPerDay/MaxHatchPerDay");
            if (c.WorkerMaxAge <= 0 || c.QueenMaxAge <= 0 || c.DroneMaxAge <= 0)
                throw new ConfigException("MaxAge всех типов пчёл должны быть > 0.", path, "Worker/Queen/DroneMaxAge");
        }
    }
}