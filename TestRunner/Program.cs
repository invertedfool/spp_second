using System;
using System.Reflection;
using TestLibrary;

namespace TestRunner
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                var assembly = Assembly.Load("TestProject");

                // Конфигурация параллелизма
                var config = new TestRunnerConfig
                {
                    MaxDegreeOfParallelism = 4,  // Максимум 4 теста одновременно
                    EnableParallelExecution = true,
                    DefaultTimeoutMs = 30000
                };

                var runner = new ParallelRunner(config);
                runner.RunTests(assembly);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
            
            Console.WriteLine("\nНажмите любую клавишу...");
            Console.ReadKey();
        }
    }
}
