namespace VerificationHub.Api;

public static class Program
{
    public static void Main(string[] args)
    {
        using var app = CreateApplication(args);
        app.Run();
    }

    public static WebApplication CreateApplication(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var app = builder.Build();

        app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

        return app;
    }
}
