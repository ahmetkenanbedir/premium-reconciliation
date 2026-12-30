-- Possible duplicate: a payment repeats an earlier one (same policy, installment and amount).
-- ROW_NUMBER gives the first payment 1, so everything above 1 is a repeat.
WITH numbered AS (
    SELECT bank_reference, policy_number, installment_no, paid_on, amount,
           ROW_NUMBER() OVER (
               PARTITION BY policy_number, installment_no, amount
               ORDER BY paid_on, bank_reference) AS repeat_no
    FROM payments
    WHERE paid_on <= @asOf
)
SELECT bank_reference, policy_number, installment_no, paid_on, amount
FROM numbered
WHERE repeat_no > 1
ORDER BY policy_number, installment_no, paid_on, bank_reference;
