# Coding standards

Rules the code reviewer checks a diff against. Each rule comes from a real mistake; add new ones the same way, with the case that prompted it.

## UI tests

### Check delayed work after it has run

After an action that starts delayed work in the page (a debounced search box, a timer, an animation), a UI test checks the result after that work has run. Install Playwright's fake clock and move it past the delay (`Page.Clock.InstallAsync()`, then `Page.Clock.RunForAsync(...)`), or assert on something that is only true once the work has run.

A check made straight after the action can pass before the delayed work starts, so the test passes or fails on timing: it hides a bug on one machine or browser and fails on another.

Example: `ProductSearchTests.ClearFilters_WithFiltersApplied_EmptiesFiltersAndUrl` moves the clock past the search box's 400 ms wait, then checks the filters are still cleared. Its first version checked only straight after the click. It passed in Chromium and WebKit and on local Firefox runs, and failed in Firefox on CI, where the Playground's search timer restored the filters (fixed in the Playground's PR #1).
