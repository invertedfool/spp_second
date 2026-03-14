using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using TestLibrary;

namespace TestRunner
{
    public class ParallelRunner
    {
        private readonly TestRunnerConfig _config;
        private readonly ConcurrentBag<TestResult> _results = new ConcurrentBag<TestResult>();
        private int _passed, _failed, _skipped;
        private readonly object _consoleLock = new object();

        public ParallelRunner(TestRunnerConfig config = null)
        {
            _config = config ?? new TestRunnerConfig();
        }

        public void RunTests(Assembly asm)
        {
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║     PARALLEL TEST RUNNER - ЛАБОРАТОРНАЯ РАБОТА 2           ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝\n");

            var testClasses = asm.GetTypes()
                .Where(t => t.GetCustomAttribute<TestClassAttribute>() != null)
                .ToList();

            Console.WriteLine($"Найдено классов с тестами: {testClasses.Count}");
            Console.WriteLine($"MaxDegreeOfParallelism: {_config.MaxDegreeOfParallelism}\n");

            // Запускаем последовательно для сравнения
            Console.WriteLine("═══ ПОСЛЕДОВАТЕЛЬНОЕ ВЫПОЛНЕНИЕ ═══");
            var sequentialTime = RunSequential(testClasses);

            // Очищаем результаты
            _results.Clear();
            _passed = _failed = _skipped = 0;

            Console.WriteLine("\n═══ ПАРАЛЛЕЛЬНОЕ ВЫПОЛНЕНИЕ ═══");
            var parallelTime = RunParallel(testClasses);


            PrintComparison(sequentialTime, parallelTime);
        }


        private TimeSpan RunSequential(List<Type> testClasses)
        {
            var sw = Stopwatch.StartNew();

            foreach (var cls in testClasses)
            {
                RunClass(cls, isParallel: false);
            }

            sw.Stop();
            PrintSummary("Последовательно", sw.Elapsed);
            return sw.Elapsed;
        }
        private TimeSpan RunParallel(List<Type> testClasses)
        {
            var sw = Stopwatch.StartNew();

            if (_config.EnableParallelExecution)
            {
                Parallel.ForEach(testClasses, 
                    new ParallelOptions { MaxDegreeOfParallelism = _config.MaxDegreeOfParallelism },
                    cls => RunClass(cls, isParallel: true));
            }
            else
            {
                foreach (var cls in testClasses)
                    RunClass(cls, isParallel: false);
            }

            sw.Stop();
            PrintSummary("Параллельно", sw.Elapsed);
            return sw.Elapsed;
        }

        private void RunClass(Type cls, bool isParallel)
        {
            WriteToConsole($"\nКласс: {cls.Name}");

            var inst = Activator.CreateInstance(cls);

            cls.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.GetCustomAttribute<ClassSetupAttribute>() != null)
                ?.Invoke(null, null);

            var methods = cls.GetMethods()
                .Where(m => m.GetCustomAttribute<TestMethodAttribute>() != null || 
                           m.GetCustomAttribute<AsyncTestMethodAttribute>() != null)
                .OrderBy(m => GetPriority(m))
                .ToList();

            if (isParallel && _config.EnableParallelExecution)
            {
                Parallel.ForEach(methods,
                    new ParallelOptions { MaxDegreeOfParallelism = _config.MaxDegreeOfParallelism },
                    method => RunTestMethod(inst, method, cls));
            }
            else
            {
                foreach (var method in methods)
                    RunTestMethod(inst, method, cls);
            }

            cls.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.GetCustomAttribute<ClassTeardownAttribute>() != null)
                ?.Invoke(null, null);
        }
        private void RunTestMethod(object inst, MethodInfo method, Type cls)
        {
            var testAttr = method.GetCustomAttribute<TestMethodAttribute>();
            var asyncAttr = method.GetCustomAttribute<AsyncTestMethodAttribute>();
            var isAsync = asyncAttr != null;

            var result = new TestResult
            {
                TestName = method.Name,
                ClassName = cls.Name
            };

            if (testAttr?.Skip == true)
            {
                WriteToConsole($"  {method.Name} - ПРОПУЩЕН ({testAttr.SkipReason})");
                Interlocked.Increment(ref _skipped);
                return;
            }

            if (asyncAttr?.Skip == true)
            {
                WriteToConsole($"  {method.Name} - ПРОПУЩЕН ({asyncAttr.SkipReason})");
                Interlocked.Increment(ref _skipped);
                return;
            }

            var timeout = testAttr?.TimeoutMs ?? asyncAttr?.TimeoutMs ?? _config.DefaultTimeoutMs;

            WriteToConsole($"  {method.Name}... ", newLine: false);

            var sw = Stopwatch.StartNew();

            try
            {
                var testInstance = Activator.CreateInstance(cls);

                Setup(testInstance);

                var success = RunWithTimeout(testInstance, method, timeout);

                if (!success)
                {
                    throw new TestLibrary.TimeoutException(timeout);
                }

                Teardown(testInstance);

                sw.Stop();
                WriteToConsole($"ПРОШЕЛ ({sw.ElapsedMilliseconds}ms)");
                Interlocked.Increment(ref _passed);
            }
            catch (Exception ex)
            {
                sw.Stop();
                Teardown(inst);
                var msg = ex.InnerException?.Message ?? ex.Message;
                WriteToConsole($"НЕ ПРОШЕЛ ({sw.ElapsedMilliseconds}ms)\n    {msg}");
                Interlocked.Increment(ref _failed);
            }

            _results.Add(result);
        }
        private bool RunWithTimeout(object inst, MethodInfo method, int timeoutMs)
        {
            var isAsync = method.GetCustomAttribute<AsyncTestMethodAttribute>() != null;

            if (isAsync)
            {
                var task = (Task)method.Invoke(inst, null);
                return task.Wait(timeoutMs);
            }
            else
            {
                var testData = method.GetCustomAttributes<TestDataAttribute>();
                
                var task = Task.Run(() =>
                {
                    if (testData.Any())
                    {
                        foreach (var data in testData)
                            method.Invoke(inst, data.Parameters);
                    }
                    else
                    {
                        method.Invoke(inst, null);
                    }
                });

                return task.Wait(timeoutMs);
            }
        }

        private void Setup(object inst)
        {
            inst.GetType().GetMethods()
                .FirstOrDefault(m => m.GetCustomAttribute<SetupAttribute>() != null)
                ?.Invoke(inst, null);
        }

        private void Teardown(object inst)
        {
            try
            {
                inst.GetType().GetMethods()
                    .FirstOrDefault(m => m.GetCustomAttribute<TeardownAttribute>() != null)
                    ?.Invoke(inst, null);
            }
            catch { }
        }

        private int GetPriority(MethodInfo m)
        {
            var testAttr = m.GetCustomAttribute<TestMethodAttribute>();
            if (testAttr != null) return testAttr.Priority;
            var asyncAttr = m.GetCustomAttribute<AsyncTestMethodAttribute>();
            return asyncAttr?.Priority ?? 100;
        }

        private void WriteToConsole(string message, bool newLine = true)
        {
            lock (_consoleLock)
            {
                if (newLine)
                    Console.WriteLine(message);
                else
                    Console.Write(message);
            }
        }

        private void PrintSummary(string mode, TimeSpan elapsed)
        {
            WriteToConsole($"\n--- Итоги ({mode}) ---");
            WriteToConsole($"Прошло: {_passed}");
            WriteToConsole($"Не прошло: {_failed}");
            WriteToConsole($"Пропущено: {_skipped}");
            WriteToConsole($"Время выполнения: {elapsed.TotalSeconds:F2} сек");
        }

        private void PrintComparison(TimeSpan sequential, TimeSpan parallel)
        {
            WriteToConsole("\n╔════════════════════════════════════════════════════════════╗");
            WriteToConsole("║                    СРАВНЕНИЕ ЭФФЕКТИВНОСТИ                 ║");
            WriteToConsole("╚════════════════════════════════════════════════════════════╝");
            WriteToConsole($"\nПоследовательное: {sequential.TotalSeconds:F2} сек");
            WriteToConsole($"Параллельное:     {parallel.TotalSeconds:F2} сек");
            
            if (parallel < sequential)
            {
                var speedup = sequential.TotalSeconds / parallel.TotalSeconds;
                var improvement = ((sequential - parallel).TotalSeconds / sequential.TotalSeconds) * 100;
                WriteToConsole($"\n✓ Ускорение: {speedup:F2}x");
                WriteToConsole($"✓ Улучшение: {improvement:F1}%");
            }
            else
            {
                WriteToConsole("\n✗ Параллельное выполнение не дало ускорения");
                WriteToConsole("  (возможно, тесты слишком быстрые или мало тестов)");
            }
        }
    }

    public class TestResult
    {
        public string TestName { get; set; }
        public string ClassName { get; set; }
    }
}
