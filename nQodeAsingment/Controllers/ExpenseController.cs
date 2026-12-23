using Microsoft.AspNetCore.Mvc;
using nQodeAsingment.Interface;

namespace nQodeAsingment.Controllers;

public class ExpenseController : Controller
{
    private readonly IExpenseProcessingService _processingService;
    private readonly ILogger<ExpenseController> _logger;
    private readonly string _resultsPath;

    public ExpenseController(
        IExpenseProcessingService processingService,
        ILogger<ExpenseController> logger,
        IWebHostEnvironment environment)
    {
        _processingService = processingService;
        _logger = logger;

        _resultsPath = Path.Combine(
            environment.ContentRootPath,
            "results.csv");
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Process(
        CancellationToken cancellationToken)
    {
        try
        {
            var results = await _processingService
                .ProcessExpensesAsync(cancellationToken);

            _logger.LogInformation(
                "Successfully processed {Count} expenses.",
                results.Count);

            return View("Index", results);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Expense processing failed.");

            TempData["Error"] =
                "Expense processing failed. Please try again.";

            return RedirectToAction(nameof(Index));
        }
    }

    [HttpGet]
    public IActionResult Download()
    {
        if (!System.IO.File.Exists(_resultsPath))
        {
            return NotFound("Results file not found.");
        }

        return PhysicalFile(
            _resultsPath,
            "text/csv",
            "results.csv");
    }
}