using Carter;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using VerticalSliceApi.Api.Common.Database;
using VerticalSliceApi.Api.Common.Results;
using VerticalSliceApi.Api.Features.Products.Domain;
using VerticalSliceApi.Api.Features.Products.Shared;

namespace VerticalSliceApi.Api.Features.Products.CreateProduct;

/// <summary>
/// Slice vertical completa da feature "Criar Produto".
/// Cont\u00e9m o Command, seu Validator, o Handler e o Endpoint HTTP.
/// </summary>
public static class CreateProduct
{
    public sealed record Command(
        string Name,
        string Description,
        decimal Price,
        int StockQuantity) : IRequest<Result<ProductResponse>>;

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("O nome \u00e9 obrigat\u00f3rio.")
                .MaximumLength(100);

            RuleFor(x => x.Description)
                .MaximumLength(500);

            RuleFor(x => x.Price)
                .GreaterThan(0).WithMessage("O pre\u00e7o deve ser maior que zero.");

            RuleFor(x => x.StockQuantity)
                .GreaterThanOrEqualTo(0).WithMessage("O estoque n\u00e3o pode ser negativo.");
        }
    }

    internal sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result<ProductResponse>>
    {
        public async Task<Result<ProductResponse>> Handle(Command request, CancellationToken cancellationToken)
        {
            var nameInUse = await dbContext.Products
                .AnyAsync(p => p.Name == request.Name, cancellationToken);

            if (nameInUse)
            {
                return ProductErrors.NameAlreadyExists;
            }

            var product = Product.Create(
                request.Name,
                request.Description,
                request.Price,
                request.StockQuantity);

            dbContext.Products.Add(product);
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
            app.MapPost("/api/products", async (Command command, ISender sender) =>
            {
                var result = await sender.Send(command);

                return result.IsSuccess
                    ? Microsoft.AspNetCore.Http.Results.Created($"/api/products/{result.Value.Id}", result.Value)
                    : result.ToProblemDetails();
            })
            .WithName("CreateProduct")
            .WithTags("Products")
            .WithSummary("Cria um novo produto")
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);
        }
    }
}
