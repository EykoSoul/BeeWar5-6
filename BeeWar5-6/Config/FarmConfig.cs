namespace BeeWar.Config
{
    // Модель конфигурации фермы.
    public class FarmConfig
    {
        public string FarmName { get; set; } = "Пчелиная ферма";
        public string BeekeeperName { get; set; } = "Пчеловод";
        public int SimulationDays { get; set; } = 60;

        public int HiveCount { get; set; } = 3;
        public int DefaultHiveCells { get; set; } = 800;
        public int DefaultWorkers { get; set; } = 5;
        public int DefaultDrones { get; set; } = 2;

        public int QueenEggsPerDay { get; set; } = 1500;
        public int QueenMaxAge { get; set; } = 150;
        public int WorkerMaxAge { get; set; } = 60;
        public int DroneMaxAge { get; set; } = 40;

        public int BaseHatchPerDay { get; set; } = 2;
        public int MaxHatchPerDay { get; set; } = 4;
        public int MaxQueenHealthPenalty { get; set; } = 50;

        public string LogFilePath { get; set; } = "bee_farm.log";
        public bool LogToConsole { get; set; } = true;
        public bool LogToFile { get; set; } = true;

        public override string ToString()
        {
            return $"FarmConfig: {FarmName} | пчеловод: {BeekeeperName} | " +
                   $"дней: {SimulationDays} | ульев: {HiveCount} | " +
                   $"лог: {LogFilePath} (console={LogToConsole}, file={LogToFile})";
        }
    }
}