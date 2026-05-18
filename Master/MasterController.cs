using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading.Tasks;

public class MasterController
{
    public async Task Run(string[] args)
    {
        int n = 2;
        bool affinity = false;

        if (args.Length > 0 && int.TryParse(args[0], out int parsed))
            n = parsed;

        if (args.Any(a => a == "--affinity"))
            affinity = true;

        Console.WriteLine($"Starting {n} agents");

        int target = Random.Shared.Next(1, 1001);

        Console.WriteLine($"Target number: {target}");

        string agentPath = GetAgentPath();

        List<Process> processes = new();

        // start all agents
        for (int i = 1; i <= n; i++)
        {
            string name;

            if (n == 2)
                name = i == 1 ? "First" : "Second";
            else
                name = i.ToString();

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = agentPath,
                Arguments = name,
                UseShellExecute = false
            };

            Process p = Process.Start(psi)!;

            processes.Add(p);

            // set cpu affinity
            if (affinity)
            {
                try
                {
                    int core = (i - 1) % Environment.ProcessorCount;

                    long mask = 1L << core;

                    p.ProcessorAffinity = (IntPtr)mask;

                    Console.WriteLine($"Agent {name} -> Core {core}");
                }
                catch
                {
                    Console.WriteLine("Could not set affinity");
                }
            }
        }

        List<NamedPipeServerStream> servers = new();

        // create servers
        for (int i = 0; i < n; i++)
        {
            servers.Add(
                new NamedPipeServerStream(
                    "GuessPipe",
                    PipeDirection.InOut,
                    n,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous));
        }

        Console.WriteLine("Waiting for agents...");

        // wait for all connections
        await Task.WhenAll(
            servers.Select(s => s.WaitForConnectionAsync()));

        List<StreamReader> readers = new();
        List<StreamWriter> writers = new();

        foreach (var server in servers)
        {
            readers.Add(new StreamReader(server));

            writers.Add(
                new StreamWriter(server)
                {
                    AutoFlush = true
                });
        }

        string[] names = new string[n];

        // read names
        for (int i = 0; i < n; i++)
        {
            string? hello = await readers[i].ReadLineAsync();

            if (hello != null && hello.StartsWith("HELLO:"))
                names[i] = hello.Substring(6);
            else
                names[i] = $"Agent{i}";
        }

        ConcurrentDictionary<string, Stopwatch> timers = new();

        foreach (string name in names)
        {
            timers[name] = Stopwatch.StartNew();
        }

        // send target to all
        for (int i = 0; i < n; i++)
        {
            await writers[i].WriteLineAsync($"TARGET:{target}");
        }

        Console.WriteLine("Waiting for result...");

        List<Task<(string name, string msg)>> tasks = new();

        // wait for replies
        for (int i = 0; i < n; i++)
        {
            tasks.Add(ReadResult(readers[i], names[i]));
        }

        // first one wins
        Task<(string name, string msg)> winnerTask =
            await Task.WhenAny(tasks);

        var winner = await winnerTask;

        timers[winner.name].Stop();

        Console.WriteLine();
        Console.WriteLine(winner.msg);

        Console.WriteLine($"Winner: Agent {winner.name}");

        Console.WriteLine(
            $"Time: {timers[winner.name].Elapsed}");

        // close remaining agents
        foreach (Process p in processes)
        {
            try
            {
                if (!p.HasExited)
                    p.Kill(true);
            }
            catch
            {
            }
        }
    }

    private async Task<(string name, string msg)> ReadResult(
        StreamReader reader,
        string agentName)
    {
        while (true)
        {
            string? line = await reader.ReadLineAsync();

            if (line == null)
                continue;

            if (line.StartsWith("RESULT:"))
            {
                return (agentName, line);
            }
        }
    }

    private string GetAgentPath()
    {
        string dir = AppContext.BaseDirectory;

        string agentDir =
            dir.Replace(
                $"{Path.DirectorySeparatorChar}Master{Path.DirectorySeparatorChar}",
                $"{Path.DirectorySeparatorChar}Agent{Path.DirectorySeparatorChar}");

        string exe =
            OperatingSystem.IsWindows()
            ? "Agent.exe"
            : "Agent";

        string fullPath = Path.Combine(agentDir, exe);

        if (File.Exists(fullPath))
            return fullPath;

        return Path.Combine(dir, exe);
    }
}
