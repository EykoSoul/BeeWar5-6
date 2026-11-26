using System;
using System.IO;
using System.Linq;
using System.Text;
using BeeWar.Bees;
using BeeWar.Collections;
using BeeWar.Config;
using BeeWar.Exceptions;
using BeeWar.Housing;
using BeeWar.Logging;
using BeeWar.Management;
using BeeWar.Products;

namespace BeeWar
{
    internal class Program
    {
        static async Task Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("########################################");
            Console.WriteLine("#      ПЧЕЛИНАЯ ФЕРМА — СИМУЛЯЦИЯ      #");
            Console.WriteLine("########################################");

            var logger = new Logger();
            var consoleWriter = new ConsoleLogWriter();
            logger.LogMessage += consoleWriter.OnLogMessage;

            // ==== Загрузка конфигурации с обработкой исключений ====
            FarmConfig config;
            Exception? configError = null; // запишем в файл, когда он будет открыт
            string configPath = Path.Combine(AppContext.BaseDirectory, "farm.ini");
            try
            {
                config = ConfigLoader.Load(configPath, logger);
                Console.WriteLine($"  {config}");
            }
            catch (ConfigException cfgEx)
            {
                configError = cfgEx;
                Console.WriteLine("\n[ОШИБКА КОНФИГУРАЦИИ]");
                Console.WriteLine(cfgEx.ToString());
                Console.WriteLine("\nИспользую значения по умолчанию.");
                config = new FarmConfig();
            }
            catch (FileNotFoundException fnfEx)
            {
                configError = fnfEx;
                Console.WriteLine("\n[ФАЙЛ НЕ НАЙДЕН]");
                Console.WriteLine(fnfEx.Message);
                Console.WriteLine("Использую значения по умолчанию.");
                config = new FarmConfig();
            }
            catch (IOException ioEx)
            {
                configError = ioEx;
                Console.WriteLine("\n[ОШИБКА ВВОДА-ВЫВОДА]");
                Console.WriteLine(ioEx.Message);
                Console.WriteLine("Использую значения по умолчанию.");
                config = new FarmConfig();
            }
            catch (Exception ex)
            {
                configError = ex;
                Console.WriteLine("\n[НЕИЗВЕСТНАЯ ОШИБКА]");
                Console.WriteLine(ex.Message);
                Console.WriteLine("Использую значения по умолчанию.");
                config = new FarmConfig();
            }

            if (config.LogToFile)
            {
                try
                {
                    string logPath = Path.Combine(AppContext.BaseDirectory, config.LogFilePath);
                    logger.LogMessage += new FileLogWriter(logPath).OnLogMessage;
                }
                catch (LogFileException logEx)
                {
                    logEx.LogTo(logger);
                }
            }

            if (configError is BeeFarmException farmError)
                farmError.LogTo(logger);
            else if (configError != null)
                logger.Error($"{configError.GetType().Name}: {configError.Message}");

            if (!config.LogToConsole)
                logger.LogMessage -= consoleWriter.OnLogMessage;

            logger.Log<Program>("Приложение запущено", LogLevel.Info);

            try
            {
                BeeFactory factory = new StandardBeeFactory();
                var apiary = new Apiary(config.FarmName, logger);
                var beekeeper = new Beekeeper(config.BeekeeperName, logger);

                Console.WriteLine($"\nПчеловод: {beekeeper.Name}");
                Console.WriteLine($"Пасека:   {apiary.Name}");

                // Создаём ульи по конфигу
                for (int i = 1; i <= config.HiveCount; i++)
                {
                    apiary.AddHive(factory.CreateFullHive(
                        $"H{i}", logger,
                        workers: config.DefaultWorkers,
                        drones: config.DefaultDrones,
                        cells: config.DefaultHiveCells));
                }

                Console.WriteLine($"\nСоздано ульев: {apiary.Hives.Count()}, пчёл: {apiary.TotalBees()}");
                foreach (var h in apiary.Hives) Console.WriteLine("  " + h.Status());

                // ====== Демонстрация пользовательского исключения ======
                Console.WriteLine("\n--- Проверка пользовательского исключения ---");
                try
                {
                    var testHive = apiary.Hives.First();
                    testHive.AddBee(null!);
                }
                catch (HiveOperationException hiveEx)
                {
                    Console.WriteLine("[ПЕРЕХВАЧЕНО HiveOperationException]");
                    Console.WriteLine(hiveEx.ToString());
                    hiveEx.LogTo(logger);
                }

                // ====== Полиморфизм ======
                Console.WriteLine("\n--- Полиморфизм: каждая пчела работает по-своему ---");
                foreach (var hive in apiary.Hives)
                {
                    Console.WriteLine($"\n  === Улей {hive.Id} ===");
                    foreach (var bee in hive.Bees)
                        Console.WriteLine("  " + bee.DoWork());
                }

                // ====== Инкапсуляция ======
                Console.WriteLine("\n--- Инкапсуляция: сеттер ограничивает значения ---");
                var testSub = new Substance("Тест", percent: 500, usefulness: 5);
                Console.WriteLine($"  Вещество(процент=500, полезность=5) -> {testSub}");
                var testBee = new WorkerBee("Контроль");
                testBee.Health = -10; Console.WriteLine($"  Здоровье = -10 -> {testBee.Health}");
                testBee.Health = 99999; Console.WriteLine($"  Здоровье = 99999 -> {testBee.Health}");

                // ====== Симуляция ======
                Console.WriteLine($"\n\n=========== СИМУЛЯЦИЯ {config.SimulationDays} ДНЕЙ ===========");
                var sim = new Simulation(apiary, beekeeper, logger);
                sim.RunSeason(config.SimulationDays);

                Console.WriteLine("\n--- Итоговое состояние ульев ---");
                foreach (var h in apiary.Hives) Console.WriteLine("  " + h.Status());

                int totalBirths = apiary.Hives.Sum(h => h.TotalBirths);
                int totalDeaths = apiary.Hives.Sum(h => h.TotalDeaths);
                Console.WriteLine($"\nВсего родилось: {totalBirths}, погибло: {totalDeaths}");
                Console.WriteLine($"Итоговая популяция: {apiary.TotalBees()} пчёл");

                // ====== Производство мёда ======
                var honey = sim.FinishAndProduce("Луговой мёд");

                Console.WriteLine("\n--- Сравнение сортов мёда ---");
                var forestHoney = new Honey("Лесной", 5.0);
                forestHoney.AddSubstance(new Substance("Падевые вещества", 4.0, 0.7));
                forestHoney.AddSubstance(new Substance("Вода", 22.0, 0.5));
                Console.WriteLine("  " + honey);
                Console.WriteLine("  " + forestHoney);

                Console.WriteLine("\n--- Смешивание двух партий мёда ---");
                var blend = HoneyQuality.Blend(honey, forestHoney, "Купаж");
                HoneyQuality.PrintReport(blend);
            }
            catch (HiveOperationException hEx)
            {
                Console.WriteLine("\n[ОШИБКА ОПЕРАЦИИ НАД УЛЬЕМ]");
                Console.WriteLine(hEx.ToString());
                hEx.LogTo(logger);
            }
            catch (IOException ioEx)
            {
                Console.WriteLine("\n[ОШИБКА ВВОДА-ВЫВОДА]");
                Console.WriteLine(ioEx.Message);
                logger.Error($"IOException: {ioEx.Message}");
            }
            catch (BeeFarmException bfEx)
            {
                Console.WriteLine("\n[ОШИБКА BEEWAR]");
                Console.WriteLine(bfEx.ToString());
                bfEx.LogTo(logger);
            }
            catch (Exception ex)
            {
                Console.WriteLine("\n[НЕОБРАБОТАННОЕ ИСКЛЮЧЕНИЕ]");
                Console.WriteLine(ex.ToString());
                logger.Error($"Unhandled: {ex.Message}");
            }

            // ========================================================
            // ДЕМОНСТРАЦИЯ ОБОБЩЁННОЙ КОЛЛЕКЦИИ
            // ========================================================
            Console.WriteLine("\n\n========= ДЕМОНСТРАЦИЯ ОБОБЩЁННОЙ КОЛЛЕКЦИИ =========");
            var workers = new BeeCollection<WorkerBee>();
            workers.Add(new WorkerBee("Пчела-1", health: 80));
            workers.Add(new WorkerBee("Пчела-2", health: 90));
            workers.Add(new WorkerBee("Пчела-3", health: 70));
            Console.WriteLine($"\n1. BeeCollection<WorkerBee>: {workers.Count} элементов");
            foreach (var w in workers)
                Console.WriteLine("   " + w.GetInfo());

            Console.WriteLine($"\n2. workers[1] = {workers[1].Name}");
            Console.WriteLine($"   Contains(workers[0]) = {workers.Contains(workers[0])}");

            var workersClone = (BeeCollection<WorkerBee>)workers.Clone();
            workersClone.Add(new WorkerBee("Новая"));
            Console.WriteLine($"\n3. Оригинал: {workers.Count}, клон: {workersClone.Count}");

            Console.WriteLine("\n4. Ковариантность (BeeCollection<WorkerBee> → IEnumerable<Bee>):");
            CovarianceDemo.PrintAll(workers);

            Console.WriteLine("\n5. Контравариантность (IComparer<Bee> → IComparer<Queen>):");
            ContravarianceDemo.Demo();

            Console.WriteLine($"\n6. Работа коллекции внутри улья: H1 = {config.DefaultWorkers + config.DefaultDrones + 1} пчёл");

            Console.WriteLine("\n7. Ограничение where T : class:");
            Console.WriteLine("   BeeCollection<WorkerBee>   OK (ссылочный тип)");
            Console.WriteLine("   BeeCollection<int>         НЕ компилируется (int — не class)");

            int removedW = workers.RemoveAll(w => w.Health < 75);
            Console.WriteLine($"\n8. RemoveAll(Health < 75): удалено {removedW}, осталось {workers.Count}");

            // ========================================================
            // СОРТИРОВКА И СРАВНЕНИЕ ЧЕРЕЗ ДЕЛЕГАТЫ
            // ========================================================
            Console.WriteLine("\n\n========= СОРТИРОВКА И СРАВНЕНИЕ ЧЕРЕЗ ДЕЛЕГАТЫ =========");
            var testBees = new BeeCollection<Bee>();
            testBees.Add(new WorkerBee("Рабочая-А", health: 70, ageDays: 10));
            testBees.Add(new WorkerBee("Рабочая-Б", health: 95, ageDays: 25));
            testBees.Add(new WorkerBee("Рабочая-В", health: 40, ageDays: 5));
            testBees.Add(new Queen("Матка-1", health: 88, ageDays: 100));
            testBees.Add(new Drone("Трутень-1", health: 60, ageDays: 15));

            Console.WriteLine("\nИсходный набор:");
            testBees.ForEach(BeeComparers.PrintInfo);

            Console.WriteLine("\n1. Сортировка по здоровью (Func<Bee,Bee,int>):");
            testBees.Sort(BeeComparers.ByHealth);
            testBees.ForEach(BeeComparers.PrintInfo);

            Console.WriteLine("\n2. Сортировка по имени:");
            testBees.Sort(BeeComparers.ByName);
            testBees.ForEach(BeeComparers.PrintInfo);

            Console.WriteLine("\n3. Сортировка по возрасту (SortBy, Func<Bee,int>):");
            testBees.SortBy(BeeComparers.AgeKey);
            testBees.ForEach(BeeComparers.PrintInfo);

            Console.WriteLine("\n4. Сортировка по энергии (по убыванию, лямбда):");
            testBees.Sort((a, b) => b.Energy.CompareTo(a.Energy));
            testBees.ForEach(BeeComparers.PrintInfo);

            Console.WriteLine("\n5. Сравнение двух элементов (Compare):");
            var b1 = testBees[0]; var b2 = testBees[1];
            int cmp = testBees.Compare(b1, b2, BeeComparers.ByHealth);
            Console.WriteLine($"   {b1.Name} vs {b2.Name} по здоровью: {cmp} " +
                              $"({(cmp < 0 ? "меньше" : cmp > 0 ? "больше" : "равно")})");

            Console.WriteLine("\n6. Find / FindAll (Predicate<Bee>):");
            var weak = testBees.Find(BeeComparers.IsWeak);
            Console.WriteLine($"   Первая слабая пчела: {weak?.Name ?? "нет"}");
            var allWeak = testBees.FindAll(BeeComparers.IsWeak);
            Console.WriteLine($"   Всего слабых пчёл: {allWeak.Count}");

            Console.WriteLine("\n7. Лечим всех через ForEach (Action<Bee>):");
            testBees.ForEach(BeeComparers.Heal);
            testBees.ForEach(BeeComparers.PrintInfo);

            Console.WriteLine("\n8. MinBy / MaxBy по здоровью:");
            var minHp = testBees.MinBy(BeeComparers.HealthKey);
            var maxHp = testBees.MaxBy(BeeComparers.HealthKey);
            Console.WriteLine($"   Min HP: {minHp?.Name} ({minHp?.Health}%)");
            Console.WriteLine($"   Max HP: {maxHp?.Name} ({maxHp?.Health}%)");

            Console.WriteLine("\n9. Сортировка через IComparer<Bee>:");
            testBees.Sort(new BeeHealthComparer());
            testBees.ForEach(BeeComparers.PrintInfo);

            // ========================================================
            // АСИНХРОННАЯ СОРТИРОВКА И ПОТОК ЖУРНАЛА
            // ========================================================
            Console.WriteLine("\n\n========= АСИНХРОННАЯ СОРТИРОВКА =========");
            var random = new Random();
            var swarm = new BeeCollection<Bee>();
            for (int i = 1; i <= 20000; i++)
                swarm.Add(new WorkerBee($"Пчела-{i}", health: random.Next(1, 101)));

            // using: при выходе из блока поток журнала допишет очередь и завершится
            using (var sortLog = new SortLogger(logger))
            {
                try
                {
                    Task sortTask = swarm.SortAsync(BeeComparers.ByHealth, sortLog, progressStep: 50000);
                    Console.WriteLine($"Основной поток {Environment.CurrentManagedThreadId} " +
                                      "не заблокирован: сортировка запущена.");
                    await sortTask;
                }
                catch (InvalidOperationException sortEx)
                {
                    logger.Error($"InvalidOperationException: {sortEx.Message}");
                }
            }
            Console.WriteLine($"Минимальное здоровье: {swarm[0].Health}, " +
                              $"максимальное: {swarm[swarm.Count - 1].Health}");

            logger.Log<Program>("Приложение завершило работу", LogLevel.Success);
        }
    }
}