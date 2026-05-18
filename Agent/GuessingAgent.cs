using System;
using System.IO;
using System.IO.Pipes;
using System.Threading.Tasks;

public class GuessingAgent
{
    public async Task Run(string[] args)
    {
        string name =
            args.Length > 0
            ? args[0]
            : "Agent";

        using var pipe = new NamedPipeClientStream(
            ".",
            "GuessPipe",
            PipeDirection.InOut,
            PipeOptions.Asynchronous);

        await pipe.ConnectAsync();

        using var reader = new StreamReader(pipe);

        using var writer =
            new StreamWriter(pipe)
            {
                AutoFlush = true
            };

        // send name
        await writer.WriteLineAsync($"HELLO:{name}");

        string? line = await reader.ReadLineAsync();

        if (line == null)
            return;

        if (!line.StartsWith("TARGET:"))
            return;

        int target =
            int.Parse(line.Substring(7));

        // random guessing
        Random rng =
            new Random(Guid.NewGuid().GetHashCode());

        long attempts = 0;

        while (true)
        {
            int guess = rng.Next(1, 1001);

            attempts++;

            if (guess == target)
            {
                await writer.WriteLineAsync(
                    $"RESULT:{name}:{target}:{attempts}");

                break;
            }

            if (attempts % 200000 == 0)
                await Task.Yield();
        }
    }
}
