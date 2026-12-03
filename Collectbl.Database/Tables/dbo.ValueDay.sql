CREATE TABLE [dbo].[ValueDay]
(
    [UserID] BIGINT          NOT NULL,
    [Day]    DATE            NOT NULL,
    [Value]  DECIMAL (11, 2) NOT NULL,
    [Paid]   DECIMAL (11, 2) NOT NULL,
    [Items]  INT             NOT NULL,
    CONSTRAINT [PK_ValueDay] PRIMARY KEY CLUSTERED ([UserID] ASC, [Day] ASC),
    CONSTRAINT [FK_ValueDay_User] FOREIGN KEY ([UserID]) REFERENCES [dbo].[User] ([UserID]) ON DELETE CASCADE
);
GO

EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'What an account''s collection was worth each day (owned items only), what had been paid for it and how many items there were: the chart on Home. Written by the daily job and again whenever the collection changes (the day''s last figure wins).',
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'ValueDay';
