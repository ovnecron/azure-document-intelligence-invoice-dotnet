using System.ClientModel.Primitives;
using Azure;
using Azure.AI.DocumentIntelligence;

AnalyzeResult result;

switch (args)
{
    case ["--azure", var pdf]:
        var endpoint = Environment.GetEnvironmentVariable("DOCUMENT_INTELLIGENCE_ENDPOINT");
        var key = Environment.GetEnvironmentVariable("DOCUMENT_INTELLIGENCE_KEY");

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(key))
        {
            Console.Error.WriteLine("Set DOCUMENT_INTELLIGENCE_ENDPOINT and DOCUMENT_INTELLIGENCE_KEY.");
            return 2;
        }

        var client = new DocumentIntelligenceClient(uri, new AzureKeyCredential(key));
        var pdfBytes = BinaryData.FromBytes(await File.ReadAllBytesAsync(pdf));
        var operation = await client.AnalyzeDocumentAsync(
            WaitUntil.Completed, "prebuilt-invoice", pdfBytes);
        result = operation.Value;
        break;

    case ["--local", var fixture]:
        var json = BinaryData.FromBytes(await File.ReadAllBytesAsync(fixture));
        result = ModelReaderWriter.Read<AnalyzeResult>(json)
            ?? throw new InvalidDataException("Expected a Document Intelligence analyzeResult object.");
        break;

    default:
        Console.Error.WriteLine("Run with --azure <invoice.pdf> or --local <analyze-result.json>.");
        return 2;
}

if (result.Documents.Count == 0)
{
    Console.WriteLine("Review: no invoice returned.");
    return 0;
}

foreach (var document in result.Documents)
{
    var fields = document.Fields;
    var invoiceId = fields.GetValueOrDefault("InvoiceId")?.ValueString;
    var invoiceDate = fields.GetValueOrDefault("InvoiceDate")?.ValueDate;
    var invoiceTotal = fields.GetValueOrDefault("InvoiceTotal")?.ValueCurrency;

    var reviewReasons = new List<string>();
    CheckField("InvoiceId", !string.IsNullOrWhiteSpace(invoiceId));
    CheckField("InvoiceDate", invoiceDate is not null);
    CheckField("InvoiceTotal", invoiceTotal is not null);

    Console.WriteLine($"Invoice ID: {invoiceId}");
    Console.WriteLine(FormattableString.Invariant($"Invoice date: {invoiceDate:yyyy-MM-dd}"));
    if (invoiceTotal is not null)
    {
        var currency = invoiceTotal.CurrencyCode ?? invoiceTotal.CurrencySymbol;
        Console.WriteLine(FormattableString.Invariant($"Invoice total: {invoiceTotal.Amount:F2} {currency}"));
    }

    Console.WriteLine(reviewReasons.Count == 0
        ? "All three fields meet the sample checks."
        : $"Review: {string.Join(", ", reviewReasons)}.");

    if (fields.TryGetValue("Items", out var items) && items.FieldType == DocumentFieldType.List)
    {
        foreach (var item in items.ValueList)
        {
            if (item.FieldType != DocumentFieldType.Dictionary)
                continue;

            var values = item.ValueDictionary;
            var description = values.GetValueOrDefault("Description")?.ValueString;
            var quantity = values.GetValueOrDefault("Quantity")?.ValueDouble;
            var amount = values.GetValueOrDefault("Amount")?.ValueCurrency;
            var currency = amount?.CurrencyCode ?? amount?.CurrencySymbol;
            Console.WriteLine(FormattableString.Invariant(
                $"Item: {description} | Qty: {quantity} | Amount: {amount?.Amount:F2} {currency}"));
        }
    }

    void CheckField(string name, bool hasValue)
    {
        if (!hasValue)
        {
            reviewReasons.Add($"missing {name}");
            return;
        }

        const float minimumConfidence = 0.80f;
        var confidence = fields[name].Confidence;
        if (confidence is null)
            reviewReasons.Add($"no confidence for {name}");
        else if (confidence < minimumConfidence)
            reviewReasons.Add(FormattableString.Invariant($"low confidence for {name} ({confidence:F2})"));
    }
}

return 0;
