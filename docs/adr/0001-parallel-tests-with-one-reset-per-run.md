# Parallel tests, one reset per run, each test owns its data

The Playground's `POST /api/test/reset` wipes and re-seeds the whole shared database, so calling it before each test would destroy the data of any test running alongside it. We run tests in parallel and reset only once, before the whole run; a test that changes data creates its own Throwaway user (or product), and the Seeded accounts and seeded catalog are treated as read-only.

## Considered Options

- **Serial run, reset before every test**: simplest isolation, but the suite gets slower with every test and can never be parallelized later.
- **Several Playground instances, one per worker**: true isolation, but the tests would have to start and manage multiple servers and ports.

## Consequences

- No test may change a Seeded account's state (cart, orders, lockout) or rely on another test's data.
- Tests must not assert on global totals (for example "40 products") that a parallel test could change; they filter by data they created or by seeded data no test changes.
- One exception to the read-only seeded catalog: placing an order lowers the stock of the products in it, and a Throwaway user can only order seeded products. Tests that place orders use products seeded with plenty of stock, and no test may rely on such a product's exact stock (read the current stock instead). The Reset restores it at the start of the next run.
