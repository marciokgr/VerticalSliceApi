using Carter;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using VerticalSliceApi.Api.Common.Behaviors;
using VerticalSliceApi.Api.Common.Database;
using VerticalSliceApi.Api.Common.Exceptions;
using VerticalSliceApi.Api.Features.Products.Domain;

var builder = WebApplication.CreateBuilder(args);
var assembly = typeof(Program).Assembly;

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCarter();

builder.Services.AddMediatR(config =>
{
    config.RegisterServicesFromAssembly(assembly);
    config.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

builder.Services.AddValidatorsFromAssembly(assembly);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("VerticalSliceApi"));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Vertical Slice API v1");
        options.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();

app.MapCarter();

SeedData(app);

app.Run();

static void SeedData(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (db.Products.Any())
    {
        return;
    }

    db.Products.AddRange(
        Product.Create("Teclado Mec\u00e2nico", "Teclado mec\u00e2nico RGB switch blue", 350.00m, 10),
        Product.Create("Mouse Gamer", "Mouse \u00f3ptico 16000 DPI", 220.00m, 25),
        Product.Create("Monitor 27\"", "Monitor IPS 27\" 144Hz", 1800.00m, 5));

    db.SaveChanges();
}

public partial class Program;
