# Playwright C# Framework

An automation framework of UI and API tests that runs against the Playground, a practice system kept under our own control.

## System under test

**Playground**:
The whole system under test: the Test Shop plus the practice pages, served from one URL.
_Avoid_: SUT, app, site

**Test Shop**:
The online-shop part of the Playground (products, cart, checkout, orders, admin), as opposed to the practice pages.
_Avoid_: shop app, store

**Practice pages**:
The Playground pages under `/practice` that exist only to exercise hard UI cases (frames, dialogs, shadow DOM and so on).

## Test data

**Seeded account**:
One of the four fixed users the Reset creates (admin, customer, jane, locked). Tests may read them but never change them.
_Avoid_: default user, built-in user

**Throwaway user**:
A user registered by a single test for its own use, and used by no other test.
_Avoid_: temp user, test user, random user

**Reset**:
The single call, once per test run, that restores the Playground's seed data.
_Avoid_: cleanup, teardown, DB wipe
