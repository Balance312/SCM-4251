
using InventoryService.Services;

var builder = WebApplication.CreateBuilder(args);

// Register REST controllers and OpenAPI.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Register the gRPC server.
builder.Services.AddGrpc();

var app = builder.Build();

// Configure OpenAPI.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Configure HTTP pipeline.
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseAuthorization();

// Map REST controllers.
app.MapControllers();

// Map Inventory gRPC service.
app.MapGrpcService<InventoryGrpcServer>();

app.Run();
