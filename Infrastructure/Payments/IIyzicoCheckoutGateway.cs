using Iyzipay.Model;
using Iyzipay.Request;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public interface IIyzicoCheckoutGateway
{
    Task<CheckoutFormInitialize> InitializeAsync(
        CreateCheckoutFormInitializeRequest request);

    Task<CheckoutForm> RetrieveAsync(
        RetrieveCheckoutFormRequest request);
}
