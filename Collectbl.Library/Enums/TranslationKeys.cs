namespace Collectbl.Library.Enums;

/// <summary>
/// Keys of the user-facing messages. Use with <c>nameof(TranslationKeys.X)</c>, never a magic string.
/// </summary>
public enum TranslationKeys
{
    /// <summary>Generic title of a validation failure.</summary>
    ValidationProblems,

    /// <summary>A required field is empty.</summary>
    RequiredField,

    /// <summary>Another record already uses the value.</summary>
    AlreadyExists,

    /// <summary>The record does not exist.</summary>
    NoRecordsFound,

    /// <summary>A user name with characters or a length that is not allowed.</summary>
    UserNameInvalid,

    /// <summary>A password shorter than the minimum.</summary>
    PasswordTooShort,

    /// <summary>A password longer than the maximum.</summary>
    PasswordTooLong,

    /// <summary>Wrong user name or password (never says which).</summary>
    WrongCredentials,

    /// <summary>The current password typed to change it is wrong.</summary>
    WrongCurrentPassword,

    /// <summary>The last admin can't be deleted.</summary>
    LastAdmin,

    /// <summary>A number outside its range.</summary>
    OutOfRange,

    /// <summary>A text longer than allowed.</summary>
    TooLong,

    /// <summary>The game isn't in the catalog.</summary>
    GameNotFound,

    /// <summary>IGDB can't be reached.</summary>
    CatalogUnreachable,

    /// <summary>A colour theme that doesn't exist.</summary>
    AccentUnknown,

    /// <summary>No account is linked to that Discord account.</summary>
    DiscordNotLinked,

    /// <summary>That Discord account is linked to another account.</summary>
    DiscordTaken,

    /// <summary>Not a Discord account id.</summary>
    DiscordInvalid,

    /// <summary>Discord can't be unlinked from an account without a password.</summary>
    DiscordNeedsPassword,

    /// <summary>The item isn't in the account's collection.</summary>
    ItemNotFound,

    /// <summary>A platform that isn't on the list.</summary>
    PlatformUnknown,

    /// <summary>A price outside what makes sense.</summary>
    PriceInvalid,

    /// <summary>A date in the future.</summary>
    DayInFuture,

    /// <summary>The price guide is off (no eBay keys).</summary>
    PricesOff,

    /// <summary>eBay can't be reached or refused.</summary>
    PricesUnreachable,

    /// <summary>Not a barcode (EAN/UPC digits).</summary>
    BarcodeInvalid,

    /// <summary>The listing isn't kept any more.</summary>
    ListingNotFound,

    /// <summary>Photos are off (no Gemini key).</summary>
    AiOff,

    /// <summary>Every Gemini model is overloaded.</summary>
    AiBusy,

    /// <summary>Gemini refused or can't be reached.</summary>
    AiUnreachable,

    /// <summary>Not a photo, or too big.</summary>
    PhotoInvalid,
}
