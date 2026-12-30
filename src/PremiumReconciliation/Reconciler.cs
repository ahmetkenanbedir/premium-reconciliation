using System.Globalization;
using Microsoft.Data.Sqlite;

namespace PremiumReconciliation;

public record CheckResult(string Name, string[] Columns, List<string[]> Rows);

/// <summary>Loads three CSV files into an in-memory database and runs the SQL checks on them.</summary>
public sealed class Reconciler : IDisposable
{
    private readonly SqliteConnection _db = new("Data Source=:memory:");
    private readonly string _sqlFolder;

    public Reconciler(string sqlFolder)
    {
        _sqlFolder = sqlFolder;
        _db.Open();
        using var command = _db.CreateCommand();
        command.CommandText = File.ReadAllText(Path.Combine(sqlFolder, "schema.sql"));
        command.ExecuteNonQuery();
    }

    public void Load(string dataFolder)
    {
        // Policies first, because installments refer to them.
        LoadFile(dataFolder, "policies", "policy_number", "customer_name");
        LoadFile(dataFolder, "installments", "policy_number", "installment_no", "due_date", "amount");
        LoadFile(dataFolder, "payments", "bank_reference", "policy_number", "installment_no", "paid_on", "amount");
    }

    public List<CheckResult> RunChecks(DateOnly asOf) =>
        Directory.GetFiles(Path.Combine(_sqlFolder, "checks"), "*.sql")
            .Order(StringComparer.Ordinal)
            .Select(file => RunCheck(file, asOf))
            .ToList();

    private CheckResult RunCheck(string file, DateOnly asOf)
    {
        using var command = _db.CreateCommand();
        command.CommandText = File.ReadAllText(file);
        command.Parameters.AddWithValue("@asOf", asOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        using var reader = command.ExecuteReader();
        var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
        var rows = new List<string[]>();
        while (reader.Read())
            rows.Add(columns.Select((name, i) => Format(name, reader.GetValue(i))).ToArray());

        return new CheckResult(Path.GetFileNameWithoutExtension(file), columns, rows);
    }

    private static string Format(string column, object value) =>
        column is "amount" or "billed" or "paid" or "missing" or "extra"
            ? Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString("0.00", CultureInfo.InvariantCulture)
            : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

    private void LoadFile(string folder, string table, params string[] columns)
    {
        var fileName = table + ".csv";
        var lines = File.ReadAllLines(Path.Combine(folder, fileName));
        if (lines.Length == 0 || lines[0].Trim() != string.Join(',', columns))
            throw new InvalidDataException($"{fileName}: the first line must be {string.Join(',', columns)}");

        // One transaction: a file is loaded completely or not at all.
        using var transaction = _db.BeginTransaction();
        using var command = _db.CreateCommand();
        command.Transaction = transaction;
        // Table and column names come from this class. Values from the file are always parameters.
        command.CommandText =
            $"INSERT INTO {table} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", columns.Select(c => "@" + c))})";

        for (var i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var fields = lines[i].Split(',');
            if (fields.Length != columns.Length)
                throw new InvalidDataException($"{fileName}, line {i + 1}: expected {columns.Length} fields.");

            command.Parameters.Clear();
            for (var c = 0; c < columns.Length; c++)
                command.Parameters.AddWithValue("@" + columns[c],
                    Parse(columns[c], fields[c].Trim(), $"{fileName}, line {i + 1}"));
            try
            {
                command.ExecuteNonQuery();
            }
            catch (SqliteException e)
            {
                throw new InvalidDataException($"{fileName}, line {i + 1}: {e.Message}", e);
            }
        }
        transaction.Commit();
    }

    private static object Parse(string column, string text, string place)
    {
        var culture = CultureInfo.InvariantCulture;
        switch (column)
        {
            case "installment_no" when int.TryParse(text, NumberStyles.None, culture, out var number):
                return number;
            case "amount" when decimal.TryParse(text, NumberStyles.AllowDecimalPoint, culture, out var amount):
                return (double)amount;
            case "due_date" or "paid_on" when DateOnly.TryParseExact(text, "yyyy-MM-dd", culture, DateTimeStyles.None, out _):
                return text;
            case "installment_no" or "amount" or "due_date" or "paid_on":
                throw new InvalidDataException($"{place}: '{text}' is not a valid {column}.");
            default:
                return text.Length > 0 ? text : throw new InvalidDataException($"{place}: {column} is empty.");
        }
    }

    public void Dispose() => _db.Dispose();
}
