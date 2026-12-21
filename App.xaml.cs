using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows;
using HyperDL.Core;
using HyperDL.Localization;
using HyperDL.Platform;

namespace HyperDL;

public partial class App : Application
{
    private const string MutexName = "HyperDL.SingleInstance.v2";
    private const string PipeName = "HyperDL.Ipc.v2";
    private const string ActivateMessage = "__hyperdl_activate__";

    private Mutex? _mutex;
    private bool _ownsMutex;
    private CancellationTokenSource? _ipcCancellation;
    private Task? _pipeServerTask;
    private MainWindow? _window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RegisterGlobalExceptionHandlers();

        // Native-messaging host mode: Chrome launched HyperDL.exe over stdio.
        // Chrome passes the extension origin and a parent-window handle as
        // arguments (it cannot pass "--native-host" through the manifest), so
        // accept those as well or every native-messaging request would start a
        // normal GUI instance and time out from Chrome's point of view.
        if (e.Args.Any(arg =>
                arg.Equals("--native-host", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("chrome-extension://", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("--parent-window=", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                NativeHost.RunAsync(
                    Console.OpenStandardInput(),
                    Console.OpenStandardOutput(),
                    DispatchNativeMessageAsync).GetAwaiter().GetResult();
            }
            catch
            {
                // Chrome closed the pipe; the host exits quietly.
            }

            Shutdown();
            return;
        }

        var settings = LoadSettings(out var settingsError);
        LocalizationManager.Instance.Apply(settings.Language);
        ApplyTheme(settings.DarkMode);

        var payload = string.Join(' ', e.Args);

        // CLI command mode (--list, --pause-all, …): talk to the running
        // instance over the named pipe and print the JSON response.
        // ParseCliCommand returns an empty command (never null) for a plain
        // GUI launch, so gate on the command text instead of null.
        var cli = ParseCliCommand(e.Args);
        if (cli.Command.Length > 0)
        {
            ConsoleOutput.Attach();
            var response = TrySendIpcCommand(cli);
            if (response is { } text)
            {
                ConsoleOutput.WriteLine(text);
                ConsoleOutput.Detach();
                Shutdown();
                return;
            }

            // No running instance: importing URLs falls back to a normal
            // cold-start activation; pure control commands report offline.
            if (cli.Command == "add" && cli.Urls.Count > 0)
            {
                payload = string.Join(' ', cli.Urls);
            }
            else
            {
                ConsoleOutput.WriteLine(IpcProtocol.BuildResponse(
                    new IpcResponse(false, "HyperDL is not running.", null, null)));
                ConsoleOutput.Detach();
                Shutdown();
                return;
            }
        }

        // Preserve argv boundaries for real command lines; the joined payload
        // is only used for the single-instance pipe (see RunPipeServerAsync).
        var parsed = cli.Command == "add" && cli.Urls.Count > 0
            ? ActivationParser.Parse(cli.Urls)
            : ActivationParser.Parse(e.Args);

        var createdNew = false;
        _mutex = new Mutex(initiallyOwned: true, MutexName, out createdNew);
        _ownsMutex = createdNew;
        if (!createdNew)
        {
            // Wait for the pipe write before shutting down; a fire-and-forget
            // task can be killed by Shutdown() and silently drop the URL.
            ForwardToRunningInstanceAsync(
                string.IsNullOrWhiteSpace(payload) ? ActivateMessage : payload)
                .GetAwaiter().GetResult();
            Shutdown();
            return;
        }

        _ipcCancellation = new CancellationTokenSource();
        _pipeServerTask = RunPipeServerAsync(_ipcCancellation.Token);

        try
        {
            _window = new MainWindow(
                settings,
                parsed,
                settingsError);
            MainWindow = _window;
            _window.Show();
            if (!string.IsNullOrWhiteSpace(parsed.InvalidText))
            {
                MessageBox.Show(
                    _window,
                    LocalizationManager.GetString("InvalidUrlMessage"),
                    LocalizationManager.GetString("InvalidUrlTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                string.Format(
                    LocalizationManager.GetString("DatabaseErrorFormat"),
                    exception.Message),
                LocalizationManager.GetString("AppTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
        }
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            DiagnosticsLog.Error("Unhandled UI exception", args.Exception);
            try
            {
                MessageBox.Show(
                    string.Format(
                        LocalizationManager.GetString("UnexpectedErrorFormat"),
                        args.Exception.Message),
                    LocalizationManager.GetString("UnexpectedErrorTitle"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
                // The application is already in a degraded state.
            }

            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                DiagnosticsLog.Error("Unhandled application exception", exception);
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            DiagnosticsLog.Error("Unobserved task exception", args.Exception);
            args.SetObserved();
        };
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _ipcCancellation?.Cancel();
        // Let the pipe loop observe cancellation before disposing its token
        // source; otherwise WaitForConnectionAsync may throw ObjectDisposed.
        try
        {
            _pipeServerTask?.Wait(TimeSpan.FromSeconds(2));
        }
        catch
        {
            // Best effort during shutdown.
        }

        _ipcCancellation?.Dispose();
        if (_ownsMutex)
        {
            try
            {
                _mutex?.ReleaseMutex();
            }
            catch
            {
                // The mutex may already have been released during an abnormal exit.
            }
        }

        _mutex?.Dispose();
        base.OnExit(e);
    }

    private sealed record CliCommand(string Command, IReadOnlyList<string> Urls);

    private static CliCommand ParseCliCommand(string[] args)
    {
        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index].Trim();
            switch (arg.ToLowerInvariant())
            {
                case "--list":
                    return new CliCommand("list", []);
                case "--pause-all":
                    return new CliCommand("pause-all", []);
                case "--resume-all":
                    return new CliCommand("resume-all", []);
                case "--clear-completed":
                    return new CliCommand("clear-completed", []);
                case "--import" when index + 1 < args.Length:
                {
                    var urls = new List<string>();
                    try
                    {
                        foreach (var line in File.ReadAllLines(args[index + 1]))
                        {
                            var token = line.Trim().Trim('"', '\'', '<', '>');
                            if (Uri.TryCreate(token, UriKind.Absolute, out var uri) &&
                                DownloadUrlValidator.IsSupported(uri))
                            {
                                urls.Add(token);
                            }
                        }
                    }
                    catch
                    {
                        // A missing file yields an empty import.
                    }

                    // The IPC handler understands "add"; using a different
                    // command name made --import fail whenever an instance was
                    // already running.
                    return new CliCommand("add", urls);
                }
            }
        }

        return new CliCommand("", []);
    }

    /// <summary>
    /// Sends a CLI request to the running instance. Returns null when no
    /// instance is listening (cold start should take over instead).
    /// </summary>
    private static string? TrySendIpcCommand(CliCommand command)
    {
        try
        {
            using var client = new NamedPipeClientStream(
                ".",
                PipeName,
                PipeDirection.InOut,
                PipeOptions.Asynchronous);
            client.Connect(1000);
            var request = IpcProtocol.BuildRequest(command.Command, command.Urls);
            var bytes = Encoding.UTF8.GetBytes(request + "\n");
            client.Write(bytes, 0, bytes.Length);
            client.Flush();
            using var reader = new StreamReader(client, Encoding.UTF8);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            return reader.ReadLineAsync(timeout.Token).AsTask().GetAwaiter().GetResult();
        }
        catch
        {
            return null;
        }
    }

    private async Task RunPipeServerAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    PipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    using var reader = new StreamReader(server, Encoding.UTF8);
                    await using var writer = new StreamWriter(
                        server,
                        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
                    {
                        AutoFlush = true
                    };

                    var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                    if (line is null)
                    {
                        continue;
                    }

                    if (line.Length > 1_048_576)
                    {
                        await writer.WriteLineAsync(IpcProtocol.BuildResponse(
                            new IpcResponse(false, "Request is too large.", null, null)))
                            .ConfigureAwait(false);
                        continue;
                    }

                    var response = await Dispatcher.InvokeAsync<Task<string>>(async () =>
                    {
                        if (_window is null)
                        {
                            return IpcProtocol.BuildResponse(
                                new IpcResponse(false, "HyperDL is closing.", null, null));
                        }

                        var trimmed = line.Trim();
                        if (!IpcProtocol.LooksLikeRequest(trimmed))
                        {
                            // Legacy client: a raw activation payload.
                            var parsed = ActivationParser.Parse(trimmed);
                            if (parsed.Uris.Count > 0)
                            {
                                await _window.HandleActivationAsync(parsed);
                            }
                            else
                            {
                                _window.BringToFront();
                            }

                            return IpcProtocol.BuildResponse(
                                new IpcResponse(true, null, null, null));
                        }

                        var request = IpcProtocol.ParseRequest(trimmed);
                        if (request is null)
                        {
                            return IpcProtocol.BuildResponse(
                                new IpcResponse(false, "Invalid request.", null, null));
                        }

                        return IpcProtocol.BuildResponse(_window.ExecuteIpcCommand(request));
                    }).Task.Unwrap();

                    await writer.WriteLineAsync(response).ConfigureAwait(false);
                }
                finally
                {
                    await server.DisposeAsync().ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch
            {
                try
                {
                    await Task.Delay(250, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    private static async Task<bool> ForwardToRunningInstanceAsync(string payload)
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            try
            {
                await using var client = new NamedPipeClientStream(
                    ".",
                    PipeName,
                    PipeDirection.Out,
                    PipeOptions.Asynchronous);
                await client.ConnectAsync(200).ConfigureAwait(false);
                await using var writer = new StreamWriter(
                    client,
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
                {
                    AutoFlush = true
                };
                await writer.WriteLineAsync(payload).ConfigureAwait(false);
                return true;
            }
            catch
            {
                await Task.Delay(150).ConfigureAwait(false);
            }
        }

        return false;
    }

    private static async Task<string?> DispatchNativeMessageAsync(string requestJson)
    {
        try
        {
            using var document = JsonDocument.Parse(requestJson);
            var type = document.RootElement.TryGetProperty("type", out var typeElement)
                ? typeElement.GetString()
                : null;
            if (type == "ping")
            {
                var version = Assembly.GetEntryAssembly()
                    ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                    ?.InformationalVersion;
                return JsonSerializer.Serialize(new { ok = true, version });
            }

            if (type == "add" &&
                document.RootElement.TryGetProperty("url", out var urlElement) &&
                urlElement.GetString() is { Length: > 0 and <= 8192 } url &&
                Uri.TryCreate(url, UriKind.Absolute, out var parsedUri) &&
                DownloadUrlValidator.IsSupported(parsedUri))
            {
                var query = new List<string>
                {
                    $"url={Uri.EscapeDataString(url)}"
                };

                if (document.RootElement.TryGetProperty("connections", out var connectionsElement) &&
                    connectionsElement.TryGetInt32(out var parsedConnections) &&
                    parsedConnections is 0 or 1 or 2 or 4 or 8 or 16 or 32 or 64)
                {
                    query.Add($"connections={parsedConnections}");
                }

                if (document.RootElement.TryGetProperty("confirm", out var confirmElement) &&
                    confirmElement.TryGetInt32(out var parsedConfirm) &&
                    parsedConfirm is 0 or 1)
                {
                    query.Add($"confirm={parsedConfirm}");
                }

                var payload = "hyperdl://add?" + string.Join('&', query);
                var forwarded = await ForwardToRunningInstanceAsync(payload).ConfigureAwait(false);
                return forwarded
                    ? JsonSerializer.Serialize(new { ok = true })
                    : JsonSerializer.Serialize(new { ok = false, error = "HyperDL is not running" });
            }

            return JsonSerializer.Serialize(new { ok = false, error = "unknown type" });
        }
        catch (Exception exception)
        {
            return JsonSerializer.Serialize(new { ok = false, error = exception.Message });
        }
    }

    public static void ApplyTheme(bool dark)
    {
        try
        {
            var source = new Uri(
                $"Themes/{(dark ? "Dark" : "Light")}.xaml",
                UriKind.Relative);
            var dictionary = new ResourceDictionary { Source = source };
            Application.Current.Resources.MergedDictionaries.Clear();
            Application.Current.Resources.MergedDictionaries.Add(dictionary);
        }
        catch (Exception exception)
        {
            DiagnosticsLog.Error("Theme could not be loaded", exception);
        }
    }

    private static HyperDLSettings LoadSettings(out string? error)
    {
        try
        {
            error = null;
            return UserSettingsStore.Load();
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return new HyperDLSettings();
        }
    }
}
