using System.Text;
using System.Text.Json;

var client = new HttpClient();
client.DefaultRequestHeaders.Add("x-api-key", "YOUR_ANTHROPIC_API_KEY");
client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

// === YOUR DATABASE SCHEMA (tell AI what tables exist) ===

var systemPrompt = @"You are a SQL expert for a company database.

Here is the database schema:

TABLE: sales
- id (INT, PRIMARY KEY)
- order_date (DATE)
- region (VARCHAR): North, South, East, West
- product_category (VARCHAR): Electronics, Clothing, Food, Furniture
- product_name (VARCHAR)
- quantity (INT)
- unit_price (DECIMAL)
- total_amount (DECIMAL)
- customer_id (INT)

TABLE: customers
- id (INT, PRIMARY KEY)
- name (VARCHAR)
- email (VARCHAR)
- city (VARCHAR)
- join_date (DATE)
- tier (VARCHAR): Gold, Silver, Bronze

TABLE: reports_log
- id (INT, PRIMARY KEY)  
- report_name (VARCHAR)
- generated_by (VARCHAR)
- generated_at (DATETIME)
- parameters (TEXT)

RULES:
1. Respond ONLY with valid JSON in this exact format:
{
    ""sql"": ""the SQL query"",
    ""explanation"": ""brief explanation of what this query does"",
    ""tables_used"": [""list of tables""],
    ""estimated_rows"": ""Low (<100) | Medium (100-10K) | High (10K+)"",
    ""jasper_parameters"": [
        {""name"": ""param_name"", ""type"": ""string|date|number"", ""value"": ""suggested_value""}
    ],
    ""report_suggestion"": ""which type of Jasper report template would best display this data""
}
2. Use SQL Server syntax
3. Always include ORDER BY for readability
4. Suggest appropriate Jasper report parameters that could make this dynamic
5. No markdown, no backticks, no extra text - ONLY the JSON";

Console.WriteLine("╔══════════════════════════════════════════╗");
Console.WriteLine("║   Natural Language → SQL Generator       ║");
Console.WriteLine("║   Type what report you need in English   ║");
Console.WriteLine("║   Type 'quit' to exit                    ║");
Console.WriteLine("╚══════════════════════════════════════════╝\n");

while (true)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.Write("Describe your report: ");
    Console.ResetColor();
    
    var userInput = Console.ReadLine();
    if (string.IsNullOrEmpty(userInput) || userInput.ToLower() == "quit") break;

    var requestBody = new
    {
        model = "claude-sonnet-4-20250514",
        max_tokens = 1024,
        system = systemPrompt,
        messages = new[]
        {
            new { role = "user", content = userInput }
        }
    };

    var json = JsonSerializer.Serialize(requestBody);
    var httpContent = new StringContent(json, Encoding.UTF8, "application/json");

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\nGenerating SQL...\n");
    Console.ResetColor();

    var response = await client.PostAsync("https://api.anthropic.com/v1/messages", httpContent);
    var responseBody = await response.Content.ReadAsStringAsync();

    try
    {
        using var doc = JsonDocument.Parse(responseBody);
        var text = doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString();
        
        // Parse the AI's JSON response
        using var sqlDoc = JsonDocument.Parse(text);
        var root = sqlDoc.RootElement;

        // Display SQL
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("═══ GENERATED SQL ═══");
        Console.ResetColor();
        Console.WriteLine(root.GetProperty("sql").GetString());

        // Display explanation
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("\n═══ EXPLANATION ═══");
        Console.ResetColor();
        Console.WriteLine(root.GetProperty("explanation").GetString());

        // Tables used
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.Write("\nTables: ");
        Console.ResetColor();
        foreach (var table in root.GetProperty("tables_used").EnumerateArray())
        {
            Console.Write($"[{table.GetString()}] ");
        }

        // Estimated rows
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write($"\nEstimated rows: ");
        Console.ResetColor();
        Console.WriteLine(root.GetProperty("estimated_rows").GetString());

        // Jasper parameters
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n═══ JASPER PARAMETERS ═══");
        Console.ResetColor();
        foreach (var param in root.GetProperty("jasper_parameters").EnumerateArray())
        {
            Console.WriteLine($"  ${param.GetProperty("name").GetString()} ({param.GetProperty("type").GetString()}) = {param.GetProperty("value").GetString()}");
        }

        // Report suggestion
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n═══ SUGGESTED TEMPLATE ═══");
        Console.ResetColor();
        Console.WriteLine(root.GetProperty("report_suggestion").GetString());
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Parse error: {ex.Message}");
        Console.ResetColor();
        Console.WriteLine($"Raw response:\n{responseBody}");
    }

    Console.WriteLine("\n─────────────────────────────────────────\n");
}

Console.WriteLine("Goodbye!");


// Run `dotnet run` and try these prompts:
// ```
// Show me top 10 customers by total spending this year
// ```
// ```
// Monthly revenue comparison by region for last 6 months
// ```
// ```
// Which products are selling the worst in South region
// ```
// ```
// Generate a report showing Gold tier customers who haven't ordered in 90 days