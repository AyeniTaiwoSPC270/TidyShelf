using System.IO.Pipes;

namespace Tidyshelf.App;

/// <summary>Lets a second start hand its command to the copy already running.</summary>
internal sealed class SingleInstance : IDisposable
{
    private static readonly string Name = "Tidyshelf-" + Environment.UserName;
    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _stop = new();

    public bool IsFirst { get; }

    public SingleInstance()
    {
        _mutex = new Mutex(true, Name, out var created);
        IsFirst = created;
    }

    public static void Send(string command)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", Name, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(2000);
            using var writer = new StreamWriter(pipe);
            writer.WriteLine(command);
        }
        catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException) { }
    }

    public async void Listen(Action<string> received)
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(Name, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(_stop.Token);
                using var reader = new StreamReader(pipe);
                if (await reader.ReadLineAsync(_stop.Token) is { } command) received(command);
            }
            catch (OperationCanceledException) { }
            catch (IOException) { await Task.Delay(500); }
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _mutex.Dispose();
    }
}
