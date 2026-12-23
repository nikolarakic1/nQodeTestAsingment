# AI expense review

I built this ASP.NET Core MVC application to review employee expense claims against their PDF receipts. Each claim receives a decision, a category, the amount shown on the document and a short explanation. The web interface displays the results and provides a CSV export.

The [completed report](nQodeAsingment/results.csv) covers all 40 claims in the assignment.

| Approved | Rejected | Flagged for manual review |
| ---: | ---: | ---: |
| 23 | 5 | 12 |

## How the application makes decisions

I used Gemini to interpret the receipts and C# to apply the reimbursement policy. This keeps the spending limits consistent across claims and makes it possible to trace each decision back to the evidence.

[AiService](nQodeAsingment/Service/AiService.cs) sends Gemini the PDF and the employee's description. I left the claimed amount out of the prompt so the model reads the total independently. Gemini returns structured data including line items, categories and evidence of business purpose, client meals, alcohol or personal purchases.

[ExpenseDecisionService](nQodeAsingment/Service/ExpenseDecisionService.cs) compares the extracted total with the claim and checks that the line items add up within EUR 0.01. For mixed receipts, it groups items by category and applies the relevant limit to the largest subtotal. The report retains the full receipt amount.

### Examples from the report

| Claim | Evidence | Decision |
| --- | --- | --- |
| #13 | The employee claimed EUR 30 for a bus ticket. The receipt shows EUR 10. | **Manual review** to resolve the difference, even though public transport is eligible. |
| #17 | A EUR 140 receipt includes EUR 110 for one night of accommodation. | **Approved** because the accommodation subtotal is within the EUR 120 nightly limit. |
| #22 | Two nights of accommodation cost EUR 300. | **Rejected** because EUR 150 per night exceeds the limit. |

### Policy and exceptions

Meals have a EUR 30 limit, rising to EUR 80 for a meal with a named client. Alcohol and personal purchases lead to rejection. Public transport and taxis with a documented business purpose are eligible. Equipment, software and services above EUR 200 require manual review.

[ExpenseProcessingService](nQodeAsingment/Service/ExpenseProcessingService.cs) compares PDF hashes before processing. Both claims in a duplicate pair go to review because the file alone cannot establish which submission is valid. Credit notes, unclear business purpose and incomplete evidence also require review. If Gemini cannot extract a receipt, the report retains the submitted amount for reference and processing continues.

## Running locally

The repository includes the input CSV, all 40 PDFs and the generated report. The application uses the .NET 10 SDK and a [Gemini API key](https://aistudio.google.com/api-keys). It requires no database.

```sh
git clone https://github.com/nikolarakic1/nQodeTestAsingment.git
cd nQodeTestAsingment/nQodeAsingment
dotnet user-secrets set "Gemini:ApiKey" "YOUR_API_KEY"
dotnet run --launch-profile http
```

The dashboard is available at [localhost:5070](http://localhost:5070). **Process expenses** starts a new batch and replaces `results.csv` when it finishes. **Download CSV** exports the report.

The default model is `gemini-3.5-flash-lite`. Processing the sample batch took about seven minutes locally. Requests run sequentially with a five-second delay to manage API usage. The Gemini client retries HTTP 429 and 503 responses.

## Limitations and testing

File hashes catch identical PDFs under different names but miss rescanned copies. The nightly rate is an average, so a higher charge on one night can be hidden by a lower charge on another. I would address these cases by comparing invoice identifiers and checking individual nightly rates where available.

For regression testing, I would use fixed AI responses to test each policy limit and one cent above it. I would also compare a new model or prompt against reviewed receipts by claim ID, checking amounts, categories and decisions. Previously rejected or flagged claims that become approved would be the first cases I would investigate.
