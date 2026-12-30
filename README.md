# Premium Reconciliation

Compares insurance installments with the payments in a bank file, and lists what does not match. It helps answer support questions such as "Why was this customer charged twice?" or "Which installments are still open?"

This is a portfolio project. All customers and payments are invented.

## Checks

Each check is one SQL file in [`sql/checks`](sql/checks).

| Check | Finds | Usual next step |
|---|---|---|
| Overdue | Due date passed, nothing paid | Remind the customer |
| Underpaid | Less money than billed | Ask for the missing part |
| Overpaid | More money than billed | Look for a duplicate, then refund or credit |
| Possible duplicates | Same policy, installment and amount again | Confirm with the bank reference before refunding |
| Unmatched payments | No installment for this payment | Look for a wrong policy number |

One payment can appear in two checks. A duplicate can also make the installment overpaid.

## Run it

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```
dotnet run --project src/PremiumReconciliation -- 2026-03-31
```

Part of the output for the sample data:

```
02_underpaid: 1 found
  policy_number  installment_no  billed  paid    missing
  MTR-000002     2               250.00  200.00  50.00

04_possible_duplicates: 1 found
  bank_reference  policy_number  installment_no  paid_on     amount
  BNK-1003        MTR-000001     2               2026-02-16  100.10
```

To use other files, pass a folder that contains `policies.csv`, `installments.csv` and `payments.csv`:

```
dotnet run --project src/PremiumReconciliation -- 2026-03-31 C:\my-data
```

Run the tests:

```
dotnet test
```

## How it works

1. The program loads the three CSV files into an in-memory SQLite database.
2. It runs every file in `sql/checks` with the report date as a parameter.
3. It prints the findings. It never changes the input files.

The queries avoid SQLite-only syntax, but they have been tested on SQLite only. To try one in SQL Server, put `DECLARE @asOf DATE = '2026-03-31';` above it.

## Limits

One currency, and CSV values cannot contain commas.

Developed with the help of AI-assisted coding tools.
