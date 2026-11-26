using System.Collections.Generic;
using System.Linq;
using BeeWar.Collections;
using BeeWar.Housing;
using BeeWar.Logging;

namespace BeeWar.Management
{
    public class Apiary
    {
        private readonly BeeCollection<Hive> _hives = new();
        private readonly Logger _logger;

        public string Name { get; }
        public IEnumerable<Hive> Hives => _hives;

        public Apiary(string name, Logger logger)
        {
            Name = name;
            _logger = logger;
            _logger.Log<Apiary>($"Создана пасека '{Name}'", LogLevel.Info);
        }

        public void AddHive(Hive h)
        {
            _hives.Add(h);
            _logger.Log<Apiary>($"На пасеку '{Name}' добавлен улей {h.Id}", LogLevel.Info);
        }

        public bool RemoveHive(string id)
        {
            var h = _hives.FirstOrDefault(x => x.Id == id);
            if (h == null) return false;
            _hives.Remove(h);
            _logger.Log<Apiary>($"С пасеки '{Name}' удалён улей {id}", LogLevel.Warning);
            return true;
        }

        public int TotalBees() => _hives.Sum(h => h.BeeCount);
        public double TotalFillKg() => _hives.Sum(h => h.Comb.FilledKg);
    }
}