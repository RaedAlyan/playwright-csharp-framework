// Tests run in parallel; each test owns its data and the Reset happens once per run (ADR-0001).
// One fixture instance per test, so parallel tests in a class never share a page.
[assembly: Parallelizable(ParallelScope.All)]
[assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
