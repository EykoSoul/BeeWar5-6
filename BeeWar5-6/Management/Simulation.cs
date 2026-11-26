using System;
using System.Linq;
using BeeWar.Logging;
using BeeWar.Products;

namespace BeeWar.Management
{
    public class Simulation
    {
        private readonly Logger _logger;

        public Apiary Apiary { get; }
        public Beekeeper Beekeeper { get; }
        public int Day { get; private set; }

        public Simulation(Apiary apiary, Beekeeper beekeeper, Logger logger)
        {
            Apiary = apiary;
            Beekeeper = beekeeper;
            _logger = logger;
        }

        public void RunSeason(int days, bool verbose = false)
        {
            _logger.Log<Simulation>($"Начало симуляции: {days} дней", LogLevel.Info);
            Console.WriteLine($"\n=== Симуляция сезона: {days} дней ===");

            for (int d = 1; d <= days; d++)
            {
                Day++;
                if (verbose)
                    Console.WriteLine($"\n--- День {Day} ---");

                foreach (var hive in Apiary.Hives)
                {
                    if (verbose)
                        hive.SimulateDay(msg => Console.WriteLine(msg));
                    else
                        hive.SimulateDay(null);
                        //hive.SimulateDay(msg =>
                        //{
                          //  if (msg.Contains("[РОЖДЕНИЕ]") ||
                            //    msg.Contains("[ГИБЕЛЬ]") ||
                              //  msg.Contains("[МАТКА]") ||
                                //msg.Contains("[ВНИМАНИЕ]"))
                                //Console.WriteLine(msg);
                        //});
                }

                if (Day % 5 == 0)
                {
                    Console.WriteLine($"\n[День {Day}] Популяция:");
                    foreach (var h in Apiary.Hives)
                        Console.WriteLine($"  {h.Id}: пчёл {h.BeeCount}, " +
                                          $"родилось {h.TotalBirths}, погибло {h.TotalDeaths}");
                    _logger.Log<Simulation>(
                        $"День {Day}: всего пчёл {Apiary.TotalBees()}", LogLevel.Info);
                }
            }

            Console.WriteLine("\n=== Сезон завершён ===");
            _logger.Log<Simulation>("Симуляция завершена", LogLevel.Success);
        }

        public Honey FinishAndProduce(string sort)
        {
            var honey = Beekeeper.ProduceFromApiary(Apiary, sort);
            Console.WriteLine("\n--- Отчёт о качестве мёда ---");
            HoneyQuality.PrintReport(honey);
            _logger.Log<Simulation>(
                $"Качество мёда: {honey.EvaluateQuality():F1} ({honey.QualityCategory()})",
                LogLevel.Info);
            return honey;
        }
    }
}