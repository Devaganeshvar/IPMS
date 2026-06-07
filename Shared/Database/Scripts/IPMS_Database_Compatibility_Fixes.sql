/*
    IPMS database compatibility fixes
    Target database: InsuranceDB

    Purpose:
    - Align loaded SQL objects with the IPMS C# application.
    - Preserve existing business workflows.
    - Keep script idempotent where possible.

    Run in SQL Server Management Studio against the Devaganeshvar server.
*/

USE InsuranceDB;
GO

IF SCHEMA_ID(N'IMPS') IS NULL
    EXEC(N'CREATE SCHEMA IMPS');
GO

/* -------------------------------------------------------------------------
   QUOTATION status compatibility

   The application and stored procedures use:
   Pending, Issued, Expired, Rejected

   Some loaded data/scripts changed this to:
   Active, Converted, Expired, Rejected
------------------------------------------------------------------------- */
IF OBJECT_ID(N'IMPS.QUOTATION', N'U') IS NOT NULL
BEGIN
    IF EXISTS (
        SELECT 1
        FROM sys.check_constraints cc
        JOIN sys.tables t ON t.object_id = cc.parent_object_id
        JOIN sys.schemas s ON s.schema_id = t.schema_id
        WHERE s.name = N'IMPS'
          AND t.name = N'QUOTATION'
          AND cc.name = N'CHK_QT_status'
    )
        ALTER TABLE IMPS.QUOTATION DROP CONSTRAINT CHK_QT_status;

    UPDATE IMPS.QUOTATION SET status = N'Pending' WHERE status = N'Active';
    UPDATE IMPS.QUOTATION SET status = N'Issued'  WHERE status = N'Converted';

    ALTER TABLE IMPS.QUOTATION ADD CONSTRAINT CHK_QT_status CHECK
    (
        status IN (N'Pending', N'Issued', N'Expired', N'Rejected')
    );
END;
GO

/* -------------------------------------------------------------------------
   Policy issue compatibility wrapper

   Current canonical procedure: IMPS.usp_CreatePolicy
   Older/newer app references may call: IMPS.usp_IssuePolicy
------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE IMPS.usp_IssuePolicy
    @quotationID INT,
    @officerID   INT,
    @startDate   DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Tenure INT;
    SELECT @Tenure = tenure
    FROM IMPS.QUOTATION
    WHERE quotationID = @quotationID;

    IF @Tenure IS NULL
        RAISERROR('Quotation not found.', 16, 1);

    DECLARE @EndDate DATE = DATEADD(YEAR, @Tenure, @startDate);

    EXEC IMPS.usp_CreatePolicy
        @quotationID = @quotationID,
        @officerID   = @officerID,
        @startDate   = @startDate,
        @endDate     = @EndDate;
END;
GO

/* -------------------------------------------------------------------------
   Premium payment compatibility wrapper

   Current canonical tables/procedure:
   - IMPS.PREMIUM
   - IMPS.PAYMENT
   - IMPS.usp_PayPremium

   Older/newer app references may call:
   - IMPS.usp_RecordPremiumPayment
------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE IMPS.usp_RecordPremiumPayment
    @policyID       INT,
    @amount         DECIMAL(15,2),
    @paymentMode    NVARCHAR(50),
    @transactionRef NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @PremiumID INT;
    SELECT TOP 1 @PremiumID = premiumID
    FROM IMPS.PREMIUM
    WHERE policyID = @policyID
      AND status IN (N'Due', N'Overdue')
    ORDER BY dueDate;

    IF @PremiumID IS NULL
        RAISERROR('No due or overdue premium found for this policy.', 16, 1);

    EXEC IMPS.usp_PayPremium
        @policyID      = @policyID,
        @premiumID     = @PremiumID,
        @amount        = @amount,
        @mode          = @paymentMode,
        @transactionID = @transactionRef,
        @receiptPath   = NULL;

    SELECT TOP 1 paymentID
    FROM IMPS.PAYMENT
    WHERE policyID = @policyID
      AND (@transactionRef IS NULL OR transactionID = @transactionRef)
    ORDER BY paymentID DESC;
END;
GO

/* -------------------------------------------------------------------------
   Claim settlement compatibility

   Canonical procedure IMPS.usp_SettleClaim accepts @claimID, @officerID.
   The app updates netPayable before calling the procedure.
------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE IMPS.usp_SettleClaim
    @claimID   INT,
    @officerID INT
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        DECLARE @ClaimStatus NVARCHAR(30);
        SELECT @ClaimStatus = status
        FROM IMPS.CLAIM
        WHERE claimID = @claimID;

        IF @ClaimStatus IS NULL
            RAISERROR('Claim not found.', 16, 1);

        IF @ClaimStatus <> N'Approved'
            RAISERROR('Only Approved claims can be settled.', 16, 1);

        BEGIN TRANSACTION;
            UPDATE IMPS.CLAIM
            SET status = N'Settled',
                settledAt = GETDATE()
            WHERE claimID = @claimID;

            INSERT INTO IMPS.AUDIT_LOG
                (entityType, entityID, actor, action, oldValue, newValue)
            VALUES
                (N'CLAIM', @claimID, N'Officer:' + CAST(@officerID AS NVARCHAR(20)),
                 N'UPDATE', N'Approved', N'Settled');
        COMMIT TRANSACTION;

        SELECT N'Claim settled.' AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

/* -------------------------------------------------------------------------
   Verification queries
------------------------------------------------------------------------- */
SELECT
    DB_NAME() AS databaseName,
    OBJECT_ID(N'IMPS.usp_IssuePolicy', N'P') AS issuePolicyProcedureId,
    OBJECT_ID(N'IMPS.usp_RecordPremiumPayment', N'P') AS recordPremiumProcedureId,
    OBJECT_ID(N'IMPS.PAYMENT', N'U') AS paymentTableId,
    OBJECT_ID(N'IMPS.PREMIUM', N'U') AS premiumTableId,
    OBJECT_ID(N'IMPS.NOMINEE', N'U') AS nomineeTableId;

SELECT status, COUNT(*) AS [rowCount]
FROM IMPS.QUOTATION
GROUP BY status
ORDER BY status;
GO
