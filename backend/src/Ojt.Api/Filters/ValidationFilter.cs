using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Ojt.Api.Filters;

/// <summary>
/// Chạy FluentValidation cho mọi tham số action có validator được đăng ký.
/// Lỗi được ném dưới dạng ValidationException → middleware trả 422.
/// </summary>
public class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _services;

    public ValidationFilter(IServiceProvider services)
    {
        _services = services;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());

            if (_services.GetService(validatorType) is not IValidator validator) continue;

            var validationContext = new ValidationContext<object>(argument);
            var ketQua = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);

            if (!ketQua.IsValid)
                throw new ValidationException(ketQua.Errors);
        }

        await next();
    }
}
