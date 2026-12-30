-- Overdue: the due date has passed and nothing was paid.
SELECT i.policy_number, p.customer_name, i.installment_no, i.due_date, i.amount
FROM installments i
JOIN policies p ON p.policy_number = i.policy_number
WHERE i.due_date < @asOf
  AND NOT EXISTS (
      SELECT 1
      FROM payments pay
      WHERE pay.policy_number = i.policy_number
        AND pay.installment_no = i.installment_no
        AND pay.paid_on <= @asOf)
ORDER BY i.due_date, i.policy_number, i.installment_no;
