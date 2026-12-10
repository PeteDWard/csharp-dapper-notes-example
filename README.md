# C# Dapper Notes Example

An ASP.NET Core API with a React UI, running entirely in Docker. Neither .NET nor Node needs to be installed on the host.

## About this project

This is one of three versions of the same notes app, built to compare stacks side by side. Each has the same features (notes with a TipTap rich-text editor that autosaves) and the same React UI layout, with a different back end:

- [TanStack Start + Drizzle](https://github.com/PeteDWard/tanstack-notes-example): TypeScript end to end, with server functions instead of a separate API
- **ASP.NET Core 10 + Dapper** (this repo): a C# minimal API, with plain SQL migrations applied by DbUp
- [Plain PHP 8.5 + PDO](https://github.com/PeteDWard/php-notes-example): no framework, with its own router and migration script

All three run entirely in Docker on Postgres 18.

## Start

```bash
cp .env.example .env
docker compose up
```

Open <http://localhost:7030>. Startup restores packages, applies migrations and runs both dev servers with hot reload. The first start takes a little longer while images and packages download.

| Service | Runs | Host port |
| --- | --- | --- |
| `web` | React on the Vite dev server | 7030 |
| `api` | ASP.NET Core under `dotnet watch` | 7031 |
| `db` | Postgres 18 | 5433 |

Vite's log says `localhost:5173`, but that's the port inside the container. Use 7030 from the host.

## Everyday commands

Run these from this folder.

| Task | Command |
| --- | --- |
| Stop | `docker compose down` |
| Stop and delete the database | `docker compose down -v` |
| Add a NuGet package | `docker compose exec api dotnet add package <package>` |
| Add an npm package | `docker compose exec web npm install <package>` |
| Type check the UI | `docker compose exec web npm run typecheck` |
| Follow the API logs | `docker compose logs -f api` |
| Call the API directly | `curl http://localhost:7031/api/notes` |
| Open a `psql` shell | `docker compose exec db sh -c 'psql -U "$POSTGRES_USER" "$POSTGRES_DB"'` |

Desktop database tools can connect to `localhost:5433` with the credentials in `.env`.

## How a request flows

| File | Role |
| --- | --- |
| `web/src/notes/view.tsx` | The page's markup |
| `web/src/notes/viewstate.ts` | A hook holding the notes, form state and actions |
| `web/src/notes/editor.tsx` | The TipTap rich-text editor for each note's body, which autosaves |
| `web/src/notes/endpoints/` | One `fetch` call per API operation |
| `web/src/notes/models/note.ts` | The `Note` type, matching the API's JSON |
| `web/src/shared/http.ts` | The `fetch` wrapper every feature uses |
| `web/vite.config.ts` | Forwards `/api` requests from the Vite server to ASP.NET Core |
| `api/Program.cs` | Startup, migrations and the HTTP endpoints |
| `api/NoteRepository.cs` | The SQL, which Dapper runs and maps onto `Note` records |
| `api/JsonElementHandler.cs` | Lets Dapper read and write the `jsonb` body column as `JsonElement` |
| `api/Migrations/` | Plain SQL migrations, applied by DbUp |

Each UI feature gets its own folder under `web/src/`, laid out like `notes/`.

## Changing the database

1. Add a new file to `api/Migrations/`, such as `0002_add_due_date.sql`. Files run in name order.
2. Update the SQL and the `Note` record in `api/NoteRepository.cs` to match, and the `Note` type in `web/src/notes/models/note.ts`. Nothing checks that the two match.
3. Restart the API with `docker compose restart api`. DbUp applies new files on startup and records them in the `schemaversions` table.

Don't edit a migration that has already run, because DbUp won't run it again.
