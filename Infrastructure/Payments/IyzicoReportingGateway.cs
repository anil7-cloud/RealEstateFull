using Iyzipay.Model.V2.Transaction;
using Iyzipay.Request.V2;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public sealed class IyzicoReportingGateway
    : IIyzicoReportingGateway
{
    private readonly IyzicoOptionsFactory _optionsFactory;

    public IyzicoReportingGateway(
        IyzicoOptionsFactory optionsFactory)
    {
        ArgumentNullException.ThrowIfNull(optionsFactory);

        _optionsFactory = optionsFactory;
    }

    public TransactionDetail RetrieveDetail(
        RetrieveTransactionDetailRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var options = _optionsFactory.Create();

        return TransactionDetail.Retrieve(
            request,
            options);
    }

    public TransactionReport RetrieveReport(
        RetrieveTransactionReportRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var options = _optionsFactory.Create();

        return TransactionReport.Retrieve(
            request,
            options);
    }
}
