-- Underpaid: some money arrived, but less than the installment.
SELECT i.policy_number, i.installment_no, i.amount AS billed,
       ROUND(SUM(pay.amount), 2) AS paid,
       ROUND(i.amount - SUM(pay.amount), 2) AS missing
FROM installments i
JOIN payments pay
  ON pay.policy_number = i.policy_number
 AND pay.installment_no = i.installment_no
 AND pay.paid_on <= @asOf
GROUP BY i.policy_number, i.installment_no, i.amount
HAVING ROUND(SUM(pay.amount), 2) < i.amount
ORDER BY i.policy_number, i.installment_no;
