using VerticalSliceApi.Api.Common.Results;

namespace VerticalSliceApi.Api.Features.Products.Shared;

public static class ProductErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound(
            "Product.NotFound",
            $"Produto com id '{id}' n\u00e3o foi encontrado.");

    public static readonly Error NameAlreadyExists =
        Error.Conflict(
            "Product.NameAlreadyExists",
            "J\u00e1 existe um produto cadastrado com esse nome.");
}
