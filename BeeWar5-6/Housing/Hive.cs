using BeeWar.Bees;
using BeeWar.Collections;
using BeeWar.Exceptions;
using BeeWar.Logging;
using BeeWar.Products;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BeeWar.Housing
{
    // Улей: содержит пчёл и соты, моделирует день жизни улья.
    // Использует собственную обобщённую коллекцию BeeCollection&lt;Bee&gt;
    public class Hive : IHiveOperations
    {
        private readonly BeeCollection<Bee> _bees = new();
        private readonly Logger _logger;
        private Honey? _honeyInside;
        private readonly Random _random = new();

        public string Id { get; }
        public Honeycomb Comb { get; }
        public int BeeCount => _bees.Count;
        public IEnumerable<Bee> Bees => _bees;

        public int TotalDeaths { get; private set; }
        public int TotalBirths { get; private set; }

        public Hive(string id, Logger logger, int cells = 1000)
        {
            Id = id;
            _logger = logger;
            Comb = new Honeycomb(cells);
            _logger.Log<Hive>($"Создан улей {Id} (ячеек: {cells})", LogLevel.Info);
        }

        // ==================== IHiveOperations ====================

        public void AddBee(Bee bee) 
        {
            // === Пользовательское исключение ===
            if (bee == null)
                throw new HiveOperationException("Нельзя добавить null-пчелу.", hiveId: Id, operation: "AddBee");
            _bees.Add(bee);
            _logger.Log<Hive>($"В улей {Id} добавлена пчела: {bee.Name}", LogLevel.Info);
        }


        public bool RemoveBee(string beeName)
        {
            var b = _bees.FirstOrDefault(x => x.Name == beeName);
            if (b == null) return false;
            _bees.Remove(b);
            _logger.Log<Hive>($"Из улья {Id} удалена пчела: {beeName}", LogLevel.Warning);
            return true;
        }

        public double HarvestHoney(double kg) => Comb.Extract(kg);

        public Honey ProduceHoney(string sort)
        {
            // === Пользовательское исключение ===
            if (string.IsNullOrWhiteSpace(sort))
                throw new HiveOperationException("Сорт мёда не задан.", hiveId: Id, operation: "ProduceHoney");

            double kg = Comb.Extract(Comb.FilledKg);
            _honeyInside = new Honey(sort, kg);
            _logger.Log<Hive>($"Улей {Id}: произведено {kg:F3} кг мёда '{sort}'", LogLevel.Info);
            return _honeyInside;
        }

        public void Treat()
        {
            foreach (var bee in _bees)
                bee.Health = Math.Min(100, bee.Health + 20);
            _logger.Log<Hive>($"Улей {Id}: все пчёлы вылечены (+20 HP)", LogLevel.Info);
        }

        // ==================== Симуляция ====================

        public void SimulateDay(Action<string>? log = null)
        {
            foreach (var bee in _bees.Where(b => b.IsAlive).ToList())
            {
                if (bee is WorkerBee wb)
                {
                    string act = wb.DoWork();
                    double grams = 0.5 + wb.Energy / 200.0;
                    double placed = Comb.AddNectar(grams);
                    log?.Invoke($"  [{Id}] {act} В соты: {placed:F2} г.");
                }
                else
                {
                    log?.Invoke($"  [{Id}] {bee.DoWork()}");
                }
                bee.AgeOneDay();
            }

            int removed = _bees.RemoveAll(b => !b.IsAlive);
            if (removed > 0)
            {
                TotalDeaths += removed;
                log?.Invoke($"  [{Id}] [ГИБЕЛЬ] Погибло пчёл: {removed}. Осталось: {_bees.Count}");
                _logger.Log<Hive>($"В улье {Id} погибло {removed} пчёл (осталось {_bees.Count})", LogLevel.Warning);
            }

            ReplaceDeadQueen(log);
            BreedNewBees(log);
        }

        // ==================== Приватные методы ====================

        private void ReplaceDeadQueen(Action<string>? log)
        {
            var aliveQueen = _bees.OfType<Queen>().FirstOrDefault(q => q.IsAlive);
            if (aliveQueen != null) return;

            var workers = _bees.OfType<WorkerBee>().Where(b => b.IsAlive).ToList();
            if (workers.Count < 3) return;

            var newQueen = new Queen($"Матка-{Id}-новая", eggsPerDay: 1200);
            _bees.Add(newQueen);
            TotalBirths++;
            log?.Invoke($"  [{Id}] [МАТКА] Выведена новая матка: {newQueen.Name}");
            _logger.Log<Hive>($"В улье {Id} выведена новая матка: {newQueen.Name}", LogLevel.Success);
        }

        private void BreedNewBees(Action<string>? log)
        {
            var queen = _bees.OfType<Queen>().FirstOrDefault();
            if (queen == null || !queen.IsAlive)
            {
                log?.Invoke($"  [{Id}] [ВНИМАНИЕ] Нет живой матки — размножение остановлено.");
                _logger.Log<Hive>($"Улей {Id}: нет живой матки — размножение остановлено", LogLevel.Error);
                return;
            }

            int baseHatch = 2;
            if (queen.Health < 50) baseHatch = 1;
            if (queen.Health < 20) baseHatch = 0;

            int eggsToHatch = baseHatch + _random.Next(0, 2);
            eggsToHatch = Math.Min(eggsToHatch, 4);

            int available = queen.PendingEggs;
            int hatched = queen.TakeEggs(eggsToHatch);

            log?.Invoke($"  [{Id}] [ЯЙЦА] В наличии: {available}, попытка: {eggsToHatch}, вылупилось: {hatched}");

            if (hatched == 0) return;

            for (int i = 0; i < hatched; i++)
            {
                double r = _random.NextDouble();
                Bee newBee;
                bool hasOtherQueen = _bees.OfType<Queen>().Any(q => q.IsAlive && q != queen);

                if (r < 0.05 && !hasOtherQueen)
                    newBee = new Queen($"Матка-{Id}-{_bees.Count + 1}", eggsPerDay: 1000);
                else if (r < 0.25)
                    newBee = new Drone($"Трутень-{Id}-{_bees.Count + 1}");
                else
                    newBee = new WorkerBee($"Рабочая-{Id}-{_bees.Count + 1}");

                _bees.Add(newBee);
                TotalBirths++;
            }

            log?.Invoke($"  [{Id}] [РОЖДЕНИЕ] Родилось: {hatched}. Всего пчёл: {_bees.Count}");
            _logger.Log<Hive>($"В улье {Id} родилось {hatched} пчёл (всего {_bees.Count})", LogLevel.Success);
        }

        // ==================== Прочее ====================
        public string Status()
        {
            var q = _bees.OfType<Queen>().FirstOrDefault(b => b.IsAlive);
            int workers = _bees.OfType<WorkerBee>().Count();
            int drones = _bees.OfType<Drone>().Count();

            return $"Улей {Id}: всего пчёл {BeeCount} " +
                   $"(матка: {(q?.Name ?? "нет")}, рабочих: {workers}, трутней: {drones}) | " +
                   $"родилось: {TotalBirths}, погибло: {TotalDeaths} | {Comb}";
        }

        // Клонирование улья — демонстрация ICloneable в коллекции 
        public Hive CloneHive(string newId)
        {
            var copy = new Hive(newId, _logger, Comb.Cells);
            var beesCopy = _bees.DeepClone();
            foreach (var b in beesCopy)
                copy.AddBee(b);
            _logger.Log<Hive>($"Улей {Id} склонирован в {newId}", LogLevel.Info);
            return copy;
        }
    }
}