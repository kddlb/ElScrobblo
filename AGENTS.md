# Repository Guidelines

## Project Structure & Module Organization

ElScrobblo is a single .NET console application rooted at `ElScrobblo.csproj`.
`Program.cs` dispatches commands and wires cancellation. `Cli/` contains command
handlers such as `auth`, `logout`, `status`, and `track`. `Configuration/`
contains typed Last.fm settings. `Tracking/` reads Apple Music playback from
Windows media sessions. `Playback/` defines playback events and shared snapshot
models. `Scrobbling/` contains Last.fm API, session storage, retry cache, and
scrobble decision logic. Generated `bin/` and `obj/` outputs are ignored.

## Build, Test, and Development Commands

Use these commands from the repository root:

```powershell
dotnet restore
dotnet build
dotnet run -- track
dotnet run -- auth
dotnet run -- status
dotnet run -- logout
```

`dotnet restore` resolves NuGet packages. `dotnet build` compiles the Windows
target. `dotnet run -- track` starts the default Apple Music tracking dashboard.
`auth` opens Last.fm authorization and stores the session in Windows Credential
Locker. `status` checks configuration without printing secrets.

## Coding Style & Naming Conventions

Use C# nullable reference types and implicit usings as configured in the project.
Prefer four-space indentation, file-scoped namespaces, `PascalCase` for public
types and members, `camelCase` for locals and parameters, and `_camelCase` for
private fields. Keep command orchestration in `Cli/`, playback-domain models in
`Playback/`, and external Last.fm behavior in `Scrobbling/`.

## Testing Guidelines

There is no test project yet. For now, run `dotnet build` before committing and
manually exercise changed commands with `dotnet run -- <command>`. If tests are
added, place them in a sibling test project such as `ElScrobblo.Tests/`, use
method names that describe behavior, and keep Last.fm and Windows media session
dependencies behind fakes.

## Commit & Pull Request Guidelines

The current history uses a concise subject with a detailed body explaining the
functional areas changed. Follow that style: imperative subject, then bullets or
paragraphs covering user-visible behavior, configuration, and verification. Pull
requests should include a short summary, test/build results, linked issues when
relevant, and screenshots or terminal output for console UI changes.

## Security & Configuration Tips

Do not commit `appsettings.json`; it may contain Last.fm credentials and is
ignored. Use `appsettings.example.json` as the safe template, or provide
`LastFm__ApiKey` and `LastFm__SharedSecret` through environment variables.
