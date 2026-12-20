using CollectionService.Configuration;
using CollectionService.Data;
using CollectionService.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<CollectionDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("CollectionDatabase")
    )
);

builder.Services.AddControllers().AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.SnakeCaseLower;
        
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter(
                System.Text.Json.JsonNamingPolicy.SnakeCaseLower
            )
        );
    });

builder.Services.Configure<UserServiceOptions>(
    builder.Configuration.GetSection("UserService")
);
builder.Services.Configure<InternalServiceOptions>(
    builder.Configuration.GetSection("InternalService")
);
builder.Services.Configure<CatalogServiceOptions>(
    builder.Configuration.GetSection("CatalogService")
);

builder.Services.AddHttpClient<ICatalogServiceClient, CatalogServiceClient>();
builder.Services.AddHttpClient<IUserServiceClient, UserServiceClient>();
builder.Services.AddHttpClient<IUserAccessClient, UserAccessClient>();
builder.Services.AddScoped<CollectionStore>();
builder.Services.AddScoped<CollectionQueryService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<CollectionDbContext>();

    await dbContext.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();
app.MapControllers();

app.Run();

