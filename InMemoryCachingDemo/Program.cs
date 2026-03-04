using InMemoryCachingDemo.Data;
using InMemoryCachingDemo.Repository;
using InMemoryCachingDemo.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register the ApplicationDbContext with SQL Server connection string
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


// Register in-memory caching service for caching data in RAM
builder.Services.AddMemoryCache();

//Register LocationRepository as a Scoped Service
builder.Services.AddScoped<LocationRepository>();

// Register the custom CacheManager as a Singleton
// because it should manage keys and cache entries globally within the application.
builder.Services.AddSingleton<CacheManager>();

// Add controllers and other necessary services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();