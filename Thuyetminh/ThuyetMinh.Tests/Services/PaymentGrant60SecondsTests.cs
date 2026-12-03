using System;
using System.Threading.Tasks;
using ThuyetMinh.Business.Services;
using ThuyetMinh.Data.Models;
using ThuyetMinh.Data.Repositories;
using Xunit;

namespace ThuyetMinh.Tests.Services;

public sealed class PaymentGrant60SecondsTests
{
    private sealed class FakeRepository : IPaymentOrderRepository
    {
        public Task<PaymentOrder> CreateAsync(PaymentOrder order)
            => Task.FromResult(order);

        public Task<PaymentOrder?> GetByOrderCodeAsync(string code)
            => Task.FromResult<PaymentOrder?>(null);
    }

    [Fact]
    public async Task NewQrOrder_Grants60Seconds_AndCosts20000Vnd()
    {
        var service = new PaymentService(new FakeRepository());

        var order = await service.CreateOrderAsync(1);

        Assert.Equal(60L, order.GrantedSeconds);
        Assert.Equal(20000L, order.AmountVnd);
        Assert.Equal(PaymentStatus.Pending, order.Status);
    }
}