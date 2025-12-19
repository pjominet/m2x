namespace M2X.Core;

public sealed class AppLogger : IDisposable
{
    private readonly StreamWriter? _logWriter;
    private readonly TextWriter _originalConsoleOut;
    private readonly TextWriter _originalConsoleError;

    private string? LogFilePath { get; }

    public AppLogger(string appName, IDictionary<string, string?> parameters)
    {
        _originalConsoleOut = Console.Out;
        _originalConsoleError = Console.Error;

        try
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            var logFileName = $"{appName}_{timestamp}.log";
            // Use the actual exe location, not the temp extraction folder
            var exePath = Environment.ProcessPath;
            var exeDir = exePath is not null ? Path.GetDirectoryName(exePath) : AppContext.BaseDirectory;
            var logsDir = Path.Combine(exeDir ?? AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(logsDir);
            LogFilePath = Path.Combine(logsDir, logFileName);

            _logWriter = new StreamWriter(LogFilePath, append: false) { AutoFlush = true };

            // Redirect console output to both console and log file
            Console.SetOut(new DualWriter(_originalConsoleOut, _logWriter));
            Console.SetError(new DualWriter(_originalConsoleError, _logWriter));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Warning: Could not create log file: {ex.Message}");
            Console.Error.WriteLine("Continuing without file logging...");
            _logWriter = null;
        }

        WriteHeader(appName, parameters);
    }

    private static void WriteHeader(string appName, IDictionary<string, string?> parameters)
    {
        Console.WriteLine(new string('=', 60));
        Console.WriteLine($"{appName} - {DateTime.Now:s}");
        Console.WriteLine(new string('=', 60));
        Console.WriteLine("Parameters:");

        foreach (var (key, value) in parameters)
            Console.WriteLine($"  {key}: {value ?? "(not set)"}");

        Console.WriteLine(new string('-', 60));
        Console.WriteLine();
    }

    public void Dispose()
    {
        Console.SetOut(_originalConsoleOut);
        Console.SetError(_originalConsoleError);
        _logWriter?.Dispose();
    }

    private sealed class DualWriter(TextWriter console, TextWriter log) : TextWriter
    {
        public override System.Text.Encoding Encoding => console.Encoding;

        public override void Write(char value)
        {
            console.Write(value);
            log.Write(value);
        }

        public override void Write(string? value)
        {
            console.Write(value);
            log.Write(value);
        }

        public override void WriteLine(string? value)
        {
            console.WriteLine(value);
            log.WriteLine(value);
        }

        public override void WriteLine()
        {
            console.WriteLine();
            log.WriteLine();
        }
    }
}
