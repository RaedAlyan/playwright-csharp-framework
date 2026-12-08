# Playwright C# Framework

[![Tests](https://github.com/RaedAlyan/playwright-csharp-framework/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/RaedAlyan/playwright-csharp-framework/actions/workflows/tests.yml)

UI and API tests in C# with Playwright and NUnit, run against the [UI & API Testing Playground](https://github.com/RaedAlyan/ui-api-testing-playground), a practice system kept under our own control: an online shop (the Test Shop) plus practice pages.

- **API tests** call the Playground through a typed `HttpClient` client and need no browser.
- **UI tests** use Playwright with the Page Object Model. They skip the login form by logging in through the API.
- **Tests run in parallel.** The Playground is Reset once per test project's run, and every test that changes data creates its own Throwaway user ([ADR-0001](docs/adr/0001-parallel-tests-with-one-reset-per-run.md)). The API and UI projects take turns on the Playground instead of running at the same time ([ADR-0002](docs/adr/0002-test-runs-take-turns-on-the-playground.md)).
- **A failed UI test keeps a Playwright trace, a screenshot and a video**, attached to the test in the Allure report.
- **CI** runs everything on every pull request and every push to `main`, with the UI tests in Chromium, Firefox and WebKit. It can also be started by hand ([When CI fails](#when-ci-fails)).
- **The [Allure report](https://raedalyan.github.io/playwright-csharp-framework/) of the latest run on `main`** is published to GitHub Pages, pass or fail: every browser in one report, with the trend of past runs and a link to the CI run that built it.

The terms used here and in the code (Playground, Test Shop, Seeded account, Throwaway user, Reset) are defined in [GLOSSARY.md](GLOSSARY.md).

## Project layout

```text
src/Framework/              shared library used by both test projects
  Api/                      typed Playground API client and its request/response records
  Configuration/            PlaygroundSettings, read from appsettings.json and environment variables
  Run/                      run setup: health check, the one Reset, the lock that makes runs take turns
  TestData/                 Seeded accounts, seeded catalog, Throwaway user builder (Bogus)
  appsettings.json          base URL, browser, headless mode, timeouts
tests/Tests.Api/            NUnit API tests, one folder per feature (Auth, Products, Cart)
tests/Tests.Ui/             NUnit + Playwright UI tests, one folder per feature (Login, Products, Checkout, ...)
  Pages/                    page objects and components (header, pager, checkout steps)
  Support/                  UiTest base class (login, evidence) and the saved login states
scripts/                    Allure report and CI retry scripts
docs/adr/                   architecture decision records
.github/workflows/          the CI workflow
```

## Running the tests

### 1. Install the tools

- [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Node.js 20+](https://nodejs.org) (the Playground needs both)
- [PowerShell](https://learn.microsoft.com/powershell/scripting/install/installing-powershell) (`brew install powershell`), to install the Playwright browsers
- The [Allure CLI](https://allurereport.org/docs/install/) (`brew install allure`) and Python 3, only for the report

### 2. Start the Playground

The Playground repository is private, so cloning it needs access to it. Clone it **outside this repository's folder** (inside it, the Playground's build would pick up this repo's `Directory.Build.props`), then start it:

```sh
git clone https://github.com/RaedAlyan/ui-api-testing-playground.git
cd ui-api-testing-playground
./run.sh
```

It serves `http://localhost:5080` in Development mode, which the tests need for the Reset endpoint. Leave it running. If it is not answering, the test run fails at once with a message saying to start it.

### 3. Build and install the browsers (once)

In this repository:

```sh
dotnet build
pwsh tests/Tests.Ui/bin/Debug/net10.0/playwright.ps1 install
```

### 4. Run the tests

```sh
dotnet test                    # all tests (API and UI)
dotnet test tests/Tests.Api    # API tests only
dotnet test tests/Tests.Ui     # UI tests only
```

Run one feature or one test with a filter, for example `dotnet test tests/Tests.Ui --filter "FullyQualifiedName~Checkout"`.

Local runs never retry a failed test, so a flaky test shows up at once. CI retries the failing test classes once.

## Settings and browsers

Settings live in [`src/Framework/appsettings.json`](src/Framework/appsettings.json). Any of them can be overridden by an environment variable named `PLAYGROUND__<SETTING>`:

| Setting | Default | Example override |
|---|---|---|
| `BaseUrl` | `http://localhost:5080` | `PLAYGROUND__BASEURL=http://localhost:5081` |
| `Browser` | `chromium` | `PLAYGROUND__BROWSER=firefox` (or `webkit`) |
| `Headless` | `true` | `PLAYGROUND__HEADLESS=false` to watch the browser |
| `RequestTimeoutSeconds` | `30` | `PLAYGROUND__REQUESTTIMEOUTSECONDS=60` |
| `HealthCheckTimeoutSeconds` | `5` | `PLAYGROUND__HEALTHCHECKTIMEOUTSECONDS=10` |

For example, run the UI tests in a visible Firefox window:

```sh
PLAYGROUND__BROWSER=firefox PLAYGROUND__HEADLESS=false dotnet test tests/Tests.Ui
```

## Reports and evidence

After a run, build the Allure report for both test projects and open it:

```sh
scripts/allure-report.sh open
```

Tests are grouped by feature, and each UI test shows its browser as a parameter. A test that failed and then passed on the CI retry is marked as flaky.

CI builds one report from every browser's results. Runs on `main` publish it to [GitHub Pages](https://raedalyan.github.io/playwright-csharp-framework/); pull requests upload it as the `allure-report` artifact.

A failed UI test keeps a screenshot, a video and a Playwright trace, attached to the test in Allure and saved in `tests/Tests.Ui/bin/Debug/net10.0/playwright-evidence/<test>/`. Open a trace with:

```sh
pwsh tests/Tests.Ui/bin/Debug/net10.0/playwright.ps1 show-trace <path to trace.zip>
```

### When CI fails

Every browser job uploads its results as artifacts of the workflow run, named after the job's browser (`chromium`, `firefox` or `webkit`):

| Artifact | What it holds |
|---|---|
| `test-results-<browser>` | the `.trx` test results: `attempt-1.trx`, plus `attempt-2.trx` when failing tests were retried |
| `playwright-evidence-<browser>` | the screenshot, video and trace of each failed UI test |
| `allure-results-<browser>` | the raw Allure results, which the report job combines into one report |
| `playground-log-<browser>` | the Playground's own log, uploaded only when the job failed |

The report job then builds one Allure report from all three: published to [GitHub Pages](https://raedalyan.github.io/playwright-csharp-framework/) for runs on `main`, uploaded as the `allure-report` artifact for pull requests.

The evidence usually shows the cause fastest. Download it with the run id from `gh run list`:

```sh
gh run download <run id> -n playwright-evidence-firefox -D /tmp/ci-evidence
```

To run CI on `main` again without a new commit, for example when a run is stuck in the queue:

```sh
gh workflow run Tests --ref main
```
