# Session 1 Assignment: AI-Assisted Development Foundations

- **Title:** AI Assignment
- **Name:** Phumlane Maseko
- **Date:** 26 November 2026
- **Tech stack:** C# / .NET 10, xUnit
- **Chat history:** exported session, submitted alongside this folder

## The requirement

> "Add a 15% discount for long-standing customers.
> Customers who have been with us for more than 2 years receive a 15% discount
> on their monthly premium."

Workflow followed: Requirement → Context → Plan → Build → Test → Review.

---

## Step 1: Requirement — ambiguities found and decisions made

The AI put the four ambiguities that change behaviour to me as explicit questions before writing code; the decisions are mine. The remaining three were settled during planning.

| Ambiguity | Options considered | Decision | Why |
|---|---|---|---|
| "More than 2 years" — does the anniversary itself count? | Day after the anniversary / on the anniversary | **On the anniversary** (`anniversary <= asOf`) | My decision. It departs from the strictly literal reading of "more than", so it is isolated to a single comparison, pinned by boundary tests, and listed as the first open question for the product owner. |
| How is "2 years" measured? | Calendar anniversary / 730 days | **Calendar anniversary** (`CustomerSince.AddYears(2)`) | A fixed day count drifts by a day across leap years. A 29 Feb start has its anniversary on 28 Feb. |
| Which customers? | Active policies only / everyone with the tenure | **Active policies only** | "Have been with us" implies a current relationship; a lapsed customer is no longer with us. |
| Rounding of the discount | Banker's / half away from zero / truncate | **Banker's rounding (half to even), 2 decimals** | My decision. It is the .NET default and does not systematically favour either side on exact half-cents. |
| 15% of what? | Base premium / premium after other discounts | **Base monthly premium** | No other discounts exist in this slice, so there is nothing to stack against. |
| What date is tenure measured at? | System clock / caller-supplied date | **Caller-supplied `asOf`, required** | Billing knows which period it is pricing; a hidden clock makes results depend on server time zone. |
| Bad input (start date after `asOf`, negative or fractional-cent premium, null customer) | Ignore / clamp / throw | **Throw** | Bad data should fail loudly instead of producing a plausible-looking bill. |

## Step 2: Context — what was provided and why

- **The brief**, pasted into the chat verbatim, so the AI worked from the exact requirement wording and the rubric.
- **No existing code was provided.** The folder was empty at the start of the build, so there were no house conventions to copy; the standards below were stated instead.
- **Stack:** C# / .NET 10 with xUnit, to match the other .NET solutions in my workspace.
- **Standards applied:**
  - `decimal` for money, never `double`/`float`.
  - `DateOnly` for dates, so time of day cannot affect tenure.
  - Immutable `record` types for `Customer` and `PremiumQuote`.
  - Named constants for the 15% rate and the 2-year threshold.
  - Nullable reference types on, warnings as errors in the domain project.
- **My decisions as context:** the four answers from Step 1 were given to the AI before any code was written, so the build implemented decisions instead of guessing them.

## Step 3: Plan — what was planned, what was pruned

**Planned and built:**
- A small domain library (`PremiumLoyalty.Domain`) and an xUnit test project.
- Eligibility (`IsEligibleForLoyaltyDiscount`) kept separate from pricing (`CalculateMonthlyPremium`), so the tenure rule can be tested on its own.
- A `PremiumQuote` result carrying base, rate, discount, final amount and a flag, so a billed amount can be explained.

**Pruned, and why:**
- **Web API, UI, database** — the requirement is a business rule; infrastructure would add code without adding evidence the rule is right.
- **Discount-stacking / rules engine** — only one discount exists.
- **Clock abstraction and "default to today"** — replaced by a required `asOf` parameter, which is simpler and removes the time-zone question.
- **Currency type** — single currency; `decimal` with a documented rounding rule is enough.
- **Instance calculator / DI registration** — the calculator has no state or dependencies, so it is a static class.

## Step 4: Build — what was built, what was corrected

**Built:**
- `src/PremiumLoyalty.Domain/Customer.cs` — `Id`, `CustomerSince`, `IsActive`.
- `src/PremiumLoyalty.Domain/PremiumQuote.cs` — result record with the breakdown.
- `src/PremiumLoyalty.Domain/PremiumCalculator.cs` — eligibility and pricing.
- `tests/PremiumLoyalty.Tests/PremiumCalculatorTests.cs` — 23 test cases.

This is the second build in the session. The AI's first version was discarded and the work redone from the brief with my decisions taken up front.

**Corrections:**
1. **I overrode the AI on the threshold.** The AI's first version treated "more than 2 years" as strict (qualifying the day after the anniversary) and presented that as the correct reading. I chose to start the discount on the anniversary. The rebuilt check is `CustomerSince.AddYears(2) <= asOf`.
2. **I overrode the AI on rounding.** The AI's first version used half-away-from-zero and argued against banker's rounding. I chose banker's rounding; the code now uses `MidpointRounding.ToEven` and a test pins a case where the two differ (0.30 base → 0.045 → 0.04, not 0.05).
3. **The AI wrote a broken test and had to replace it.** Its first draft of the second leap-year test built its input through chained string replacements and asserted a tautology, so it could not fail. It was rewritten as a plain two-case boundary test before the first test run.
4. **Fractional-cent premiums.** The review step found that a base premium such as 10.005 would produce a final premium that is not a whole number of cents. A guard was added that rejects such input, with a test.
5. **Hidden clock removed.** The AI's first version defaulted `asOf` to the server's local date. The rebuild makes `asOf` required.
6. **Submission hygiene.** The AI's check of the first version against the brief found a missing chat export, a stray character after my name, and build output (`bin/`, `obj/`) inside the folder. The folder now holds only source and this document.

## Step 5: Test — deliberate design

23 test cases, built around boundaries and failure modes:

| Category | Cases | Intent |
|---|---|---|
| Threshold boundary | Day before anniversary (no), on it (yes), day after (yes) | The off-by-one that decides whether the rule matches the decision in Step 1 |
| Leap day start | 29 Feb 2024 start: 27 Feb 2026 (no), 28 Feb 2026 (yes) | Pins the anniversary convention for 29 Feb |
| Leap day inside the period | 1 Mar 2026 start: 29 Feb 2028 (no), 1 Mar 2028 (yes) | A day-count implementation would fail this |
| Tenure extremes | Joined today (no), 1 year (no), ~27 years (yes) | Sanity at both ends |
| Policy status | 11-year customer, inactive | Discount must not leak to lapsed policies |
| Not eligible | 10-month customer | Rate 0, discount 0, premium unchanged |
| Money | 100; 99.99; 0.30; 0.50; 0.01; 0 | Rounding incl. a half-cent case that separates banker's from away-from-zero; each case also asserts discount + final = base |
| Validation | Negative premium; fractional-cent premium; start date after `asOf`; same for an inactive customer; null customer | Bad input throws instead of pricing |

Result: `dotnet test` → **23 passed, 0 failed**.

## Step 6: Review — security / standards check

- **Money:** `decimal` throughout; inputs must be whole cents; discount and final always sum to the base.
- **Input validation:** null customer, negative premium, fractional-cent premium and future start dates are all rejected. The future-date check runs before the active check, so bad data is reported even for inactive customers.
- **No hidden state:** static, pure functions; no clock, I/O, logging, database or network access. Nothing to inject into and nothing that can leak.
- **Personal data:** the only customer field in an error message is the start date; the customer ID is never written anywhere.
- **Dependencies:** the domain project has none. The test project uses xUnit and the .NET test SDK only, with pinned versions.
- **Standards:** nullable enabled, warnings as errors in the domain project, XML docs on the public API, no magic numbers.
- **Open questions for the business:**
  1. Confirm the discount starts on the 2-year anniversary. The requirement says "more than 2 years"; read literally, it would start the following day. This is a one-character change (`<=` to `<`) with tests ready to flip.
  2. Confirm "active policy" is the right gate, and what happens to tenure if a customer lapses and returns.
  3. Confirm the 28 Feb anniversary for customers who joined on 29 Feb.
  4. Confirm the discount applies to the base premium if other discounts are introduced later.
