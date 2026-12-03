/*
    ProductSetQuery
    Sets the words the price guide searches for a product (NULL: back to the words worked out from its name).
*/
CREATE PROCEDURE [dbo].[ProductSetQuery]
    @ProductID   INT,
    @SearchQuery NVARCHAR (200)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [dbo].[Product]
    SET [SearchQuery] = NULLIF(LTRIM(RTRIM(@SearchQuery)), N'')
    WHERE [ProductID] = @ProductID;
END
