# AI expense review

An ASP.NET Core MVC application that checks employee expense claims against their PDF receipts. It processes the 40 supplied claims and produces [results.csv](nQodeAsingment/results.csv), with one decision and a short explanation per claim.

## Run locally

Install the .NET 10 SDK and obtain a [Gemini API key](https://aistudio.google.com/api-keys). The sample CSV and PDFs are included. No database is required.

```sh
git clone https://github.com/nikolarakic1/nQodeTestAsingment.git
cd nQodeTestAsingment/nQodeAsingment
dotnet restore
dotnet user-secrets set "Gemini:ApiKey" "YOUR_API_KEY"
dotnet run --launch-profile http
```

Open [localhost:5070](http://localhost:5070), select **Process expenses**, and keep the page open until the table appears. Select **Download CSV** to save the report. Processing takes several minutes and overwrites the project's `results.csv` when the batch finishes. Run one batch at a time.

To inspect the AI extraction for a single claim without writing a report, run the following command from the same project directory.

```sh
dotnet run --launch-profile http -- --test-claim 1
```

The default model is `gemini-3.5-flash-lite`. To override it, set `Gemini:Model` in User Secrets. Outside the Development environment, supply `Gemini__ApiKey` through the environment. Never commit an API key.

## How a decision is made

1. [CsvService](nQodeAsingment/Service/CsvService.cs) reads `Data/claims.csv` with CsvHelper and resolves fields such as `amount_eur` using invariant culture.
2. [ExpenseProcessingService](nQodeAsingment/Service/ExpenseProcessingService.cs) groups PDFs by SHA-256 digest before processing. Every claim in a group of byte-identical documents goes to manual review, even when filenames differ.
3. [AiService](nQodeAsingment/Service/AiService.cs) sends each PDF and its claim description to Gemini. Flash-Lite supports PDF input and structured output in one request. The model classifies line items, extracts the document total and assesses business purpose, client meals, alcohol and personal purchases. The claimed amount is withheld so the model reads the total independently.
4. [ExpenseDecisionService](nQodeAsingment/Service/ExpenseDecisionService.cs) groups line items by category and selects the largest subtotal. C# applies the policy limits to keep the same numerical rules across runs.
5. The application writes `id,category,amount_eur,decision,reasoning`. The amount is the full document total in EUR to two decimal places. If extraction fails, the submitted amount is retained for reference and the claim goes to manual review.

For example, claim 13 requests EUR 30.00 for a bus ticket. The receipt shows EUR 10.00. The report records EUR 10.00 and asks a reviewer to resolve the difference, even though public transport is eligible.

## Policy choices

- Duplicate documents, credit notes and mismatched amounts require review. Alcohol or personal purchases lead to rejection of the whole claim. Unclear business purpose, uncertain evidence and missing line items require review.
- Before applying category limits, the service checks that line items reconcile to the document total within EUR 0.01. For mixed receipts it evaluates the dominant category subtotal. Claim 17, for example, has EUR 110.00 in accommodation on a EUR 140.00 receipt.
- Meals are capped at EUR 30, or EUR 80 with a named client. A missing client name on a client meal triggers review. Accommodation is capped at EUR 120 per night. Exceeding either applicable limit leads to rejection.
- Public transport and business taxis are approved after the general checks. Equipment, software and services are approved up to and including EUR 200. Higher amounts, unknown transport types and unclassified expenses require review.

## Reliability and limitations

A process-wide semaphore serializes Gemini calls. Each call waits five seconds before sending. The SDK handles HTTP 429 and 503 with up to three attempts in total and exponential backoff starting at six seconds. A failed analysis is flagged for review so other claims can continue. Quotas vary by account.

The current version uses average nightly cost, which can hide an individual night above the limit. File hashing cannot detect a re-scanned copy. With more time I would validate individual nightly rates, compare invoice identifiers across files, and move long-running batches to a background worker with progress reporting and atomic report writes.

## Regression testing

Keep a reviewed set of PDF fixtures with expected amounts, categories and decisions. Test the policy separately with fixed AI responses at each limit and one cent above it. Include duplicate documents, mixed receipts, refunds, mismatched totals and failed extraction.

Before changing the model or prompt, rerun the same fixtures and compare results by claim ID. Check row coverage, exact amounts, category and decision changes. Inspect newly approved claims first, especially any previously rejected or flagged for review. Evaluate explanations for factual accuracy and a useful next step rather than exact wording. Use a simulated provider to test retries and recovery without consuming API quota.
