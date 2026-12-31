namespace VerificationHub.BusinessLogic.Abstractions.Models;

public sealed class PassportValidationException(Dictionary<string, string[]> errors) : Exception
{
    public Dictionary<string, string[]> Errors { get; } = errors;
}

public sealed class PassportConflictException : Exception;
public sealed class PassportRecognitionException : Exception;
