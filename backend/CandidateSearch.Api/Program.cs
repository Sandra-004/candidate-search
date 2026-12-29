using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? throw new InvalidOperationException(
        "Set the ConnectionStrings__DefaultConnection environment variable.");

var jwtKey =
    Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? throw new InvalidOperationException(
        "Set the JWT_SECRET environment variable.");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("JWT_SECRET must be at least 32 bytes long.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Candidate Search API",
        Version = "v1",
        Description = "API for user authentication and tenant-based candidate search."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token. Do not include the word Bearer."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});



builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    message = "Candidate Search API is running"
}));

// REGISTER
app.MapPost("/api/auth/register", async (
    RegisterRequest request,
    AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) ||
        string.IsNullOrWhiteSpace(request.Email) ||
        string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest("Name, email and password are required.");

    if (request.Password.Length < 8)
        return Results.BadRequest("Password must contain at least 8 characters.");

    var email = request.Email.Trim().ToLowerInvariant();

    if (await db.Users.AnyAsync(u => u.Email == email))
        return Results.Conflict("Email already registered.");

    if (string.IsNullOrWhiteSpace(request.TenantId))
    return Results.BadRequest("Organisation code is required.");

if (request.TenantId.Length > 50)
    return Results.BadRequest("Organisation code is too long.");

    var user = new AppUser
    {
        Name = request.Name.Trim(),
        Email = email,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
        Age = request.Age,
        Gender = request.Gender,
        Location = request.Location,
        Education = request.Education,
        TenantId = request.TenantId.Trim().ToLowerInvariant(),
        CreatedAt = DateTime.UtcNow
    };

    db.Users.Add(user);
    await db.SaveChangesAsync();

    return Results.Ok(new
    {
        message = "Registration successful",
        user.Id,
        user.Name,
        user.Email
    });
});

// LOGIN
app.MapPost("/api/auth/login", async (
    LoginRequest request,
    AppDbContext db) =>
{
    var email = request.Email.Trim().ToLowerInvariant();

    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

    if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        return Results.Unauthorized();

    user.LastLoginAt = DateTime.UtcNow;
    await db.SaveChangesAsync();

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim("tenantId", user.TenantId)
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

    var token = new JwtSecurityToken(
        claims: claims,
        expires: DateTime.UtcNow.AddHours(3),
        signingCredentials: new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256));

    return Results.Ok(new
    {
        token = new JwtSecurityTokenHandler().WriteToken(token),
        user = new { user.Id, user.Name, user.Email }
    });
});

// PROTECTED PROFILE
app.MapGet("/api/auth/me", async (
    ClaimsPrincipal principal,
    AppDbContext db) =>
{
    var id = int.Parse(principal.FindFirstValue(
        ClaimTypes.NameIdentifier)!);

    var user = await db.Users
        .Where(u => u.Id == id)
        .Select(u => new { u.Id, u.Name, u.Email, u.TenantId })
        .FirstOrDefaultAsync();

    return user == null ? Results.NotFound() : Results.Ok(user);
}).RequireAuthorization();

// CANDIDATE SEARCH
app.MapGet("/api/candidates", async (
    ClaimsPrincipal principal,
    AppDbContext db,
    int? minAge,
    int? maxAge,
    string? gender,
    string? location,
    string? education,
    DateTime? createdFrom,
    DateTime? createdTo,
    DateTime? lastLoginFrom,
    DateTime? lastLoginTo,
    string? sortBy,
    string? sortOrder,
    int page = 1,
    int pageSize = 10) =>
{
    var callerId = int.Parse(principal.FindFirstValue(
        ClaimTypes.NameIdentifier)!);

    var tenantId = principal.FindFirstValue("tenantId");

    if (page < 1 || pageSize < 1 || pageSize > 100)
        return Results.BadRequest("Invalid pagination parameters.");

    var query = db.Users
        .AsNoTracking()
        .Where(u => u.TenantId == tenantId && u.Id != callerId);

    if (minAge.HasValue)
        query = query.Where(u => u.Age >= minAge);

    if (maxAge.HasValue)
        query = query.Where(u => u.Age <= maxAge);

    if (!string.IsNullOrWhiteSpace(gender))
        query = query.Where(u => u.Gender == gender);

    if (!string.IsNullOrWhiteSpace(location))
        query = query.Where(u => u.Location!.ToLower().Contains(location.ToLower()));

    if (!string.IsNullOrWhiteSpace(education))
    {
        var educationList = education.Split(',')
            .Select(e => e.Trim())
            .ToList();

        query = query.Where(u => educationList.Contains(u.Education!));
    }

    if (createdFrom.HasValue)
        query = query.Where(u => u.CreatedAt >= createdFrom);

    if (createdTo.HasValue)
        query = query.Where(u => u.CreatedAt <= createdTo);

    if (lastLoginFrom.HasValue)
        query = query.Where(u => u.LastLoginAt >= lastLoginFrom);

    if (lastLoginTo.HasValue)
        query = query.Where(u => u.LastLoginAt <= lastLoginTo);

    query = (sortBy?.ToLower(), sortOrder?.ToLower()) switch
    {
        ("age", "desc") => query.OrderByDescending(u => u.Age),
        ("age", _) => query.OrderBy(u => u.Age),
        ("lastloginat", "desc") => query.OrderByDescending(u => u.LastLoginAt),
        ("lastloginat", _) => query.OrderBy(u => u.LastLoginAt),
        ("createdat", "desc") => query.OrderByDescending(u => u.CreatedAt),
        _ => query.OrderBy(u => u.CreatedAt)
    };

    var totalCount = await query.CountAsync();

    var candidates = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(u => new
        {
            u.Id,
            u.Name,
            u.Email,
            u.Age,
            u.Gender,
            u.Location,
            u.Education,
            u.CreatedAt,
            u.LastLoginAt
        })
        .ToListAsync();

    return Results.Ok(new
    {
        totalCount,
        page,
        pageSize,
        totalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
        candidates
    });
}).RequireAuthorization();

app.Run();

// DATABASE
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<AppUser>()
            .HasIndex(u => new { u.TenantId, u.CreatedAt });

        modelBuilder.Entity<AppUser>()
            .HasIndex(u => new { u.TenantId, u.Age });
    }
}

// USER MODEL
public class AppUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int Age { get; set; }
    public string Gender { get; set; } = "";
    public string? Location { get; set; }
    public string? Education { get; set; }
    public string TenantId { get; set; } = "default";
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

// REQUEST MODELS
public record RegisterRequest(
    string Name,
    string Email,
    string Password,
    int Age,
    string Gender,
    string? Location,
    string? Education,
    string TenantId);

public record LoginRequest(string Email, string Password);