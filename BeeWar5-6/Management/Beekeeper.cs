using BeeWar.Logging;
using BeeWar.Products;

namespace BeeWar.Management
{
    public class Beekeeper
    {
        private readonly Logger _logger;

        public string Name { get; set; }
        public Honey? LastBatch { get; private set; }

        public Beekeeper(string name, Logger logger)
        {
            Name = name;
            _logger = logger;
            _logger.Log<Beekeeper>($"Пчеловод '{Name}' приступил к работе", LogLevel.Info);
        }

        public void TreatAll(Apiary apiary)
        {
            _logger.Log<Beekeeper>($"{Name}: начало обработки всех ульев", LogLevel.Info);
            foreach (var h in apiary.Hives) h.Treat();
            _logger.Log<Beekeeper>($"{Name}: все ульи обработаны", LogLevel.Success);
        }

        public Honey ProduceFromApiary(Apiary apiary, string sort)
        {
            double totalKg = 0;
            foreach (var h in apiary.Hives)
                totalKg += h.HarvestHoney(h.Comb.FilledKg);

            LastBatch = new Honey(sort, totalKg);
            _logger.Log<Beekeeper>($"{Name}: произведено {totalKg:F3} кг мёда '{sort}'", LogLevel.Success);
            return LastBatch;
        }
    }
}