# ЛАБОРАТОРНАЯ РАБОТА 2
## Оптимизация тестового фреймворка с многопоточностью

---

## 🎯 ЦЕЛЬ

Оптимизация собственного фреймворка (из ЛР 1) с использованием многопоточности.

---

## 📋 ЧТО РЕАЛИЗОВАНО

### ✅ 1. Параллелизм (ThreadPool/Task)

**Где:** `ParallelRunner.cs`

```csharp
// Параллельное выполнение классов с тестами
Parallel.ForEach(testClasses, 
    new ParallelOptions { MaxDegreeOfParallelism = _config.MaxDegreeOfParallelism },
    cls => RunClass(cls, isParallel: true));
```

**Как работает:**
- Используется `Parallel.ForEach` для параллельного запуска тестов
- Каждый тест выполняется в отдельной задаче (Task)
- Контролируется количество одновременно работающих потоков

---

### ✅ 2. Конфигурация (MaxDegreeOfParallelism)

**Где:** `TestRunnerConfig.cs`

```csharp
public class TestRunnerConfig
{
    public int MaxDegreeOfParallelism { get; set; } = 4;  // Макс 4 теста одновременно
    public bool EnableParallelExecution { get; set; } = true;
    public int DefaultTimeoutMs { get; set; } = 30000;
}
```

**Настройка в Program.cs:**
```csharp
var config = new TestRunnerConfig
{
    MaxDegreeOfParallelism = 4,  // Можно изменить на 2, 8, 16...
    EnableParallelExecution = true,
    DefaultTimeoutMs = 30000
};
```

---

### ✅ 3. Синхронизация вывода (thread-safe)

**Где:** `ParallelRunner.cs`

```csharp
private readonly object _consoleLock = new object();

private void WriteToConsole(string message, bool newLine = true)
{
    lock (_consoleLock)  // ← Блокировка для потокобезопасности
    {
        if (newLine)
            Console.WriteLine(message);
        else
            Console.Write(message);
    }
}
```

**Почему нужно:**
Без `lock` несколько потоков могут одновременно писать в консоль → вывод перемешается.

**Для счетчиков:**
```csharp
Interlocked.Increment(ref _passed);  // ← Атомарная операция (thread-safe)
```

---

### ✅ 4. Время ожидания (Timeout)

**Где:** `Attributes.cs` + `ParallelRunner.cs`

**Добавлен атрибут TimeoutMs:**
```csharp
[TestMethod(TimeoutMs = 5000)]  // ← Макс 5 секунд
public void Test_Slow() { ... }
```

**Реализация:**
```csharp
private bool RunWithTimeout(object inst, MethodInfo method, int timeoutMs)
{
    var task = Task.Run(() => method.Invoke(inst, null));
    return task.Wait(timeoutMs);  // ← Ждем максимум timeoutMs
}
```

**Если превышен таймаут:**
```csharp
if (!success)
    throw new TimeoutException(timeout);  // ← Тест НЕ ПРОШЕЛ
```

---

### ✅ 5. Сравнение эффективности

**Где:** `ParallelRunner.cs` - методы `RunSequential` и `RunParallel`

**Что делает:**
1. Запускает все тесты **последовательно** → измеряет время
2. Запускает все тесты **параллельно** → измеряет время
3. Сравнивает результаты

**Вывод:**
```
═══ ПОСЛЕДОВАТЕЛЬНОЕ ВЫПОЛНЕНИЕ ═══
Время: 5.50 сек

═══ ПАРАЛЛЕЛЬНОЕ ВЫПОЛНЕНИЕ ═══
Время: 1.40 сек

╔════════════════════════════════════╗
║     СРАВНЕНИЕ ЭФФЕКТИВНОСТИ        ║
╚════════════════════════════════════╝

Последовательное: 5.50 сек
Параллельное:     1.40 сек

✓ Ускорение: 3.93x
✓ Улучшение: 74.5%
```

---

### ✅ 6. ДОПОЛНИТЕЛЬНО: Параллелизм на уровне методов внутри класса

**Где:** `ParallelRunner.RunClass()`

```csharp
// Параллельное выполнение методов внутри одного класса
Parallel.ForEach(methods,
    new ParallelOptions { MaxDegreeOfParallelism = _config.MaxDegreeOfParallelism },
    method => RunTestMethod(inst, method, cls));
```

**Что это значит:**
Не только классы запускаются параллельно, но и **методы внутри одного класса** тоже выполняются параллельно!

---

## 🔧 ИЗМЕНЕНИЯ ПО СРАВНЕНИЮ С ЛР 1

| Компонент | Лаб 1 | Лаб 2 |
|-----------|-------|-------|
| Runner | `Runner.cs` (последовательный) | `ParallelRunner.cs` (многопоточный) |
| Вывод | Обычный `Console.WriteLine` | `lock` для синхронизации |
| Счетчики | `_passed++` | `Interlocked.Increment(ref _passed)` |
| Выполнение | По одному тесту | До N тестов одновременно |
| Таймаут | Только для async | Для всех тестов |
| Конфигурация | Нет | `TestRunnerConfig` |
| Сравнение | Нет | Последовательно vs Параллельно |

---

## 📊 ДЕМОНСТРАЦИЯ ЭФФЕКТИВНОСТИ

### SlowTests.cs - специальные тесты для демонстрации

**11 тестов с задержкой 500мс каждый:**
- Последовательно: 11 × 0.5с = **5.5 секунд**
- Параллельно (4 потока): ~11 ÷ 4 × 0.5с = **~1.4 секунды**

**Ускорение: ~4x** 🚀

---

## 🎓 КЛЮЧЕВЫЕ КОНЦЕПЦИИ

### 1. Parallel.ForEach
```csharp
Parallel.ForEach(collection, 
    new ParallelOptions { MaxDegreeOfParallelism = 4 },
    item => Process(item));
```
**Что делает:** Обрабатывает элементы коллекции параллельно в нескольких потоках.

### 2. lock (синхронизация)
```csharp
lock (lockObject)
{
    // Только один поток может быть здесь одновременно
}
```
**Зачем:** Предотвращает гонку данных (race condition).

### 3. Interlocked (атомарные операции)
```csharp
Interlocked.Increment(ref counter);  // Thread-safe ++
```
**Зачем:** Безопасное изменение переменной из разных потоков.

### 4. Task.Wait(timeout)
```csharp
var task = Task.Run(() => DoWork());
if (!task.Wait(5000))  // Ждем макс 5 сек
    throw new TimeoutException();
```
**Зачем:** Ограничение времени выполнения.

### 5. ConcurrentBag<T>
```csharp
private readonly ConcurrentBag<TestResult> _results;
```
**Зачем:** Потокобезопасная коллекция для хранения результатов.

---

## 🚀 КАК ЗАПУСТИТЬ

```bash
dotnet build
dotnet run --project TestRunner/TestRunner.csproj
```

**Что увидите:**
1. Последовательное выполнение всех тестов
2. Параллельное выполнение всех тестов
3. Сравнение времени выполнения
4. Вычисление ускорения

---

## ⚙️ НАСТРОЙКА ПАРАЛЛЕЛИЗМА

В `Program.cs` можно изменить конфигурацию:

```csharp
var config = new TestRunnerConfig
{
    MaxDegreeOfParallelism = 2,   // Попробуйте 2, 4, 8
    EnableParallelExecution = true, // false для отключения
    DefaultTimeoutMs = 30000
};
```

**Эксперименты:**
- `MaxDegreeOfParallelism = 1` → как последовательное
- `MaxDegreeOfParallelism = 8` → максимальный параллелизм
- `MaxDegreeOfParallelism = Environment.ProcessorCount` → по количеству ядер CPU

---

## 🎯 СООТВЕТСТВИЕ ТРЕБОВАНИЯМ

| Требование | Реализовано | Где |
|------------|-------------|-----|
| Параллелизм (ThreadPool/Task) | ✅ | `Parallel.ForEach` в ParallelRunner |
| MaxDegreeOfParallelism | ✅ | TestRunnerConfig |
| Синхронизация вывода | ✅ | `lock (_consoleLock)` |
| Атрибут таймаута | ✅ | `TimeoutMs` в TestMethodAttribute |
| Сравнение эффективности | ✅ | RunSequential vs RunParallel |
| **Доп:** Параллелизм методов | ✅ | `Parallel.ForEach(methods, ...)` |

---

## 💡 ПОЧЕМУ ПАРАЛЛЕЛЬНОЕ БЫСТРЕЕ?

**Последовательно:**
```
Test1 (500ms) → Test2 (500ms) → Test3 (500ms) → Test4 (500ms)
Итого: 2000ms
```

**Параллельно (2 потока):**
```
Поток 1: Test1 (500ms) → Test3 (500ms)
Поток 2: Test2 (500ms) → Test4 (500ms)
Итого: 1000ms  ← В 2 раза быстрее!
```

---

## 📈 РЕЗУЛЬТАТЫ

При MaxDegreeOfParallelism = 4 и 11 медленных тестах:
- **Последовательно:** ~5.5 секунд
- **Параллельно:** ~1.4 секунды
- **Ускорение:** ~4x
- **Улучшение:** ~75%

**Вывод:** Параллельное выполнение значительно быстрее! ✅
