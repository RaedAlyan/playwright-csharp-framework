# Playwright C# Framework

An automation framework of UI and API tests that runs against the Playground, a practice system kept under our own control.

## System under test

**Playground**:
The whole system under test: the Test Shop plus the practice pages, served from one URL.
_Avoid_: SUT, app, site

**Test Shop**:
The online-shop part of the Playground (products, cart, checkout, orders, admin), as opposed to the practice pages.
_Avoid_: shop app, store

**Admin area**:
The Test Shop pages under `/admin` (products, orders, users), open only to the Admin role.
_Avoid_: back office, dashboard, admin panel

**Practice pages**:
The Playground pages under `/practice` that exist only to exercise hard UI cases (frames, dialogs, shadow DOM and so on).

## Test data

**Seeded account**:
One of the four fixed users the Reset creates (admin, customer, jane, locked). A test may act as one, but never make one, or its cart and orders, the target of a change.
_Avoid_: default user, built-in user

**Throwaway user**:
A user registered by a single test for its own use, and used by no other test.
_Avoid_: temp user, test user, random user

**Throwaway product**:
A product created by a single test, acting as the admin, for its own use, and used by no other test. Its name carries a tag unique to that test.
_Avoid_: test product, temp product

**Reset**:
The single call, once per test run, that restores the Playground's seed data.
_Avoid_: cleanup, teardown, DB wipe
