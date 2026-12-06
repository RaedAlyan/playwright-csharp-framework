# Playwright C# Framework

UI and API tests in C# with Playwright and NUnit, run against the [UI & API Testing Playground](https://github.com/RaedAlyan/ui-api-testing-playground).

## Running the tests

1. Start the Playground with `./run.sh` in its repo (it serves `http://localhost:5080`).
2. Install the browsers once: `dotnet build`, then `pwsh tests/Tests.Ui/bin/Debug/net10.0/playwright.ps1 install`.
3. Run everything with `dotnet test`, or one project with `dotnet test tests/Tests.Api` or `dotnet test tests/Tests.Ui`.

Settings live in `src/Framework/appsettings.json`. Any of them can be overridden by an environment variable, for example `PLAYGROUND__BROWSER=firefox` or `PLAYGROUND__HEADLESS=false`.

## Reports and evidence

Build the Allure report for both test projects and open it (needs the Allure CLI, `brew install allure`):

```sh
scripts/allure-report.sh open
```

A failed UI test keeps a screenshot, a video and a Playwright trace, attached to the test in Allure and saved in `tests/Tests.Ui/bin/Debug/net10.0/playwright-evidence/<test>/`. Open a trace with:

```sh
pwsh tests/Tests.Ui/bin/Debug/net10.0/playwright.ps1 show-trace <path to trace.zip>
```
