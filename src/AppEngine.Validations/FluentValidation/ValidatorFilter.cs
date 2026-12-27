using System.Diagnostics;
using AppEngine.Validations.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace AppEngine.Validations.FluentValidation;

internal sealed class ValidatorFilter<TModel>(IValidator<TModel> validator, IOptions<ValidationOptions> options) : IEndpointFilter where TModel : class
{
    // Chiave di traduzione, la stessa di ErrorKeys.Validation in AppEngine.Results (nessuna dipendenza tra i due pacchetti)
    private const string DefaultTitleKey = "ERROR_VALIDATION";

    private readonly ValidationOptions validationOptions = options.Value;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (context.Arguments.FirstOrDefault(a => a?.GetType() == typeof(TModel)) is not TModel input)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, instance: context.HttpContext.Request.Path);
        }

        var validationResult = await validator.ValidateAsync(input, context.HttpContext.RequestAborted);

        if (validationResult.IsValid)
        {
            return await next(context);
        }

        var errors = validationResult.ToDictionary();

        var result = TypedResults.Problem(statusCode: StatusCodes.Status422UnprocessableEntity,
            instance: context.HttpContext.Request.Path,
            title: validationOptions.ValidationErrorTitleMessageFactory?.Invoke(context, errors) ?? DefaultTitleKey,
            extensions: new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier,
                ["errors"] = validationOptions.ErrorResponseFormat == ErrorResponseFormat.Default
                    ? errors : errors.SelectMany(e => e.Value.Select(m => new { Name = e.Key, Message = m })).ToArray()
            }
        );

        return result;
    }
}