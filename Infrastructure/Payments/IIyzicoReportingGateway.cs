using Iyzipay.Model.V2.Transaction;
using Iyzipay.Request.V2;

namespace REAL_ESTATE_CLEAN.Infrastructure.Payments;

public interface IIyzicoReportingGateway
{
    TransactionDetail RetrieveDetail(
        RetrieveTransactionDetailRequest request);

    TransactionReport RetrieveReport(
        RetrieveTransactionReportRequest request);
}
