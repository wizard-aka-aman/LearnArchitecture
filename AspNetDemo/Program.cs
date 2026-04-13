// ============================================================
// Program.cs — The heart of your ASP.NET app
//
// WHY THIS FILE MATTERS:
// Everything you configure here applies GLOBALLY.
// You never need to write [Authorize] or [Role("Admin")] 
// on individual controllers or actions. The pipeline handles it.
// ============================================================

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AspNetDemo.Data;
using AspNetDemo.Middleware;
using AspNetDemo.Filters;
using AspNetDemo.Services;
using AspNetDemo.Models;

var builder = WebApplication.CreateBuilder(args);

// ─────────────────────────────────────────────
// 1. DATABASE (Entity Framework Core)
// WHY: Instead of writing raw SQL, EF Core maps C# classes
//      to database tables. We get type safety + migrations.
// ─────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ─────────────────────────────────────────────
// 2. JWT AUTHENTICATION
// WHY: We register the JWT bearer scheme ONCE here.
//      ASP.NET will automatically read the Authorization header,
//      validate the token, and set HttpContext.User.
//      No [Authorize] needed on controllers!
// ─────────────────────────────────────────────
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"]!;

builder.Services.AddAuthentication(options =>
{
    // Set JWT as the default scheme for both auth and challenge
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ClockSkew = TimeSpan.Zero // No tolerance — token expiry is exact
    };

    // WHY: Intercept the 401/403 responses and format them in YOUR ApiResponse format
    options.Events = new JwtBearerEvents
    {
        OnChallenge = async context =>
        {
            context.HandleResponse(); // Prevent default 401 HTML response
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";
            var response = ApiResponse<object>.Unauthorized("You must be logged in to access this resource.");
            await context.Response.WriteAsJsonAsync(response);
        },
        OnForbidden = async context =>
        {
            context.Response.StatusCode = 403;
            context.Response.ContentType = "application/json";
            var response = ApiResponse<object>.Forbidden("You do not have permission to access this resource.");
            await context.Response.WriteAsJsonAsync(response);
        }
    };
});

// ─────────────────────────────────────────────
// 3. AUTHORIZATION POLICIES
// WHY: Instead of [Authorize(Roles = "Admin")] everywhere,
//      we define named policies here. You use them ONCE in
//      the route configuration. Controllers stay clean.
// ─────────────────────────────────────────────
builder.Services.AddAuthorization(options =>
{
    // Only authenticated users (any role)
    options.AddPolicy("AuthenticatedUser", policy =>
        policy.RequireAuthenticatedUser());

    // Only admins
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));

    // Admin OR Manager
    options.AddPolicy("AdminOrManager", policy =>
        policy.RequireRole("Admin", "Manager"));

    // Must have a specific claim
    options.AddPolicy("CanDeleteProducts", policy =>
        policy.RequireClaim("Permission", "delete:products"));
});

// ─────────────────────────────────────────────
// 4. SERVICES (Dependency Injection)
// WHY: Register your business logic services so they can be
//      injected into controllers via constructor.
// ─────────────────────────────────────────────
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IJwtService, JwtService>();

// ─────────────────────────────────────────────
// 5. CONTROLLERS + GLOBAL FILTER
// WHY: AddControllers registers all controllers.
//      The ApiResponseFilter wraps ALL action results in
//      your standard ApiResponse format — automatically.
//      No need to wrap each return manually!
// ─────────────────────────────────────────────
builder.Services.AddControllers(options =>
{
    // This filter runs for EVERY controller action
    options.Filters.Add<ApiResponseFilter>();
});

// ─────────────────────────────────────────────
// 6. CORS — Allow Angular dev server
// ─────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ─────────────────────────────────────────────
// BUILD THE APP AND CONFIGURE THE PIPELINE
// WHY: Order matters! Middleware runs top-to-bottom on request,
//      and bottom-to-top on response. Think of it like an onion.
// ─────────────────────────────────────────────
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// LAYER 1: Logging (outermost — sees everything)
app.UseMiddleware<RequestLoggingMiddleware>();

// LAYER 2: Exception handling (second — catches errors from all inner layers)
app.UseMiddleware<GlobalExceptionMiddleware>();

// LAYER 3: HTTPS redirect
app.UseHttpsRedirection();

// LAYER 4: CORS
app.UseCors("AllowAngular");

// LAYER 5: Authentication (reads JWT, sets User claims)
// MUST come before Authorization
app.UseAuthentication();

// LAYER 6: Authorization (checks policies based on User claims)
app.UseAuthorization();

// LAYER 7: Route to controllers
app.MapControllers();

// ─────────────────────────────────────────────
// APPLY GLOBAL AUTHORIZATION POLICY TO ROUTES
// WHY: This is the magic! Instead of [Authorize] on each
//      controller, we require auth on ALL routes by default.
//      Then we selectively opt-out for public endpoints.
// ─────────────────────────────────────────────
app.MapControllers().RequireAuthorization("AuthenticatedUser");

// Seed the database (creates default admin user if not exists)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();