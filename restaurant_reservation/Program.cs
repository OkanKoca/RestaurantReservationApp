using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using restaurant_reservation.Data.Abstract;
using restaurant_reservation.Data.Concrete;
using restaurant_reservation.Models;
using restaurant_reservation.Services.Abstract;
using restaurant_reservation.Services.Concrete;
using restaurant_reservation_api.Data;
using restaurant_reservation_api.Hubs;
using restaurant_reservation_api.Mapping;
using restaurant_reservation_api.Messaging;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

//Add services to the container.
builder.Services.AddDbContext<RestaurantContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("Restaurant")));

builder.Services.AddSignalR();
builder.Services.AddAutoMapper(typeof(MappingProfile).Assembly);

var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (string.IsNullOrEmpty(redisConnection))
{
    builder.Services.AddDistributedMemoryCache();
}
else
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "RestaurantReservation_";
    });
}

// RabbitMQ Services
builder.Services.AddSingleton<IRabbitMQPublisher, RabbitMQPublisher>();

builder.Services.AddHostedService<EmailConsumerService>();

builder.Services.AddIdentity<AppUser, AppRole>()
   .AddEntityFrameworkStores<RestaurantContext>(); // This line requires the above using directive  
builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireDigit = false;

    options.User.RequireUniqueEmail = true;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
});

// JWT Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            builder.Configuration.GetSection("AppSettings:SecretKey").Value ?? "")),
        ValidateIssuer = false,
        ValidateAudience = false
    };
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            // Browsers can't send a header with a WebSocket, so SignalR puts the token in the query string.
            if (IsHub(context.HttpContext))
            {
                context.Token = context.Request.Query["access_token"];
            }

            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            if (context.Principal!.HasClaim(claim => claim.Type == UserService.HubTokenClaim) && !IsHub(context.HttpContext))
            {
                context.Fail("This token is only valid for notifications.");
            }

            return Task.CompletedTask;
        }
    };

    static bool IsHub(HttpContext context) => context.GetEndpoint()?.Metadata.GetMetadata<HubMetadata>() != null;
});

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS politikasýný ekle
builder.Services.AddCors(options =>
{
    options.AddPolicy("SignalR",
        builder => builder.WithOrigins("https://localhost:7100")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

// Repositories
builder.Services.AddScoped<ITableRepository, TableRepository>();
builder.Services.AddScoped<IDrinkRepository, DrinkRepository>();
builder.Services.AddScoped<IFoodRepository, FoodRepository>();
builder.Services.AddScoped<IMenuRepository, MenuRepository>();
builder.Services.AddScoped<IGuestReservationRepository, GuestReservationRepository>();
builder.Services.AddScoped<IUserReservationRepository, UserReservationRepository>();

// Services
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IDrinkService, DrinkService>();
builder.Services.AddScoped<IFoodService, FoodService>();
builder.Services.AddScoped<ITableService, TableService>();
builder.Services.AddScoped<IUserReservationService, UserReservationService>();
builder.Services.AddScoped<IGuestReservationService, GuestReservationService>();
builder.Services.AddScoped<IUserService, UserService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<RestaurantContext>();
    await context.Database.MigrateAsync();

    if (app.Environment.IsDevelopment())
    {
        await SeedData.InitializeAsync(
            context,
            scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(),
            app.Configuration["SeedAdmin:Email"]!,
            app.Configuration["SeedAdmin:Password"]!);
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// CORS politikasýný etkinleþtir
app.UseCors("SignalR");

app.UseAuthorization();

// Repositories throw KeyNotFoundException for a missing record.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (KeyNotFoundException ex)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(new { ex.Message });
    }
});


app.MapControllers();
app.MapHub<AdminHub>("/adminHub");
app.MapHub<UserNotificationHub>("/userNotificationHub");

app.Run();
