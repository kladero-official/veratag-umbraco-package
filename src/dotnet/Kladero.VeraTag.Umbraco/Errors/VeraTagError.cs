namespace Kladero.VeraTag.Umbraco.Errors;

public enum VeraTagErrorCode
{
    InvalidHostBootstrapError, InvalidAdminRequestError, InvalidPushEnvelopeError, InvalidPushInstructionError,
    UnauthorizedPushError, PushDisabledError, UnknownPushInstructionError,
    BackendTransportError, BackendProtocolError, BackendPayloadError, PersistenceError,
    RendererCacheError, VerificationTokenError, VerificationConflictError, HostSetupError,
}

public sealed class VeraTagError : Exception
{
    public VeraTagError(VeraTagErrorCode code, int httpStatus, string safeMessage, string causeCategory, string contextPath)
        : base(safeMessage)
    {
        Code = code;
        HttpStatus = httpStatus;
        SafeMessage = safeMessage;
        CauseCategory = causeCategory;
        ContextPath = contextPath;
    }
    public VeraTagErrorCode Code { get; }
    public int HttpStatus { get; }
    public string SafeMessage { get; }
    public string CauseCategory { get; }
    public string ContextPath { get; }
}
