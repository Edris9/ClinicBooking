using MediatR;

public sealed record GetPaymentByIdQuery(int Id) : IRequest<PaymentDto?>;
