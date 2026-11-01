using System.Reflection;
using Dapper;
using DbUp;
using Notes.Api;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not set");

// Lets Dapper map the created_at column to the CreatedAt property.
DefaultTypeMap.MatchNamesWithUnderscores = true;

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<NoteRepository>();

var app = builder.Build();

// Apply any SQL files in Migrations/ that haven't been run yet.
var migration = DeployChanges.To
    .PostgresqlDatabase(connectionString)
    .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly())
    .LogToConsole()
    .Build()
    .PerformUpgrade();

if (!migration.Successful)
{
    throw migration.Error;
}

var notes = app.MapGroup("/api/notes");

notes.MapGet("/", (NoteRepository repository) => repository.ListAsync());

notes.MapPost("/", async (CreateNote input, NoteRepository repository) =>
{
    var title = input.Title?.Trim();
    if (string.IsNullOrEmpty(title))
    {
        return Results.BadRequest(new { error = "Title is required" });
    }

    var note = await repository.AddAsync(title);
    return Results.Created($"/api/notes/{note.Id}", note);
});

notes.MapPost("/{id:int}/toggle", async (int id, NoteRepository repository) =>
    await repository.ToggleAsync(id) is { } note ? Results.Ok(note) : Results.NotFound());

notes.MapDelete("/{id:int}", async (int id, NoteRepository repository) =>
    await repository.DeleteAsync(id) ? Results.NoContent() : Results.NotFound());

app.Run();

internal sealed record CreateNote(string? Title);
