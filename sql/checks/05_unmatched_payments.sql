-- Unmatched: money arrived, but no installment has this policy and installment number.
SELECT pay.bank_reference, pay.policy_number, pay.installment_no, pay.paid_on, pay.amount
FROM payments pay
LEFT JOIN installments i
  ON i.policy_number = pay.policy_number
 AND i.installment_no = pay.installment_no
WHERE i.policy_number IS NULL
  AND pay.paid_on <= @asOf
ORDER BY pay.paid_on, pay.bank_reference;
