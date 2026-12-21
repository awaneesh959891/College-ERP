using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;
using ValidationException = CollegeERP.Application.Common.Exceptions.ValidationException;

namespace CollegeERP.Api.Filters;

public sealed class ValidationActionFilter(IServiceProvider serviceProvider) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        if (!context.ModelState.IsValid)
        {
            foreach (var (key, entry) in context.ModelState)
            {
                if (entry.Errors.Count > 0)
                {
                    errors[key] = entry.Errors
                        .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                        .ToList();
                }
            }
        }

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (serviceProvider.GetService(validatorType) is not IValidator validator)
            {
                continue;
            }

            var validationContext = new ValidationContext<object>(argument);
            var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);
            if (result.IsValid)
            {
                continue;
            }

            foreach (var failure in result.Errors)
            {
                var propertyName = string.IsNullOrWhiteSpace(failure.PropertyName)
                    ? "request"
                    : ToCamelCase(failure.PropertyName);

                if (!errors.TryGetValue(propertyName, out var list))
                {
                    list = [];
                    errors[propertyName] = list;
                }

                list.Add(failure.ErrorMessage);
            }
        }

        if (errors.Count > 0)
        {
            var normalized = errors.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.Distinct().ToArray(),
                StringComparer.Ordinal);

            throw new ValidationException(normalized);
        }

        await next();
    }

    private static string ToCamelCase(string value)
    {
        if (string.IsNullOrEmpty(value) || char.IsLower(value[0]))
        {
            return value;
        }

        return char.ToLowerInvariant(value[0]) + value[1..];
    }
}
