using Dapper;
using Npgsql;

namespace Notes.Api;

public sealed record Note(int Id, string Title, bool Done, DateTime CreatedAt);

// All the SQL lives here. Dapper runs it and maps each row onto a Note.
public sealed class NoteRepository(NpgsqlDataSource dataSource)
{
    private const string Columns = "id, title, done, created_at";

    public async Task<IEnumerable<Note>> ListAsync()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QueryAsync<Note>(
            $"SELECT {Columns} FROM notes ORDER BY created_at DESC, id DESC");
    }

    public async Task<Note> AddAsync(string title)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QuerySingleAsync<Note>(
            $"INSERT INTO notes (title) VALUES (@title) RETURNING {Columns}",
            new { title });
    }

    public async Task<Note?> ToggleAsync(int id)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QuerySingleOrDefaultAsync<Note>(
            $"UPDATE notes SET done = NOT done WHERE id = @id RETURNING {Columns}",
            new { id });
    }

    public async Task<bool> DeleteAsync(int id)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteAsync("DELETE FROM notes WHERE id = @id", new { id }) > 0;
    }
}
