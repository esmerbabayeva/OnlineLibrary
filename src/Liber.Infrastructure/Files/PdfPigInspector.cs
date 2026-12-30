using Liber.Application.Files;
using Microsoft.Extensions.Logging;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Exceptions;

namespace Liber.Infrastructure.Files;

public sealed class PdfPigInspector(ILogger<PdfPigInspector> logger) : IPdfInspector
{
    public Task<PdfInspection> InspectAsync(Stream pdf, CancellationToken ct) => Task.FromResult(Inspect(pdf));

    private PdfInspection Inspect(Stream pdf)
    {
        try
        {
            using var document = PdfDocument.Open(pdf);
            return document.NumberOfPages > 0
                ? new PdfInspection(document.NumberOfPages)
                : new PdfInspection(0, PdfProblem.Damaged);
        }
        catch (PdfDocumentEncryptedException)
        {
            return new PdfInspection(0, PdfProblem.Encrypted);
        }
        // The parser meets arbitrary bytes and reports broken ones with many exception types.
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            logger.LogInformation("Refused a PDF that could not be opened: {Reason}", exception.Message);
            return new PdfInspection(0, PdfProblem.Damaged);
        }
    }
}
