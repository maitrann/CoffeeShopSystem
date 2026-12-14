-- QA data for the e2e tests. Safe to run many times. Only touches rows whose ids start with QA-.
-- Vouchers valid for the current month: supplier 1 and 2 ($2 off), Cafena ($10 over $100, $2 over $10).
SET NOCOUNT ON;
DECLARE @start date = DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1);
DECLARE @end date = EOMONTH(GETDATE());
DELETE FROM Voucher WHERE id LIKE 'QA-%';
INSERT INTO Voucher (id, condition, discount, usercreate, startDate, endDate, isActive, used) VALUES
  ('QA-S1', 20, 2, '1', @start, @end, 1, 0),
  ('QA-S2', 40, 2, '2', @start, @end, 1, 0),
  ('QA-C10', 100, 10, '0', @start, @end, 1, 0),
  ('QA-C2', 10, 2, '0', @start, @end, 1, 0);
