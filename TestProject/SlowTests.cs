using System.Threading;
using System.Threading.Tasks;
using TestLibrary;
using TestedProject;

namespace TestProject
{
    [TestClass]
    public class SlowTests
    {
        private Calculator _calc;

        [Setup]
        public void Setup() => _calc = new Calculator();
        
        [TestMethod(Priority = 1, Description = "Медленный тест 1", TimeoutMs = 5000)]
        public void Test_Slow1()
        {
            Thread.Sleep(500); 
            Assert.AreEqual(10, _calc.Add(5, 5));
        }

        [TestMethod(Priority = 1, Description = "Медленный тест 2", TimeoutMs = 5000)]
        public void Test_Slow2()
        {
            Thread.Sleep(500);
            Assert.AreEqual(3, _calc.Subtract(8, 5));
        }

        [TestMethod(Priority = 1, Description = "Медленный тест 3", TimeoutMs = 5000)]
        public void Test_Slow3()
        {
            Thread.Sleep(500);
            Assert.AreEqual(20, _calc.Multiply(4, 5));
        }

        [TestMethod(Priority = 1, Description = "Медленный тест 4", TimeoutMs = 5000)]
        public void Test_Slow4()
        {
            Thread.Sleep(500);
            Assert.AreEqual(2.5, _calc.Divide(5, 2));
        }

        [TestMethod(Priority = 2, Description = "Медленный тест 5", TimeoutMs = 5000)]
        public void Test_Slow5()
        {
            Thread.Sleep(500);
            Assert.AreEqual(120, _calc.Factorial(5));
        }

        [TestMethod(Priority = 2, Description = "Медленный тест 6", TimeoutMs = 5000)]
        public void Test_Slow6()
        {
            Thread.Sleep(500);
            Assert.IsTrue(_calc.IsPrime(7));
        }

        [TestMethod(Priority = 2, Description = "Медленный тест 7", TimeoutMs = 5000)]
        public void Test_Slow7()
        {
            Thread.Sleep(500);
            Assert.IsFalse(_calc.IsPrime(8));
        }

        [TestMethod(Priority = 2, Description = "Медленный тест 8", TimeoutMs = 5000)]
        public void Test_Slow8()
        {
            Thread.Sleep(500);
            Assert.AreEqual(3.0, _calc.Average(new[] { 1, 2, 3, 4, 5 }));
        }

        
        [AsyncTestMethod(Priority = 3, TimeoutMs = 5000)]
        public async Task Test_SlowAsync1()
        {
            await Task.Delay(500);
            var result = await _calc.AddAsync(10, 20);
            Assert.AreEqual(30, result);
        }

        [AsyncTestMethod(Priority = 3, TimeoutMs = 5000)]
        public async Task Test_SlowAsync2()
        {
            await Task.Delay(500);
            var result = await _calc.AddAsync(15, 25);
            Assert.AreEqual(40, result);
        }

        
        [TestMethod(Priority = 10, Skip = false, Description = "Тест с превышением таймаута", TimeoutMs = 100)]
        public void Test_Timeout()
        {
            Thread.Sleep(200);
            Assert.IsTrue(true);
        }
    }
}
