using Afrishop.Payments.Gateways;

namespace Afrishop.Payments.Models;

/// <summary>
///     What the buyer submits on the payment page.
/// </summary>
public class PayFormModel
{
    public PaymentChannel Channel { get; set; }
    public string? Operator { get; set; }
    public string? Phone { get; set; }
}

public class PayModel
{
    public string Gateway { get; set; } = null!;
    public string GatewayName { get; set; } = null!;
    public Guid OrderGuid { get; set; }
    public string OrderCode { get; set; } = null!;
    public string AmountText { get; set; } = null!;
    public IReadOnlyList<PaymentChannelOption> Channels { get; set; } = [];
    public PaymentChannel SelectedChannel { get; set; }
    public string? SelectedOperator { get; set; }
    public string? Phone { get; set; }
    public string? Error { get; set; }
}

public class WaitingModel
{
    public string Gateway { get; set; } = null!;
    public string GatewayName { get; set; } = null!;
    public string AttemptId { get; set; } = null!;
    public Guid OrderGuid { get; set; }
    public string OrderCode { get; set; } = null!;
    public string AmountText { get; set; } = null!;
    public PaymentChannel Channel { get; set; }
    public string? PhoneMasked { get; set; }
    public GatewayPaymentStatus Status { get; set; }
    public string? FailureReason { get; set; }
}

public class WidgetModel
{
    public string Gateway { get; set; } = null!;
    public string GatewayName { get; set; } = null!;
    public string AttemptId { get; set; } = null!;
    public Guid OrderGuid { get; set; }
    public string OrderCode { get; set; } = null!;
    public string AmountText { get; set; } = null!;
    public ClientWidget Widget { get; set; } = null!;
}
