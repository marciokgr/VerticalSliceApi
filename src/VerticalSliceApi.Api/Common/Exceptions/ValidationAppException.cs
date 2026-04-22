using FluentValidation.Results;

namespace VerticalSliceApi.Api.Common.Exceptions;

public sealed class ValidationAppException : Exception
{
    public ValidationAppException(IEnumerable<ValidationFailure> failures)
        : base("Uma ou mais falhas de valida\u00e7\u00e3o ocorreram.")
    {
        Errors = failures
            .GroupBy(f => f.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).ToArray());
    }

    public IDictionary<string, string[]> Errors { get; }
}
