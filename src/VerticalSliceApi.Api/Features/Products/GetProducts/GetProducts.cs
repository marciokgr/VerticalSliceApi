using Carter;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using VerticalSliceApi.Api.Common.Database;
using VerticalSliceApi.Api.Common.Results;
using VerticalSliceApi.Api.Features.Products.Shared;

namespace VerticalSliceApi.Api.Features.Products.GetProducts;

public static class GetProducts
{
    public sealed record Query(string? Search, int Page = 1, int PageSize = 20)
        : IRequest<Result<PagedResult<ProductResponse>>>;

    public sealed record PagedResult<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalItems)
    {
        public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
    }

    internal sealed class Handler(AppDbContext dbContext)
        : IRequestHandler<Query, Result<PagedResult<ProductResponse>>>
    {
        public async Task<Result<PagedResult<ProductResponse>>> Handle(
            Query request,
            CancellationToken cancellationToken)
        {
            var page = request.Page < 1 ? 1 : request.Page;
            var pageSize = request.PageSize is < 1 or > 100 ? 20 : request.PageSize;

            var query = dbContext.Products.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(p => p.Name.Contains(term) || p.Description.Contains(term));
            }

            var totalItems = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductResponse(
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Price,
                    p.StockQuantity,
                    p.CreatedAt,
                    p.UpdatedAt))
                .ToListAsync(cancellationToken);

            return new PagedResult<ProductResponse>(items, page, pageSize, totalItems);
        }
    }

    public sealed class Endpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapGet("/api/products", async (
                string? search,
                int? page,
                int? pageSize,
                ISender sender) =>
            {
                var result = await sender.Send(new Query(search, page ?? 1, pageSize ?? 20));

                return result.IsSuccess
                    ? Microsoft.AspNetCore.Http.Results.Ok(result.Value)
                    : result.ToProblemDetails();
            })
            .WithName("GetProducts")
            .WithTags("Products")
            .WithSummary("Lista produtos com pagina\u00e7\u00e3o e filtro por nome/descri\u00e7\u00e3o")
            .Produces<PagedResult<ProductResponse>>(StatusCodes.Status200OK);
        }
    }
}
