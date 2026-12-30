using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Liber.Application.Files;
using Microsoft.Extensions.Logging;

namespace Liber.Infrastructure.Files;

/// <summary>
/// Opens every PDF in a process of its own. A small hostile file can use up the stack or the memory of whoever parses it,
/// no exception handler stops that, and here only the helper process ends instead of the whole site.
/// </summary>
public sealed class IsolatedPdfInspector(string programPath, ILogger<IsolatedPdfInspector> logger) : IPdfInspector
{
    public const string Command = "--inspect-pdf";

    private const string MemoryLimitBytesInHex = "20000000";
    private const int MaxParallel = 2;
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(20);
    private static readonly PdfInspection Damaged = new(0, PdfProblem.Damaged);

    private readonly SemaphoreSlim _slots = new(MaxParallel);

    public async Task<PdfInspection> InspectAsync(Stream pdf, CancellationToken ct)
    {
        await _slots.WaitAsync(ct);
        try
        {
            return await RunAsync(pdf, ct);
        }
        finally
        {
            _slots.Release();
        }
    }

    /// <summary>The other side: reads a PDF from the input and writes what it found to the output.</summary>
    public static async Task AnswerAsync(IPdfInspector inspector)
    {
        using var pdf = new MemoryStream();
        await using (var input = Console.OpenStandardInput()) await input.CopyToAsync(pdf);
        pdf.Position = 0;
        var inspection = await inspector.InspectAsync(pdf, CancellationToken.None);
        Console.WriteLine(JsonSerializer.Serialize(inspection));
    }

    private async Task<PdfInspection> RunAsync(Stream pdf, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeLimit);
        using var process = Process.Start(CreateStartInfo())!;
        try
        {
            var answer = process.StandardOutput.ReadToEndAsync(limit.Token);
            // Nobody needs the error text, but a full pipe would stop the helper.
            var errors = process.StandardError.ReadToEndAsync(limit.Token);
            await SendAsync(pdf, process, limit.Token);
            await process.WaitForExitAsync(limit.Token);
            await errors;

            if (process.ExitCode == 0) return JsonSerializer.Deserialize<PdfInspection>(await answer) ?? Damaged;
            logger.LogWarning("Refused a PDF that ended its check with exit code {ExitCode}", process.ExitCode);
            return Damaged;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Refused a PDF whose check took longer than {Limit}", TimeLimit);
            return Damaged;
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
    }

    private static async Task SendAsync(Stream pdf, Process process, CancellationToken ct)
    {
        try
        {
            await pdf.CopyToAsync(process.StandardInput.BaseStream, ct);
            process.StandardInput.Close();
        }
        catch (IOException) when (!ct.IsCancellationRequested)
        {
            // The helper ended before it read everything, and its exit code says the rest.
        }
    }

    private ProcessStartInfo CreateStartInfo() => new(DotnetPath, [programPath, Command])
    {
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        CreateNoWindow = true,
        Environment = { ["DOTNET_GCHeapHardLimit"] = MemoryLimitBytesInHex }
    };

    /// <summary>The runtime lives in dotnet/shared/NAME/VERSION. Under IIS the current process is not dotnet itself.</summary>
    private static string DotnetPath => Path.GetFullPath(Path.Combine(
        RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"));
}
