# Vertical Slice API (C# / .NET 10)

Exemplo de API em C# utilizando **Vertical Slice Architecture (VSA)** proposta por Jimmy Bogard. A ideia central é organizar o código **por feature** (fatia vertical) em vez de organizar por camadas técnicas (Controllers / Services / Repositories). Cada slice contém *tudo o que é necessário* para atender a um caso de uso: request/response, validação, regra de negócio, acesso a dados e endpoint HTTP.

## Stack

- **.NET 10** + Minimal APIs
- **[Carter](https://github.com/CarterCommunity/Carter)** — descoberta automática de endpoints
- **[MediatR](https://github.com/jbogard/MediatR)** — mediator para CQRS (Commands / Queries)
- **[FluentValidation](https://docs.fluentvalidation.net/)** — validação declarativa
- **Entity Framework Core** (provedor `InMemory`, trocável por SQL Server/Postgres)
- **Swashbuckle** — Swagger / OpenAPI
- **Result pattern** para tratamento de erros previsíveis
- **`IExceptionHandler`** global mapeando exceções para `ProblemDetails` (RFC 7807)

## Estrutura de pastas

```
src/VerticalSliceApi.Api/
├── Program.cs                         # composition root
├── Common/                            # componentes cross-cutting (tudo que é compartilhado)
│   ├── Behaviors/
│   │   └── ValidationBehavior.cs      # pipeline MediatR que roda os validators
│   ├── Database/
│   │   └── AppDbContext.cs
│   ├── Exceptions/
│   │   ├── GlobalExceptionHandler.cs  # IExceptionHandler -> ProblemDetails
│   │   └── ValidationAppException.cs
│   └── Results/
│       ├── Error.cs                   # Error tipado (Validation/NotFound/Conflict/Failure)
│       ├── Result.cs                  # Result pattern
│       └── ResultExtensions.cs        # Result -> IResult (ProblemDetails)
└── Features/
    └── Products/                      # cada feature é uma "fatia vertical"
        ├── Domain/
        │   ├── Product.cs
        │   └── ProductConfiguration.cs
        ├── Shared/                    # contratos públicos da feature (response/errors)
        │   ├── ProductErrors.cs
        │   └── ProductResponse.cs
        ├── CreateProduct/
        │   └── CreateProduct.cs       # Command + Validator + Handler + Endpoint
        ├── GetProductById/
        │   └── GetProductById.cs      # Query + Handler + Endpoint
        ├── GetProducts/
        │   └── GetProducts.cs         # Query paginada
        ├── UpdateProduct/
        │   └── UpdateProduct.cs
        └── DeleteProduct/
            └── DeleteProduct.cs
```

## Anatomia de uma slice

Um arquivo contém todos os artefatos do caso de uso, evitando saltos entre múltiplas pastas. Exemplo simplificado de `CreateProduct/CreateProduct.cs`:

```csharp
public static class CreateProduct
{
    public sealed record Command(string Name, string Description, decimal Price, int StockQuantity)
        : IRequest<Result<ProductResponse>>;

    public sealed class Validator : AbstractValidator<Command> { /* ... regras ... */ }

    internal sealed class Handler(AppDbContext db) : IRequestHandler<Command, Result<ProductResponse>>
    {
        public async Task<Result<ProductResponse>> Handle(Command request, CancellationToken ct)
        {
            // regra de negócio + persistência
        }
    }

    public sealed class Endpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app) =>
            app.MapPost("/api/products", async (Command cmd, ISender sender) =>
            {
                var result = await sender.Send(cmd);
                return result.IsSuccess
                    ? Results.Created($"/api/products/{result.Value.Id}", result.Value)
                    : result.ToProblemDetails();
            });
    }
}
```

Vantagens da abordagem:

- **Alta coesão** — tudo que muda junto fica junto.
- **Baixo acoplamento entre slices** — uma feature não depende de outra; dá para remover uma slice sem impacto.
- **Facilidade para testar** — cada Handler é uma classe isolada com dependências claras.
- **Menos abstrações desnecessárias** — nada de Repository/Service genérico que só encaminha chamadas.

## Endpoints disponíveis

| Método  | Rota                       | Descrição                                    |
|---------|----------------------------|------------------------------------------------|
| `GET`    | `/api/products`            | Lista paginada (`?search=&page=&pageSize=`)    |
| `GET`    | `/api/products/{id}`       | Busca por id                                   |
| `POST`   | `/api/products`            | Cria produto (retorna `201 Created`)           |
| `PUT`    | `/api/products/{id}`       | Atualiza                                       |
| `DELETE` | `/api/products/{id}`       | Remove (retorna `204 No Content`)              |

Erros seguem o padrão `ProblemDetails` (RFC 7807). Exemplos:

- `400 Bad Request` — falha de validação (FluentValidation)
- `404 Not Found` — produto inexistente
- `409 Conflict` — nome duplicado

## Executando

```bash
cd src/VerticalSliceApi.Api
dotnet run
```

A aplicação inicializa o banco em memória com 3 produtos de exemplo e expõe o Swagger UI em `http://localhost:<porta>/` (raiz).

Confira `VerticalSliceApi.Api.http` para exemplos prontos de chamadas HTTP.

## Exemplo de request

```bash
curl -X POST http://localhost:5256/api/products \
     -H "Content-Type: application/json" \
     -d '{
           "name": "Headset Gamer",
           "description": "Headset 7.1 surround",
           "price": 450.00,
           "stockQuantity": 15
         }'
```

Resposta `201 Created`:

```json
{
  "id": "af921538-85e5-4dbe-a8c1-954df580b775",
  "name": "Headset Gamer",
  "description": "Headset 7.1 surround",
  "price": 450.00,
  "stockQuantity": 15,
  "createdAt": "2026-04-22T12:25:12Z",
  "updatedAt": null
}
```

## Trocando o banco de dados

O projeto usa `UseInMemoryDatabase` para simplificar o setup. Para usar SQL Server/Postgres, basta:

1. Adicionar o pacote do provedor (ex: `Microsoft.EntityFrameworkCore.SqlServer`).
2. Ajustar o `AddDbContext` em `Program.cs`:

   ```csharp
   builder.Services.AddDbContext<AppDbContext>(options =>
       options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
   ```

3. Descomentar `ToTable("Products")` em `ProductConfiguration.cs` e gerar migrations com `dotnet ef migrations add InitialCreate`.

## Como adicionar uma nova feature

1. Crie uma pasta em `Features/<Contexto>/<NomeDaAction>/`.
2. Crie um arquivo com o `Command`/`Query`, `Validator`, `Handler` e `Endpoint` (ICarterModule).
3. Pronto — MediatR, FluentValidation e Carter descobrem automaticamente pelo registro por assembly em `Program.cs`.
