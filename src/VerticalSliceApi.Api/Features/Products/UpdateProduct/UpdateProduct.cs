using Carter;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using VerticalSliceApi.Api.Common.Database;
using VerticalSliceApi.Api.Common.Results;
using VerticalSliceApi.Api.Features.Products.Shared;

namespace VerticalSliceApi.Api.Features.Products.UpdateProduct;

public static class UpdateProduct
{
    public sealed record Command(
        Guid Id,
        string Name,
        string Description,
        decimal Price,
        int StockQuantity) : IRequest<Result<ProductResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Id).NotEmpty();
            RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
            RuleFor(x => x.Description).MaximumLength(500);
            RuleFor(x => x.Price).GreaterThan(0);
            RuleFor(x => x.StockQuantity).GreaterThanOrEqualTo(0);
        }
    }

    internal sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result<ProductResponse>>
    {
        public async Task<Result<ProductResponse>> Handle(Command request, CancellationToken cancellationToken)
        {
            var product = await dbContext.Products
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (product is null)
            {
                return ProductErrors.NotFound(request.Id);
            }

            var nameConflict = await dbContext.Products
                .AnyAsync(p => p.Name == request.Name && p.Id != request.Id, cancellationToken);

            if (nameConflict)
            {
                return ProductErrors.NameAlreadyExists;
            }

            product.Update(request.Name, request.Description, request.Price, request.StockQuantity);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new ProductResponse(
                product.Id,
                product.Name,
                product.Description,
                product.Price,
                product.StockQuantity,
                product.CreatedAt,
                product.UpdatedAt);
        }
    }

    public sealed class Endpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapPut("/api/products/{id:guid}", async (
                Guid id,
                UpdateProductRequest body,
                ISender sender) =>
            {
                var command = new Command(id, body.Name, body.Description, body.Price, body.StockQuantity);
                var result = await sender.Send(command);

                return result.IsSuccess
                    ? Microsoft.AspNetCore.Http.Results.Ok(result.Value)
                    : result.ToProblemDetails();
            })
            .WithName("UpdateProduct")
            .WithTags("Products")
            .WithSummary("Atualiza um produto existente")
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        }
    }

    public sealed record UpdateProductRequest(
        string Name,
        string Description,
        decimal Price,
        int StockQuantity);
}
