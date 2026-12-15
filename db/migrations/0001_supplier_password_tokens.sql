-- 0001: one-time links for shop accounts (set first password after approval, forgot password).
-- Forward-only. Safe to run twice. Not mapped in the EDMX: read/written with raw SQL in SupplierRepository.
-- Supplier.isActive is used as the shop status: 0 = pending approval, 1 = active, 2 = suspended, 3 = rejected.

IF OBJECT_ID('dbo.SupplierPasswordToken', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupplierPasswordToken (
        id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SupplierPasswordToken PRIMARY KEY,
        idSupplier  INT          NOT NULL CONSTRAINT FK_SupplierPasswordToken_Supplier REFERENCES dbo.Supplier(id),
        tokenHash   CHAR(64)     NOT NULL,           -- SHA-256 hex of the token; the token itself is never stored
        purpose     VARCHAR(10)  NOT NULL CONSTRAINT CK_SupplierPasswordToken_purpose CHECK (purpose IN ('setup', 'reset')),
        createdAt   DATETIME2(0) NOT NULL CONSTRAINT DF_SupplierPasswordToken_createdAt DEFAULT SYSUTCDATETIME(),
        expiresAt   DATETIME2(0) NOT NULL,
        usedAt      DATETIME2(0) NULL
    );
    CREATE UNIQUE INDEX UX_SupplierPasswordToken_tokenHash ON dbo.SupplierPasswordToken(tokenHash);
    CREATE INDEX IX_SupplierPasswordToken_idSupplier ON dbo.SupplierPasswordToken(idSupplier);
END
GO
