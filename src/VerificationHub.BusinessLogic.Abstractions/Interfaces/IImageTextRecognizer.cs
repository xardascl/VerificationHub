namespace VerificationHub.BusinessLogic.Abstractions.Interfaces;

public interface IImageTextRecognizer
{
    Task<string> RecognizeAsync(Stream image, CancellationToken cancellationToken);
}
