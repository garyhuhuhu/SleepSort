# 🔢 Logarithmic Sleep Sort

A C# implementation of **Sleep Sort** with a **logarithmic delay optimization**, designed to handle large numbers efficiently while maintaining sort stability.

---

## 📖 What is Sleep Sort?

**Sleep Sort** is a humorous yet fascinating sorting algorithm first popularized on internet forums around 2011.

The core idea is deceptively simple:

> For each number `n` in the input, spawn a concurrent task that **sleeps for a duration proportional to `n`**, then outputs `n` when it wakes up.

Since smaller numbers sleep for less time, they wake up and print first — producing a sorted output **without any explicit comparison**.

### Basic Example

```
Input:  [5, 3, 8, 1]

Task A sleeps 5ms → prints 5
Task B sleeps 3ms → prints 3
Task C sleeps 8ms → prints 8
Task D sleeps 1ms → prints 1

Output order: 1, 3, 5, 8  ✅
```

---

## ⚠️ The Problem with Naive Sleep Sort

The naive implementation has several critical flaws:

### 1. Linear delay doesn't scale
If the input contains `999999999999`, a linear delay of `n * coefficient` milliseconds would require waiting **millions of seconds**. Completely impractical.

### 2. `Task.Delay` has ~15ms precision
The OS timer resolution on most systems is approximately **15–16ms**. Two numbers whose delays differ by less than 15ms may fire in the wrong order.

For example:
```
Math.Log(29) * 50 ≈ 167ms
Math.Log(30) * 50 ≈ 170ms
Difference = 3ms  →  Timer cannot distinguish them  ❌
```

### 3. Negative numbers and zero break ordering
`Math.Log(n)` is undefined for `n ≤ 0`. A naive check that immediately prints them causes them to always appear first, regardless of their actual value relative to other numbers.

### 4. No return value
A sort algorithm that only prints to console is not reusable.

---

## ✅ This Implementation: Logarithmic Sleep Sort

This project addresses all of the above issues with four key improvements.

---

### Improvement 1 — Logarithmic Delay

Instead of sleeping for `n` milliseconds, each task sleeps for:

```
delay = Math.Log(n) * coefficient
```

| n               | Linear delay (ms) | Log delay (ms, coeff=50) |
|-----------------|-------------------|--------------------------|
| 1               | 1                 | 0                        |
| 100             | 100               | 230                      |
| 10,000          | 10,000            | 460                      |
| 999,999,999,999 | ~11 days          | 1,382                    |

The logarithm compresses the enormous range of possible values into a manageable delay window, making the algorithm practical for large numbers.

---

### Improvement 2 — Relative Delay (Baseline Subtraction)

Instead of computing absolute delays from zero, we subtract the **minimum log value** in the array:

```
relativeDelay = (Log(n) - minLog) * coefficient
```

This means the **smallest element always fires immediately at 0ms**, and all other delays are relative to it. The total waiting time equals only the log-difference between the largest and smallest elements — not the absolute log of the largest.

```
Input: [1, 5, 20, 100]

minLog = Log(1) = 0

Delays:
  1   → (0.00 - 0) * 50 =   0ms
  5   → (1.61 - 0) * 50 =  80ms
  20  → (3.00 - 0) * 50 = 150ms
  100 → (4.61 - 0) * 50 = 230ms
```

---

### Improvement 3 — Timer Quantization

To work around the ~15ms OS timer precision, each computed delay is **rounded to the nearest 16ms boundary**:

```
quantized = Math.Round(relativeDelay / 16.0) * 16.0
```

This ensures that numbers with very similar log values are snapped to the **same timer tick** (treated as equal), rather than firing in an unpredictable order due to timer jitter.

```
167ms → rounds to 160ms  (10 × 16ms)
170ms → rounds to 176ms  (11 × 16ms)
```

Numbers that truly belong in the same "bucket" will fire together, and numbers in different buckets are guaranteed at least 16ms apart.

---

### Improvement 4 — Safe Handling of n ≤ 0

A `LogSafe()` helper assigns `double.MinValue / 2` to any `n ≤ 0`, giving it the smallest possible log value. After baseline subtraction, these numbers receive a delay of `0ms` and naturally appear at the front of the output — which is the correct sorted position for non-positive numbers.

```csharp
double LogSafe(long n) => n > 0 ? Math.Log(n) : double.MinValue / 2;
```

---

### Improvement 5 — Returns Sorted Array

The function signature is:

```csharp
static async Task<long[]> LogarithmicSleepSort(long[] numbers, double coefficient = 50)
```

Results are collected into a **`ConcurrentQueue<long>`** (thread-safe) as each task completes, and returned as a `long[]` after all tasks finish. This makes the function composable and testable.

---

## 🔄 Full Algorithm Flow

```
Input array
    │
    ▼
Compute LogSafe(n) for each element
    │
    ▼
Find minLog = minimum of all LogSafe values
    │
    ▼
For each n, spawn async Task:
    ├─ relativeDelay = (LogSafe(n) - minLog) * coefficient
    ├─ quantized     = Round(relativeDelay / 16) * 16
    ├─ await Task.Delay(quantized ms)
    └─ Enqueue n into ConcurrentQueue
    │
    ▼
await Task.WhenAll(all tasks)
    │
    ▼
Return ConcurrentQueue as sorted long[]
```

---

## 🧪 Sample Output

```
Input:  [20, 5, 100, 1, 999999999999, 90, 200, 40, 29]

開始 Logarithmic Sleep Sort...
1
5
20
29
40
90
100
200
999999999999

所有任務已完成！

排序結果：1, 5, 20, 29, 40, 90, 100, 200, 999999999999
```

---

## ⚙️ Parameters

| Parameter     | Type     | Default | Description                                                             |
|---------------|----------|---------|-------------------------------------------------------------------------|
| `numbers`     | `long[]` | —       | The input array to sort                                                 |
| `coefficient` | `double` | `50`    | Multiplier for delay. Higher = more stable sort, longer total wait time |

### Tuning `coefficient`

- **Too low** (e.g. `5`): delays are too short, timer quantization causes many collisions → less stable
- **Too high** (e.g. `500`): very stable, but slow
- **Sweet spot**: `50–100` for most use cases

---

## 🚀 How to Run

```bash
dotnet run --project SleepSort
```

Requires [.NET 10 SDK](https://dotnet.microsoft.com/download) or later.

---

## 📊 Complexity

| Property          | Value                                                              |
|-------------------|--------------------------------------------------------------------|
| Time complexity   | `O(n)` tasks spawned, total wall time `O(log(max) * coefficient)` ms |
| Space complexity  | `O(n)`                                                             |
| Comparison-based? | ❌ No comparisons used                                             |
| Stable?           | ⚠️ Depends on `coefficient` and OS timer resolution               |
| Practical?        | 😄 No — but educational and fun                                    |

---

## 📚 References

- [Sleep Sort — Original 4chan post (archived)](https://dis.4chan.org/read/prog/1295544154)
- [Task.Delay and timer resolution — Microsoft Docs](https://learn.microsoft.com/en-us/dotnet/api/system.threading.tasks.task.delay)
- [ConcurrentQueue — Microsoft Docs](https://learn.microsoft.com/en-us/dotnet/api/system.collections.concurrent.concurrentqueue-1)
