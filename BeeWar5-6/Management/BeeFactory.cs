using BeeWar.Bees;
using BeeWar.Housing;
using BeeWar.Logging;

namespace BeeWar.Management
{
    public abstract class BeeFactory
    {
        public abstract Queen CreateQueen(string name);
        public abstract WorkerBee CreateWorker(string name);
        public abstract Drone CreateDrone(string name);

        public Hive CreateFullHive(string hiveId, Logger logger,
                                   int workers = 5, int drones = 2, int cells = 1000)
        {
            var hive = new Hive(hiveId, logger, cells);
            hive.AddBee(CreateQueen("Матка-" + hiveId));
            for (int i = 0; i < workers; i++) hive.AddBee(CreateWorker($"Рабочая-{hiveId}-{i + 1}"));
            for (int i = 0; i < drones; i++) hive.AddBee(CreateDrone($"Трутень-{hiveId}-{i + 1}"));
            logger.Log<BeeFactory>(
                $"Создан полный улей {hiveId}: {workers} рабочих, {drones} трутней", LogLevel.Success);
            return hive;
        }
    }

    public class StandardBeeFactory : BeeFactory
    {
        public override Queen CreateQueen(string name) => new Queen(name);
        public override WorkerBee CreateWorker(string name) => new WorkerBee(name);
        public override Drone CreateDrone(string name) => new Drone(name);
    }
}