using System.ComponentModel;
using System.Diagnostics;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;

namespace VerificationHub.Host.Ocr;

public sealed class TesseractImageTextRecognizer : IImageTextRecognizer
{
    private static readonly SemaphoreSlim Slots = new(2);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    public async Task<string> RecognizeAsync(Stream image, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(Timeout);
        var token = deadline.Token;
        var acquired = false;
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "tesseract",
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };
        foreach (var argument in new[] { "stdin", "stdout", "-l", "rus+eng", "--psm", "6" })
            process.StartInfo.ArgumentList.Add(argument);

        var started = false;
        try
        {
            await Slots.WaitAsync(token);
            acquired = true;
            started = process.Start();
            if (!started) throw new InvalidOperationException("OCR could not start.");

            var output = process.StandardOutput.ReadToEndAsync(token);
            var errors = process.StandardError.BaseStream.CopyToAsync(Stream.Null, token);
            var input = SendImageAsync(image, process, token);
            await Task.WhenAll(input, output, errors, process.WaitForExitAsync(token));
            if (process.ExitCode != 0)
                throw new InvalidOperationException("OCR failed.");
            return (await output).Trim();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException("OCR timed out.");
        }
        catch (Exception exception) when (exception is Win32Exception or IOException)
        {
            throw new InvalidOperationException("OCR failed.");
        }
        finally
        {
            if (started && !process.HasExited)
            {
                try { process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
            }
            if (acquired) Slots.Release();
        }
    }

    private static async Task SendImageAsync(Stream image, Process process, CancellationToken token)
    {
        try
        {
            await image.CopyToAsync(process.StandardInput.BaseStream, token);
        }
        finally
        {
            process.StandardInput.Close();
        }
    }
}
