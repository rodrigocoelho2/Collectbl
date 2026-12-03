/*
    ItemSave
    Adds an item to an account (@ItemID NULL) or changes one of its items. Returns the item's id; 0 when the account
    doesn't exist or the item isn't the account's.
*/
CREATE PROCEDURE [dbo].[ItemSave]
    @UserUniqueID UNIQUEIDENTIFIER,
    @ItemID       BIGINT,
    @ProductID    INT,
    @Status       TINYINT,
    @HasItem      BIT,
    @HasBox       BIT,
    @HasManual    BIT,
    @HasExtras    BIT,
    @IsSealed     BIT,
    @Condition    TINYINT,
    @PaidPrice    DECIMAL (9, 2),
    @PaidOn       DATE,
    @BoughtFrom   NVARCHAR (80),
    @Location     NVARCHAR (80),
    @Notes        NVARCHAR (1000),
    @ManualValue  DECIMAL (9, 2),
    @TargetPrice  DECIMAL (9, 2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @UserID BIGINT = (SELECT [UserID] FROM [dbo].[User] WHERE [UserUniqueID] = @UserUniqueID);
    IF @UserID IS NULL
    BEGIN
        SELECT CAST(0 AS BIGINT);
        RETURN;
    END

    IF @ItemID IS NULL
    BEGIN
        INSERT INTO [dbo].[Item] ([UserID], [ProductID], [Status], [HasItem], [HasBox], [HasManual], [HasExtras], [IsSealed],
                                  [Condition], [PaidPrice], [PaidOn], [BoughtFrom], [Location], [Notes], [ManualValue], [TargetPrice])
        VALUES (@UserID, @ProductID, @Status, @HasItem, @HasBox, @HasManual, @HasExtras, @IsSealed,
                @Condition, @PaidPrice, @PaidOn, @BoughtFrom, @Location, @Notes, @ManualValue, @TargetPrice);

        SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
        RETURN;
    END

    UPDATE [dbo].[Item]
    SET [ProductID] = @ProductID,
        [Status] = @Status,
        [HasItem] = @HasItem,
        [HasBox] = @HasBox,
        [HasManual] = @HasManual,
        [HasExtras] = @HasExtras,
        [IsSealed] = @IsSealed,
        [Condition] = @Condition,
        [PaidPrice] = @PaidPrice,
        [PaidOn] = @PaidOn,
        [BoughtFrom] = @BoughtFrom,
        [Location] = @Location,
        [Notes] = @Notes,
        [ManualValue] = @ManualValue,
        [TargetPrice] = @TargetPrice,
        [UpdatedAt] = SYSUTCDATETIME()
    WHERE [ItemID] = @ItemID AND [UserID] = @UserID;

    SELECT CASE WHEN @@ROWCOUNT = 0 THEN CAST(0 AS BIGINT) ELSE @ItemID END;
END
