# Test runs take turns on the Playground

`dotnet test` on the solution runs the API and UI test projects at the same time, in separate processes, and each project has its own one-time setup that performs a Reset. A Reset during the other project's run wipes its data: a login in flight gets a 401, and a Throwaway user disappears. So each test project's run first takes the Playground with a lock file shared by every process on the machine (one per base URL), and keeps it until the run ends. A run started alongside waits for it, then performs its own Reset. "Once per run" in ADR-0001 therefore means once per test project's run, and runs never overlap.

## Considered Options

- **Run the projects one after the other with `dotnet test -m:1`**: works, but only when someone remembers the flag; `dotnet test` ignores `Directory.Build.rsp`, and `BuildInParallel=false` in `Directory.Solution.props` does not stop the projects running in parallel.
- **Reset only in the API project, a health check only in the UI project**: running the UI tests alone would then start without a Reset.

## Consequences

- The two projects no longer run in parallel with each other; tests inside each project still do.
- Two terminals running tests against the same Playground also take turns instead of breaking each other.
- If a run waits more than 30 minutes, it fails and names the lock file.
