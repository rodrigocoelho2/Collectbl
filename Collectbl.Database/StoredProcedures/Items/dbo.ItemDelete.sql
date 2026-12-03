/*
    ItemDelete
    Takes an item off an account's shelf or wishlist. Returns 1, or 0 when it isn't the account's. The product stays
    (with its price history) for anyone else who has it, or adds it again.
*/
CREATE PROCEDURE [dbo].[ItemDelete]
    @UserUniqueID UNIQUEIDENTIFIER,
    @ItemID       BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE i
    FROM [dbo].[Item] i
    INNER JOIN [dbo].[User] u ON u.[UserID] = i.[UserID]
    WHERE i.[ItemID] = @ItemID AND u.[UserUniqueID] = @UserUniqueID;

    SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END;
END
