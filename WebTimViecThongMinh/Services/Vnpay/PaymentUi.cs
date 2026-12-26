using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebTimViecThongMinh.Services.Vnpay;

// The same setting controls Razor links and bookmarked payment pages. IPN stays independent.
public sealed class PaymentUi(IConfiguration config) : IResourceFilter
{
    public bool Enabled => config.GetValue<bool>("Vnpay:ShowPaymentUi");

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (!Enabled) context.Result = new NotFoundResult();
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
