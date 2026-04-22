using Carter;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using VerticalSliceApi.Api.Common.Database;
using VerticalSliceApi.Api.Common.Results;
using VerticalSliceApi.Api.Features.Products.Shared;

namespace VerticalSliceApi.Api.Features.Products.GetProductById;

public static class GetProductById
{
    public sealed record Query(Guid Id) : IRequest<Result<ProductResponse>>;

    internal sealed class Handler(AppDbContext dbContext) : IRequestHandler<Query, Result<ProductResponse>>
    {
        public async Task<Result<ProductResponse>> Handle(Query request, CancellationToken cancellationToken)
        {
            var product = await dbContext.Products
                .AsNoTracking()
                .Where(p => p.Id == request.Id)
                .Select(p => new ProductResponse(
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Price,
                    p.StockQuantity,
                    p.CreatedAt,
                    p.UpdatedAt))
                .FirstOrDefaultAsync(cancellationToken);

            return product is null
                ? ProductErrors.NotFound(request.Id)
                : product;
        }
    }

    public sealed class Endpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/products/{id:guid}", async (Guid id, ISender sender) =>
            {
                var result = await sender.Send(new Query(id));

                return result.IsSuccess
                    ? Microsoft.AspNetCore.Http.Results.Ok(result.Value)
                    : result.ToProblemDetails();
            })
            .WithName("GetProductById")
            .WithTags("Products")
            .WithSummary("Obt\u00e9m um produto pelo id")
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
        }
    }
}
