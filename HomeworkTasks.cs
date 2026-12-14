using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text.RegularExpressions;

namespace ThreadsAndAsyncHomework;

internal record RaceResult(int Place, string Horse, double Seconds);
internal record SearchResult(string Name, string Path, long? Count, string? Error);
internal record BarUpdate(int Value, byte Red, byte Green, byte Blue);

internal static class HomeworkTasks
{
    public static void FillBar(Action<BarUpdate> update, bool randomColor, CancellationToken token)
    {
        int value = 0;
        byte red = 40, green = 120, blue = 190;

        while (value < 100)
        {
            token.ThrowIfCancellationRequested();
            value = Math.Min(100, value + Random.Shared.Next(1, 11));
            if (randomColor)
            {
                red = (byte)Random.Shared.Next(30, 220);
                green = (byte)Random.Shared.Next(30, 220);
                blue = (byte)Random.Shared.Next(30, 220);
            }
            update(new BarUpdate(value, red, green, blue));
            if (value < 100 && token.WaitHandle.WaitOne(Random.Shared.Next(35, 140)))
                token.ThrowIfCancellationRequested();
        }
    }

    public static async Task<List<RaceResult>> RunRace(Action<BarUpdate>[] updates, CancellationToken token)
    {
        var results = new List<RaceResult>();
        var stopwatch = Stopwatch.StartNew();
        Task[] horses = updates.Select((update, index) => Task.Run(() =>
        {
            FillBar(update, false, token);
            lock (results)
                results.Add(new RaceResult(results.Count + 1, $"Кінь {index + 1}", stopwatch.Elapsed.TotalSeconds));
        }, token)).ToArray();

        await Task.WhenAll(horses);
        return results;
    }

    public static List<BigInteger> Fibonacci(BigInteger limit, CancellationToken token)
    {
        var numbers = new List<BigInteger>();
        BigInteger a = 0, b = 1;
        while (a <= limit)
        {
            token.ThrowIfCancellationRequested();
            numbers.Add(a);
            (a, b) = (b, a + b);
        }
        return numbers;
    }

    public static async Task<long> CountWordAsync(string file, string word, CancellationToken token)
    {
        string pattern = $@"(?<!\w){Regex.Escape(word)}(?!\w)";
        var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        using var reader = new StreamReader(file);
        long count = 0;
        while (await reader.ReadLineAsync(token) is string line)
        {
            token.ThrowIfCancellationRequested();
            count += regex.Count(line);
        }
        return count;
    }

    public static async Task<List<SearchResult>> SearchDirectoryAsync(
        string directory, string word, CancellationToken token)
    {
        var results = new List<SearchResult>();
        var pending = new Stack<string>();
        pending.Push(directory);

        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            string current = pending.Pop();

            try
            {
                foreach (string subdirectory in Directory.EnumerateDirectories(current))
                {
                    if ((File.GetAttributes(subdirectory) & FileAttributes.ReparsePoint) == 0)
                        pending.Push(subdirectory);
                }

                foreach (string file in Directory.EnumerateFiles(current))
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        long count = await CountWordAsync(file, word, token);
                        results.Add(new SearchResult(Path.GetFileName(file), file, count, null));
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        results.Add(new SearchResult(Path.GetFileName(file), file, null, ex.Message));
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                results.Add(new SearchResult(Path.GetFileName(current), current, null, ex.Message));
            }
        }
        return results;
    }
}
