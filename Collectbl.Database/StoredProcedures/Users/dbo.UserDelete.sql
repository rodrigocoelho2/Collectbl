/*
    UserDelete
    Deletes an account. Its items and its days of value go with it through the cascading foreign keys; the products
    stay (other accounts may own them too).
*/
CREATE PROCEDURE [dbo].[UserDelete]
    @UserUniqueID UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM [dbo].[User]
    WHERE [UserUniqueID] = @UserUniqueID;
END
