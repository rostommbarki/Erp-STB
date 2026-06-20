using ERP_Platform_API.API.Middlewares;
using ERP_Platform_API.API.Validators;
using ERP_Platform_API.Application.Interfaces;
using ERP_Platform_API.Application.Interfaces.HR;
using ERP_Platform_API.Infrastructure.Data;
using ERP_Platform_API.Infrastructure.Services;
using ERP_Platform_API.Infrastructure.Services.HR;
using ERP_Platform_API.Services.Interfaces;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using ERP_Platform_API.Domain.Entities;
using ERP_Platform_API.Application.Enums;
using ERP_Platform_API.Application.Interfaces.Payroll;
using ERP_Platform_API.Infrastructure.Helpers;
using ERP_Platform_API.Infrastructure.Services.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Adding DB Connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

// JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secret = jwtSettings["Secret"]!;

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    // to include cookies
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Cookies["access_token"];

            if (!string.IsNullOrEmpty(accessToken))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthorization();

// Exception Handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Auto-validates DTOs before they hit the controller
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

// Core Auth Services
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailService, EmailService>();

// HR Module Services
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IContractService, ContractService>();
builder.Services.AddScoped<ISalaryStructureService, SalaryStructureService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IAgencyService, AgencyService>();
builder.Services.AddScoped<ILeaveService, LeaveService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<ICnssCalculator, CnssCalculator>();
builder.Services.AddScoped<IIrppCalculator, IrppCalculator>();
builder.Services.AddScoped<IFamilyDeductionCalculator, FamilyDeductionCalculator>();
builder.Services.AddScoped<IPayrollRuleService, PayrollRuleService>();
builder.Services.AddScoped<IPayrollService, PayrollService>();
builder.Services.AddScoped<IEvaluationService, EvaluationService>();
builder.Services.AddScoped<IEmployeeChildService, EmployeeChildService>();
builder.Services.AddScoped<ICnssService, CnssService>();

// Finance Module Services
builder.Services.AddScoped<IAccountPlanService, AccountPlanService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IJournalEntryService, JournalEntryService>();
builder.Services.AddScoped<IAccountMatchingService, AccountMatchingService>();
builder.Services.AddScoped<IBudgetService, BudgetService>();
builder.Services.AddScoped<IGrandLivreService, GrandLivreService>();
builder.Services.AddScoped<IPeriodClosureService, PeriodClosureService>();
builder.Services.AddScoped<IRegulatoryReportService, RegulatoryReportService>();


// IHttpContextAccessor (needed by EmployeeService for photo URL building)
builder.Services.AddHttpContextAccessor();

// Add services to the container.
builder.Services.AddControllers().AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "ERP Platform API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter: Bearer {token}",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();

app.UseHttpsRedirection();

// Serve uploaded files (photos, payslips, justifications)
app.UseStaticFiles();

app.UseCors("AllowFrontend");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

// Ensure Admin User Exists
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<AppDbContext>();
    
    // Seed within a transaction/try-catch for safety
    try 
    {
        var adminUser = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@erp.com");
        var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");

        if (adminUser == null)
        {
            if (adminRole != null)
            {
                adminUser = new User
                {
                    FirstName = "Admin",
                    LastName = "SuperAdmin",
                    Email = "admin@erp.com",
                    Password = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    RoleId = adminRole.Id,
                    IsApproved = true,
                    EmailVerifiedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                context.Users.Add(adminUser);
                await context.SaveChangesAsync();
                Console.WriteLine("--> Admin user created successfully.");
            }
        }
        else 
        {
            // Force reset password and status to ensure access
            adminUser.Password = BCrypt.Net.BCrypt.HashPassword("Admin@123");
            adminUser.IsApproved = true;
            adminUser.EmailVerifiedAt ??= DateTime.UtcNow;
            if (adminRole != null) adminUser.RoleId = adminRole.Id;
            
            await context.SaveChangesAsync();
            Console.WriteLine("--> Admin user credentials verified and updated.");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"--> Error seeding admin: {ex.Message}");
    }
}

app.Run();
