using nQodeAsingment.Interface;
using nQodeAsingment.Models;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;

namespace nQodeAsingment.Service
{
    public class CsvService : ICsvService
    {
        private readonly ILogger<CsvService> _logger;
        private readonly string _claimsPath;
        private readonly string _resultsPath;

        public CsvService(
            ILogger<CsvService> logger,
            IWebHostEnvironment environment)
        {
            _logger = logger;

            _claimsPath = Path.Combine(
                environment.ContentRootPath,
                "Data",
                "claims.csv");

            _resultsPath = Path.Combine(
                environment.ContentRootPath,
                "results.csv");
        }

        public async Task<List<ExpenseClaim>> ReadClaimsAsync(
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!File.Exists(_claimsPath))
            {
                _logger.LogError("Claims file not found at {Path}", _claimsPath);
                throw new FileNotFoundException("Claims file not found.", _claimsPath);
            }

            var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                PrepareHeaderForMatch = args => args.Header.Replace("_", "").ToLowerInvariant()
            };

            using var reader = new StreamReader(_claimsPath);
            using var csv = new CsvReader(reader, configuration);
            var claims = new List<ExpenseClaim>();

            await foreach (var claim in csv.GetRecordsAsync<ExpenseClaim>(cancellationToken))
            {
                claims.Add(claim);
            }

            _logger.LogInformation("Loaded {Count} expense claims.", claims.Count);
            return claims;
        }

        public async Task WriteResultsAsync(IReadOnlyList<ExpenseResult> results, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(results);
            using var writer = new StreamWriter(_resultsPath);
            using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);
            csv.WriteField("id");
            csv.WriteField("category");
            csv.WriteField("amount_eur");
            csv.WriteField("decision");
            csv.WriteField("reasoning");
            await csv.NextRecordAsync();

            foreach (var result in results)
            {
                cancellationToken.ThrowIfCancellationRequested();

                csv.WriteField(result.Id);

                csv.WriteField(result.Category.ToString().ToLowerInvariant());

                csv.WriteField(result.AmountEur.ToString(
                    "F2", CultureInfo.InvariantCulture));

                csv.WriteField(result.Decision.ToString());

                csv.WriteField(result.Reasoning);

                await csv.NextRecordAsync();
            }
        }
    }
}
