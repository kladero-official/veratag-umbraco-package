using System.Security.Cryptography;
using System.Text;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Settings;
using Kladero.VeraTag.Umbraco.Storage;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class PushReceiveService(ConnectionState state, VeraTagRepositories snapshots, PushInstructionStore instructions, ConnectionResetService reset, RenderScriptCache renderers, PushApiConfigurationService push, MutationGate gate)
{
    public Task<PushReceiveResult> ReceiveAsync(string authorization, byte[] body, string origin, CancellationToken cancellationToken) => gate.RunAsync(async () =>
    {
        var secret = state.PushSecret;
        if (secret.Length == 0 || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(authorization[7..]), Encoding.UTF8.GetBytes(secret)))
            throw new VeraTagError(VeraTagErrorCode.UnauthorizedPushError, 401, "Invalid push API credential.", "request", "Authorization");
        var status = push.Status(origin + "/veratag/v1/push-api/receive");
        if (!WireValues.Bool(status.Properties["enabled"])) throw new VeraTagError(VeraTagErrorCode.PushDisabledError, 403, "Push API receiving is disabled.", "request", "Authorization");
        var envelope = VeraTagJsonDecoders.DecodePushEnvelope(body);
        try
        {
            if (envelope.Instruction is null) throw WireValues.Invalid("Unsupported push instruction: " + envelope.InstructionName + ".");
            if (envelope.Instruction == PushInstruction.ChannelDelete)
            {
                reset.ResetLocal(origin);
                return new PushReceiveResult(true, envelope.InstructionName, envelope.Reference, null, 200);
            }
            if (snapshots.ReadRaw() is { } current) snapshots.Replace(instructions.Apply(current, envelope), false);
            else if (envelope.Instruction != PushInstruction.WebContentDelete) throw WireValues.Invalid("Complete an initial pull before receiving updates.");
            snapshots.RecordReceipt(envelope.InstructionName, envelope.Reference, true, null);
            RecordStatus(status, true, null);
        }
        catch (VeraTagError error)
        {
            snapshots.RecordReceipt(envelope.InstructionName, envelope.Reference, false, error.SafeMessage);
            RecordStatus(status, false, error.SafeMessage);
            return new PushReceiveResult(false, envelope.InstructionName, envelope.Reference, error.SafeMessage, error.HttpStatus == 502 ? 400 : error.HttpStatus);
        }
        await renderers.ReconcileAsync(cancellationToken).ConfigureAwait(false);
        return new PushReceiveResult(true, envelope.InstructionName, envelope.Reference, null, 200);
    }, cancellationToken);

    private void RecordStatus(J.ObjectValue status, bool ok, string? message)
    {
        var values = WireValues.Copy(status);
        var now = new J.StringValue(DateTimeOffset.UtcNow.ToString("O"));
        values["lastPushAttemptAt"] = now;
        values["lastPushAttemptStatus"] = new J.StringValue(ok ? "SUCCESS" : "FAILURE");
        values["lastPushAttemptStatusMessage"] = message is null ? new J.NullValue() : new J.StringValue(message);
        if (ok)
        {
            values["lastSuccessfulPushAt"] = now;
            values["lastSuccessfulPushMessage"] = new J.StringValue("Push synchronization succeeded.");
        }
        state.SaveRaw("push-status", new J.ObjectValue(values));
    }
}
