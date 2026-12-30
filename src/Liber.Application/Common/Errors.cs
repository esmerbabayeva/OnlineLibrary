namespace Liber.Application.Common;

public static class Errors
{
    public static class Auth
    {
        public static readonly Error EmailTaken = new("auth.email_taken", ErrorType.Conflict);
        public static readonly Error InvalidCredentials = new("auth.invalid_credentials", ErrorType.Unauthorized);
        public static readonly Error LockedOut = new("auth.locked_out", ErrorType.Forbidden);
        public static readonly Error Blocked = new("auth.account_blocked", ErrorType.Forbidden);
        public static readonly Error SessionExpired = new("auth.session_expired", ErrorType.Unauthorized);
        public static readonly Error ResetTokenInvalid = new("auth.reset_token_invalid", ErrorType.Validation);
        public static readonly Error WrongCurrentPassword = new("auth.wrong_current_password", ErrorType.Validation);
    }

    public static class Users
    {
        public static readonly Error NotFound = new("user.not_found", ErrorType.NotFound);
        public static readonly Error CannotModifySelf = new("user.cannot_modify_self", ErrorType.Conflict);
    }

    public static class Entities
    {
        public static readonly Error Changed = new("entity.changed", ErrorType.Conflict);
    }

    public static class Books
    {
        public static readonly Error NotFound = new("book.not_found", ErrorType.NotFound);
        public static readonly Error CategoryInvalid = new("book.category_invalid", ErrorType.Validation);
        public static readonly Error AuthorsInvalid = new("book.authors_invalid", ErrorType.Validation);
        public static readonly Error NotPending = new("book.not_pending", ErrorType.Conflict);
        public static readonly Error NotEditable = new("book.not_editable", ErrorType.Conflict);
        public static readonly Error NotPublished = new("book.not_published", ErrorType.Conflict);
        public static readonly Error NotHidden = new("book.not_hidden", ErrorType.Conflict);
        public static readonly Error CoverRequired = new("book.cover_required", ErrorType.Validation);
        public static readonly Error PageInvalid = new("book.page_invalid", ErrorType.Validation);
        public static readonly Error UploadLimitReached = new("book.upload_limit_reached", ErrorType.Conflict);
    }

    public static class Reviews
    {
        public static readonly Error NotFound = new("review.not_found", ErrorType.NotFound);
        public static readonly Error Hidden = new("review.hidden", ErrorType.Conflict);
    }

    public static class Notes
    {
        public static readonly Error NotFound = new("note.not_found", ErrorType.NotFound);
        public static readonly Error TooMany = new("note.too_many", ErrorType.Conflict);
    }

    public static class Collections
    {
        public static readonly Error NotFound = new("collection.not_found", ErrorType.NotFound);
        public static readonly Error TooMany = new("collection.too_many", ErrorType.Conflict);
        public static readonly Error Full = new("collection.full", ErrorType.Conflict);
    }

    public static class Reports
    {
        public static readonly Error NotFound = new("report.not_found", ErrorType.NotFound);
        public static readonly Error AlreadySent = new("report.already_sent", ErrorType.Conflict);
        public static readonly Error AlreadyClosed = new("report.already_closed", ErrorType.Conflict);
    }

    public static class Requests
    {
        public static readonly Error NotFound = new("request.not_found", ErrorType.NotFound);
        public static readonly Error AlreadySent = new("request.already_sent", ErrorType.Conflict);
        public static readonly Error AlreadyAnswered = new("request.already_answered", ErrorType.Conflict);
        public static readonly Error TooMany = new("request.limit_reached", ErrorType.Conflict);
    }

    public static class Authors
    {
        public static readonly Error NotFound = new("author.not_found", ErrorType.NotFound);
        public static readonly Error HasBooks = new("author.has_books", ErrorType.Conflict);
    }

    public static class Categories
    {
        public static readonly Error NotFound = new("category.not_found", ErrorType.NotFound);
        public static readonly Error NameTaken = new("category.name_taken", ErrorType.Conflict);
        public static readonly Error HasBooks = new("category.has_books", ErrorType.Conflict);
    }

    public static class Files
    {
        public static readonly Error ImageInvalid = new("file.image_invalid", ErrorType.Validation);
        public static readonly Error ImageTooLarge = new("file.image_too_large", ErrorType.Validation);
        public static readonly Error PdfRequired = new("file.pdf_required", ErrorType.Validation);
        public static readonly Error PdfTooLarge = new("file.pdf_too_large", ErrorType.Validation);
        public static readonly Error PdfInvalid = new("file.pdf_invalid", ErrorType.Validation);
        public static readonly Error PdfDamaged = new("file.pdf_damaged", ErrorType.Validation);
        public static readonly Error PdfEncrypted = new("file.pdf_encrypted", ErrorType.Validation);
        public static readonly Error PdfDuplicate = new("file.pdf_duplicate", ErrorType.Conflict);
        public static readonly Error NotFound = new("file.not_found", ErrorType.NotFound);
    }
}
