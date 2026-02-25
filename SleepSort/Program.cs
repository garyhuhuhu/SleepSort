using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        var numbers = new long[] { 20, 5, 100, 1, 999999999999L, 90, 200, 40, 29 };

        var sorted = await LogarithmicSleepSort(numbers);

        Console.WriteLine("\n排序結果：" + string.Join(", ", sorted));
    }

    static async Task<long[]> LogarithmicSleepSort(long[] numbers, double coefficient = 50)
    {
        Console.WriteLine("開始 Logarithmic Sleep Sort...");

        var result = new ConcurrentQueue<long>();

        // 修正一：將所有數字（含 <= 0）統一計算相對 delay
        // 以最小的 log 值為基準，只計算差值，避免超大數字等太久
        // 對 n <= 0 指定一個極小的 offset 使其排在最前面
        double LogSafe(long n) => n > 0 ? Math.Log(n) : double.MinValue / 2;

        double minLog = numbers.Select(LogSafe).Min();

        // 修正二：使用相對 delay（差值），縮短整體等待時間
        var tasks = numbers.Select(async n =>
        {
            double relativeDelayMs = (LogSafe(n) - minLog) * coefficient;

            // 修正三：確保 delay 至少間隔 Task.Delay 精度（~15ms）的整數倍
            // 四捨五入到最近的 16ms 邊界，減少因 timer 精度造成的亂序
            double quantized = Math.Round(relativeDelayMs / 16.0) * 16.0;

            await Task.Delay(TimeSpan.FromMilliseconds(quantized));

            Console.WriteLine(n);
            result.Enqueue(n);
        });

        // 修正四：等待所有任務完成後，回傳收集到的排序結果
        await Task.WhenAll(tasks);

        Console.WriteLine("\n所有任務已完成！");

        return result.ToArray();
    }
}
