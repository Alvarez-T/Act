# Building and testing YFex

- **Generator DLL locks:** the RoslynMcp server locks generator DLLs under `bin/`. Build and test with `--artifacts-path C:/Temp/<repo>-artifacts` (or in Release), and run `dotnet build-server shutdown` when a build reports locked files.
- **Solutions:** when a solution restore fails because of a missing sibling project, build the affected projects one by one.
- **Sibling references:** many repositories reference siblings through `Directory.Build.props` properties (`$(YFexRoot)`, `$(YFexCqrsRoot)`, `$(YFexPersistenceRoot)`…), not literal paths. A scan for references or paths must expand them, or it misses those edges.
- **Hung CLI builds:** Visual Studio's MSBuild nodes can hang a CLI build. Build with `-nodeReuse:false`.
- **Restore failure NU1301** (private feed returns 401):
  ```
  dotnet restore <proj> --source https://api.nuget.org/v3/index.json --source "$HOME/.nuget/packages"
  ```
  Then build with `--no-restore`.
- **Shell edits:** bash heredocs mangle backslashes, `\uXXXX` and CRLF. Write edit scripts with the file-writing tool and keep each file's line endings (several docs use CRLF).
- **Tests:**
  - Never block on async code under the xunit sync context.
  - A `StateObject` asserts its owner thread in DEBUG, so don't `await` between setters.
  - Loopback test servers listen on an explicit IP address. On Windows, `localhost` tries `::1` first, and a refused connection costs about 2 s.
  - Allocation tests need a long warm-up (tier-0 JIT allocates).
- **Generators:** generated containers must be `partial` all the way up.
  - A project declaring `[Sensitive]` must reference `YFex.Privacy.Generator` as an analyzer.
  - View models with validation rules need both the State and Validation generators.
- **AOT apps:** set `InvariantGlobalization=false` (`Money` needs pt-BR culture data; with `true`, `string.Normalize` also becomes a no-op).
- **Stale AOT smoke:** a failed publish can leave an old smoke exe that still "passes". Never pipe `dotnet publish` into `head`, which hides the errors. Check the exe timestamp.
- **Benchmarks:** BenchmarkDotNet in these repos needs `InProcessEmitToolchain`.
- **Database servers for tests run in Docker** (user, 2026-12-09): PostgreSQL, SQL Server, Oracle and any other server engine run as containers in the WSL distro's Docker, started through `linuxKit` (`linuxKit.bat exec -- bash <script>`), never installed on Windows (LocalDB only as an extra engine version). Images already pulled: `postgres:17`, `mcr.microsoft.com/mssql/server:2022-latest`, `gvenzl/oracle-free:23-slim`.
  - Each design or session starts its own named container on its own host port (`fl-p0-pg` on 55432 for filters), and leaves other sessions' containers alone.
  - Tests reach them through connection-string variables (YFex.Data: `YFEX_TEST_POSTGRES`, `YFEX_TEST_SQLSERVER`, `YFEX_TEST_ORACLE`) and skip when the variable is unset; the mirrored WSL network makes `127.0.0.1:<port>` reachable from Windows.
  - Stop the container when the work that needs it is done; report the engine version a test ran on.
- **Other platforms:** use the `linux-testing` and `android-testing` skills (`../linux-testing.md`, `../android-testing.md`).

## Parallel sessions and worktrees

- A session that runs beside others works in `C:\Dev\YFex\.claude\worktrees\<name>`: a junction to every sibling repository, plus `git worktree add -b Agent/<name>` of each repository it changes, so relative `..\YFex.*` references still resolve.
- Never put a `.claude` junction in that folder: the worktrees live under `.claude`, so it loops.
- A junctioned sibling shows other sessions' uncommitted edits. When that matters, use a detached `git worktree` of that sibling instead of the junction.
- Never `rm -rf` (or `Remove-Item -Recurse`) a folder that holds junctions: it deletes the sibling repositories' real files. Remove each junction with `cmd /c rmdir <junction>` and each worktree with `git worktree remove`.
- When merging the session branches, merge last the one that reorganizes files the others touch (the gallery shell in the 2026-11-27 UI review).
- A session can be started only on a user turn; on an automated turn, propose it instead.
