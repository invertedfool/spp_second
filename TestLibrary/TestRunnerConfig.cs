namespace TestLibrary
{
    public class TestRunnerConfig
    {
        public int MaxDegreeOfParallelism { get; set; } = 4;

        public bool EnableParallelExecution { get; set; } = true;

        public int DefaultTimeoutMs { get; set; } = 30000;
    }
}
