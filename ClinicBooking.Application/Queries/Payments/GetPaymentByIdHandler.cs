using AutoMapper;
using MediatR;

public sealed class GetPaymentByIdHandler(
    IPaymentRepository paymentRepository,
    IMapper mapper) : IRequestHandler<GetPaymentByIdQuery, PaymentDto?>
{
    public async Task<PaymentDto?> Handle(
        GetPaymentByIdQuery request,
        CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(request.Id);
        return payment is null ? null : mapper.Map<PaymentDto>(payment);
    }
}
