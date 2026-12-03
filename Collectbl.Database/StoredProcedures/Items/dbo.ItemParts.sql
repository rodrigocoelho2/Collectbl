/*
    ItemParts
    Sets what a copy has (the thing itself, the box, the manual, the extras, still sealed). Returns 1, or 0 when the
    item isn't the account's.
*/
CREATE PROCEDURE [dbo].[ItemParts]
    @UserUniqueID UNIQUEIDENTIFIER,
    @ItemID       BIGINT,
    @HasItem      BIT,
    @HasBox       BIT,
    @HasManual    BIT,
    @HasExtras    BIT,
    @IsSealed     BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE i
    SET [HasItem] = @HasItem,
        [HasBox] = @HasBox,
        [HasManual] = @HasManual,
        [HasExtras] = @HasExtras,
        [IsSealed] = @IsSealed,
        [UpdatedAt] = SYSUTCDATETIME()
    FROM [dbo].[Item] i
    INNER JOIN [dbo].[User] u ON u.[UserID] = i.[UserID]
    WHERE i.[ItemID] = @ItemID AND u.[UserUniqueID] = @UserUniqueID;

    SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END;
END
