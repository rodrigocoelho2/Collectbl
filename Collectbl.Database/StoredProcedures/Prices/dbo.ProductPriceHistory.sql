/*
    ProductPriceHistory
    A product's price guide on every day it was checked since @From, oldest first.
*/
CREATE PROCEDURE [dbo].[ProductPriceHistory]
    @ProductID INT,
    @From      DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

    SELECT [Day], [Loose], [Complete], [Sealed]
    FROM [dbo].[ProductPriceDay]
    WHERE [ProductID] = @ProductID AND [Day] >= @From
    ORDER BY [Day];
END
