CREATE TABLE policies (
    policy_number  VARCHAR(20)   NOT NULL PRIMARY KEY,
    customer_name  NVARCHAR(100) NOT NULL
);

CREATE TABLE installments (
    policy_number   VARCHAR(20)   NOT NULL REFERENCES policies (policy_number),
    installment_no  INT           NOT NULL,
    due_date        DATE          NOT NULL,
    amount          DECIMAL(12,2) NOT NULL,
    PRIMARY KEY (policy_number, installment_no)
);

-- No foreign key here on purpose: the bank file can contain wrong policy numbers,
-- and those rows must be reported, not refused.
CREATE TABLE payments (
    bank_reference  VARCHAR(40)   NOT NULL PRIMARY KEY,
    policy_number   VARCHAR(20)   NOT NULL,
    installment_no  INT           NOT NULL,
    paid_on         DATE          NOT NULL,
    amount          DECIMAL(12,2) NOT NULL
);
