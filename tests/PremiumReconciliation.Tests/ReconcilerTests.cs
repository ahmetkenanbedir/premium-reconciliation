namespace PremiumReconciliation.Tests;

public class ReconcilerTests : IDisposable
{
    private static readonly string Base = AppContext.BaseDirectory;
    private readonly string _folder = Directory.CreateTempSubdirectory("reconciliation-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static Dictionary<string, List<string[]>> Run(string dataFolder, string asOf)
    {
        using var reconciler = new Reconciler(Path.Combine(Base, "sql"));
        reconciler.Load(dataFolder);
        return reconciler.RunChecks(DateOnly.Parse(asOf)).ToDictionary(c => c.Name, c => c.Rows);
    }

    [Fact]
    public void Sample_data_gives_the_expected_findings()
    {
        var result = Run(Path.Combine(Base, "data"), "2026-03-31");

        Assert.Equal(["MTR-000003 2", "MTR-000001 3"],
            result["01_overdue"].Select(r => $"{r[0]} {r[2]}"));
        Assert.Equal(["MTR-000002", "2", "250.00", "200.00", "50.00"],
            Assert.Single(result["02_underpaid"]));
        Assert.Equal(["MTR-000001 100.10", "MTR-000003 4.50"],
            result["03_overpaid"].Select(r => $"{r[0]} {r[4]}"));
        Assert.Equal("BNK-1003", Assert.Single(result["04_possible_duplicates"])[0]);
        Assert.Equal("BNK-1007", Assert.Single(result["05_unmatched_payments"])[0]);
    }

    [Fact]
    public void Payments_after_the_report_date_are_ignored()
    {
        var result = Run(Path.Combine(Base, "data"), "2026-02-15");
        Assert.Empty(result["04_possible_duplicates"]);   // the repeat arrived on 16 February
        Assert.Empty(result["05_unmatched_payments"]);
    }

    [Fact]
    public void Installment_is_not_overdue_on_its_due_date() =>
        Assert.DoesNotContain(Run(Path.Combine(Base, "data"), "2026-03-15")["01_overdue"],
            r => r[0] == "MTR-000001");

    [Theory]
    [InlineData("BNK-1,MTR-1,1,2026-01-10,abc", "amount")]
    [InlineData("BNK-1,MTR-1,1,10.01.2026,50.00", "paid_on")]
    [InlineData("BNK-1,MTR-1,1,2026-01-10", "expected 5 fields")]
    public void Bad_line_is_reported_with_its_number(string line, string expected)
    {
        File.WriteAllText(Path.Combine(_folder, "policies.csv"), "policy_number,customer_name\nMTR-1,Test\n");
        File.WriteAllText(Path.Combine(_folder, "installments.csv"),
            "policy_number,installment_no,due_date,amount\nMTR-1,1,2026-01-10,50.00\n");
        File.WriteAllText(Path.Combine(_folder, "payments.csv"),
            "bank_reference,policy_number,installment_no,paid_on,amount\n" + line + "\n");

        var error = Assert.Throws<InvalidDataException>(() => Run(_folder, "2026-01-31"));
        Assert.Contains("payments.csv, line 2", error.Message);
        Assert.Contains(expected, error.Message);
    }
}
