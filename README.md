# Azure Document Intelligence invoice sample for .NET

This .NET 11 console app reads invoice fields and line items with Azure Document Intelligence. It can also read three JSON fixtures locally to exercise the same field-reading code and review checks without an Azure account.

## Run the sample locally

From the project directory, run these commands with the .NET 11 SDK. The first build restores the Azure SDK package from NuGet.

```bash
dotnet run -- --local complete.json
dotnet run -- --local missing-total.json
dotnet run -- --local low-confidence-total.json
```

- `complete.json` passes the field checks and prints three line items, starting with `Item: A5 ruled notebook | Qty: 10 | Amount: 60.00 EUR`.
- `missing-total.json` prints `Review: missing InvoiceTotal.`
- `low-confidence-total.json` prints the extracted total and `Review: low confidence for InvoiceTotal (0.62).`

The sample flags the three required invoice fields if their value or confidence score is missing, or when the score is below `0.80`. The cutoff illustrates the policy and can be evaluated against labeled invoices before use in a workflow.

## Run the sample against Azure

Create an Azure Document Intelligence resource with the **Free F0** pricing tier. Open **Keys and Endpoint** and copy the resource endpoint and a key. In Bash or Zsh, set them for your current terminal session.

```bash
export DOCUMENT_INTELLIGENCE_ENDPOINT='https://<resource-name>.cognitiveservices.azure.com/'
read -r -s DOCUMENT_INTELLIGENCE_KEY
export DOCUMENT_INTELLIGENCE_KEY
dotnet run -- --azure invoice.pdf
```

Paste the key and press Enter when `read` waits for input. In PowerShell 7.1 or later, use the same endpoint URL pattern and set both variables before running the app.

```powershell
$env:DOCUMENT_INTELLIGENCE_ENDPOINT = 'https://<resource-name>.cognitiveservices.azure.com/'
$env:DOCUMENT_INTELLIGENCE_KEY = Read-Host 'Document Intelligence key' -MaskInput
dotnet run -- --azure invoice.pdf
```

The sample uses `prebuilt-invoice` with a fictional English-language invoice and billing addresses in Hamburg, Germany. Compare its output with invoice number `DEMO-1042`, date `2026-12-10`, and total `142.80 EUR`. The three line items total `110.00 EUR` before shipping and VAT.

[Create a Document Intelligence resource](https://learn.microsoft.com/en-us/azure/ai-services/document-intelligence/how-to-guides/create-document-intelligence-resource)
