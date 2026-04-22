using Carter;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using VerticalSliceApi.Api.Common.Database;
using VerticalSliceApi.Api.Common.Results;
using VerticalSliceApi.Api.Features.Products.Shared;

namespace VerticalSliceApi.Api.Features.Products.DeleteProduct;

public static class DeleteProduct
{
    public sealed record Command(Guid Id) : IRequest<Result>;

    internal sealed class Handler(AppDbContext dbContext) : IRequestHandler<Command, Result>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            var product = await dbContext.Products
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (product is null)
            {
                return Result.Failure(ProductErrors.NotFound(request.Id));
            }

            dbContext.Products.Remove(product);
            await dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
    }

    public sealed class Endpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapDelete("/api/products/{id:guid}", async (Guid id, ISender sender) =>
            {
                var result = await sender.Send(new Command(id));

                return result.IsSuccess
                    ? Microsoft.AspNetCore.Http.Results.NoContent()
                    : result.ToProblemDetails();
            })
            .WithName("DeleteProduct")
            .WithTags("Products")
            .WithSummary("Remove um produto pelo id")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        }
    }
}
