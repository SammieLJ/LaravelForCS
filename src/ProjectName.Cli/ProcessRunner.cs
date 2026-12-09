using System.Diagnostics;

namespace ProjectName.Cli;

/// <summary>Runs an external program.</summary>
internal interface IProcessRunner
{
    /// <summary>Runs <paramref name="fileName"/> and copies its output to the writers.</summary>
    /// <returns>The exit code, or <see langword="null"/> when the program could not be started.</returns>
    int? Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TextWriter output, TextWriter error);
}

/// <summary>Runs programs as child processes.</summary>
internal sealed class ProcessRunner : IProcessRunner
{
    public int? Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TextWriter output, TextWriter error)
    {
        var start = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["DOTNET_NOLOGO"] = "1";

        using var process = new Process { StartInfo = start };

        // The writers are not thread-safe and both streams arrive on other threads.
        var gate = new object();
        process.OutputDataReceived += (_, e) => Write(gate, output, e.Data);
        process.ErrorDataReceived += (_, e) => Write(gate, error, e.Data);

        try
        {
            process.Start();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        return process.ExitCode;
    }

    private static void Write(object gate, TextWriter writer, string? line)
    {
        if (line is null)
        {
            return;
        }

        lock (gate)
        {
            writer.WriteLine(line);
        }
    }
}
