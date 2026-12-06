// Tests run in parallel; each test owns its data and the Reset happens once per run (ADR-0001).
[assembly: Parallelizable(ParallelScope.All)]
