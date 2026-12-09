using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Forja.Api.Infrastructure;

public static class DatabaseHealth
{
    public static async Task<IResult> Check(DbContext db, string? resource = null)
    {
        bool connected = await db.Database.CanConnectAsync();
        return Results.Json(new
        {
            status = connected ? "ready" : "unavailable",
            database = connected,
            provider = "SQL Server",
            databaseName = db.Database.GetDbConnection().Database,
            authentication = "X-Api-Key",
            resource
        }, statusCode: connected ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
    }

    public static bool IsReady(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("status", out var status)
                && status.ValueKind == JsonValueKind.String && status.GetString() == "ready"
                && root.TryGetProperty("database", out var database) && database.ValueKind == JsonValueKind.True;
        }
        catch (JsonException) { return false; }
    }
}
