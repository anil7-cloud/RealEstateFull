using Iyzipay.Model;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public static class IyzicoInitializeResponseValidator
{
    internal static bool Verify(
        CheckoutFormInitialize? response,
        string? expectedConversationId,
        string? secretKey)
    {
        if (response is null ||
            response.Status != "success" ||
            string.IsNullOrWhiteSpace(expectedConversationId) ||
            expectedConversationId.Length > 128 ||
            string.IsNullOrWhiteSpace(response.ConversationId) ||
            string.IsNullOrWhiteSpace(response.Token) ||
            response.Token.Length > 512)
        {
            return false;
        }

        if (!string.Equals(
                expectedConversationId,
                response.ConversationId,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (response.ConversationId.Contains(':') ||
            response.Token.Contains(':') ||
            response.ConversationId.Any(char.IsControl) ||
            response.Token.Any(char.IsControl) ||
            response.Token.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var signedContent =
            response.ConversationId + ":" + response.Token;

        return IyzicoSignatureValidator.Verify(
            secretKey,
            response.Signature,
            signedContent);
    }
}
