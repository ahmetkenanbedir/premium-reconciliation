using System.Globalization;
using PremiumReconciliation;

// Usage: PremiumReconciliation [date] [data folder]
var asOf = DateOnly.FromDateTime(DateTime.Today);
if (args.Length > 0 && !DateOnly.TryParseExact(args[0], "yyyy-MM-dd",
        CultureInfo.InvariantCulture, DateTimeStyles.None, out asOf))
{
    Console.Error.WriteLine("The date must look like 2026-03-31.");
    return 1;
}
var dataFolder = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "data");

try
{
    using var reconciler = new Reconciler(Path.Combine(AppContext.BaseDirectory, "sql"));
    reconciler.Load(dataFolder);

    Console.WriteLine($"Reconciliation as of {asOf:yyyy-MM-dd}");
    foreach (var check in reconciler.RunChecks(asOf)) Print(check);
    return 0;
}
catch (Exception e) when (e is IOException or InvalidDataException)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static void Print(CheckResult check)
{
    Console.WriteLine();
    Console.WriteLine($"{check.Name}: {check.Rows.Count} found");
    if (check.Rows.Count == 0) return;

    var widths = check.Columns.Select((c, i) => Math.Max(c.Length, check.Rows.Max(r => r[i].Length))).ToArray();
    Console.WriteLine("  " + string.Join("  ", check.Columns.Select((c, i) => c.PadRight(widths[i]))).TrimEnd());
    foreach (var row in check.Rows)
        Console.WriteLine("  " + string.Join("  ", row.Select((v, i) => v.PadRight(widths[i]))).TrimEnd());
}
