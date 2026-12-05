using Iyzipay.Model;
using Iyzipay.Request;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public sealed class IyzicoCheckoutGateway
    : IIyzicoCheckoutGateway
{
    private readonly IyzicoOptionsFactory _optionsFactory;

    public IyzicoCheckoutGateway(
        IyzicoOptionsFactory optionsFactory)
    {
        _optionsFactory = optionsFactory;
    }

    public async Task<CheckoutFormInitialize> InitializeAsync(
        CreateCheckoutFormInitializeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var options = _optionsFactory.Create();

        return await CheckoutFormInitialize.Create(
            request,
            options);
    }

    public async Task<CheckoutForm> RetrieveAsync(
        RetrieveCheckoutFormRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var options = _optionsFactory.Create();

        return await CheckoutForm.Retrieve(
            request,
            options);
    }
}
