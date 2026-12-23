using Google.GenAI;
using Microsoft.Extensions.AI;
using nQodeAsingment.Interface;
using nQodeAsingment.Service;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

var apiKey = builder.Configuration["Gemini:ApiKey"];

if (string.IsNullOrWhiteSpace(apiKey))
{
    throw new InvalidOperationException(
        "Missing Gemini API key.");
}

var model = builder.Configuration["Gemini:Model"]
    ?? "gemini-3.5-flash-lite";

builder.Services.AddSingleton<IChatClient>(_ =>
{
    var retryOptions = new Google.GenAI.Types.HttpRetryOptions
    {
        Attempts = 3,
        InitialDelay = 6,
        MaxDelay = 30,
        ExpBase = 2,
        Jitter = 0,
        HttpStatusCodes = [429, 503]
    };

    var httpOptions = new Google.GenAI.Types.HttpOptions
    {
        RetryOptions = retryOptions
    };

    return new Google.GenAI.Client(
        apiKey: apiKey,
        httpOptions: httpOptions)
        .AsIChatClient(model);
});

builder.Services.AddScoped<ICsvService, CsvService>();
builder.Services.AddScoped<IAiService, AiService>();

builder.Services.AddScoped<IExpenseDecisionService, ExpenseDecisionService>();
builder.Services.AddScoped<IExpenseProcessingService, ExpenseProcessingService>();
var app = builder.Build();

if (builder.Configuration["test-claim"] is string id)
{
    using var scope = app.Services.CreateScope();

    var csvService = scope.ServiceProvider
        .GetRequiredService<ICsvService>();

    var aiService = scope.ServiceProvider
        .GetRequiredService<IAiService>();

    using var timeout = new CancellationTokenSource(
        TimeSpan.FromSeconds(90));

    var claims = await csvService.ReadClaimsAsync(
        timeout.Token);

    var claim = claims.SingleOrDefault(
        c => c.Id.ToString() == id);

    if (claim is null)
    {
        Console.WriteLine("Claim not found.");
        Environment.ExitCode = 1;
        return;
    }

    var analysis = await aiService.AnalyzeExpenseAsync(
        claim,
        timeout.Token);

    Console.WriteLine(JsonSerializer.Serialize(
        analysis,
        new JsonSerializerOptions
        {
            WriteIndented = true
        }));

    Environment.ExitCode = analysis is null ? 1 : 0;

    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Expense}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();