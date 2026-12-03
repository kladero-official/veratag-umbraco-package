using Kladero.VeraTag.Umbraco.Errors;
namespace Kladero.VeraTag.Umbraco.Api;

public static class ApiErrorResponse
{
    public static string Code(VeraTagError error) => error.Code switch
    {
        VeraTagErrorCode.UnauthorizedPushError => "veratag_push_api_unauthorized",
        VeraTagErrorCode.PushDisabledError => "veratag_push_api_disabled",
        VeraTagErrorCode.InvalidPushEnvelopeError => "veratag_push_api_invalid_payload",
        VeraTagErrorCode.InvalidPushInstructionError => "veratag_push_api_invalid_instruction",
        VeraTagErrorCode.VerificationTokenError => "veratag_invalid_verification_token",
        VeraTagErrorCode.VerificationConflictError => "veratag_verification_conflict",
        _ => "veratag_" + error.Code.ToString().ToLowerInvariant()
    };
}
