using FluentValidation;
using System;
using System.Text;
using KooliProjekt.Application.Authentication.Jwt;
using KooliProjekt.Application.Behaviors;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Infrastructure.Files;
using KooliProjekt.Application.Infrastructure;
using KooliProjekt.Application.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Threading.Tasks;

namespace KooliProjekt.WebAPI
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

            // Add services to the container.
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlServer(connectionString);
            });

            builder.Services.AddControllers();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization", Type = SecuritySchemeType.Http,
                    Scheme = "bearer", BearerFormat = "JWT", In = ParameterLocation.Header
                });
                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = new System.Collections.Generic.List<string>()
                });
            });

            var jwt = builder.Configuration.GetSection("Jwt");
            var signingKey = Encoding.UTF8.GetBytes(jwt["Key"]);
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(signingKey),
                ValidateIssuer = true,
                ValidIssuer = jwt["Issuer"],
                ValidateAudience = true,
                ValidAudience = jwt["Audience"],
                ClockSkew = TimeSpan.Zero
            });
            builder.Services.AddAuthorization();
            builder.Services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<ICarRepository, CarRepository>();
            builder.Services.AddScoped<IBookingRepository, BookingRepository>();
            builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
            builder.Services.AddScoped<IInvoiceLineRepository, InvoiceLineRepository>();
            builder.Services.AddScoped<ICarModelRepository, CarModelRepository>();
            builder.Services.AddScoped<ICarManufacturerRepository, CarManufacturerRepository>();
            builder.Services.AddScoped<IBaseRepository<User>>(services => services.GetRequiredService<IUserRepository>());
            builder.Services.AddScoped<IBaseRepository<Car>>(services => services.GetRequiredService<ICarRepository>());
            builder.Services.AddScoped<IBaseRepository<Booking>>(services => services.GetRequiredService<IBookingRepository>());
            builder.Services.AddScoped<IBaseRepository<Invoice>>(services => services.GetRequiredService<IInvoiceRepository>());
            builder.Services.AddScoped<IBaseRepository<InvoiceLine>>(services => services.GetRequiredService<IInvoiceLineRepository>());
            builder.Services.AddScoped<IBaseRepository<CarModel>>(services => services.GetRequiredService<ICarModelRepository>());
            builder.Services.AddScoped<IBaseRepository<CarManufacturer>>(services => services.GetRequiredService<ICarManufacturerRepository>());
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<IUserProvider, WebUserProvider>();
            builder.Services.AddSingleton(new JwtSettings(builder.Configuration));
            builder.Services.AddSingleton<JwtTokenBuilder>();

            builder.Services.AddSingleton<IFileClient>(new LocalFileClient(builder.Configuration["FilesRoot"]));
          
            var applicationAssembly = typeof(ErrorHandlingBehavior<,>).Assembly;
            builder.Services.AddValidatorsFromAssembly(applicationAssembly);
            builder.Services.AddMediatR(config =>
            {
                config.RegisterServicesFromAssembly(applicationAssembly);
                config.AddOpenBehavior(typeof(ErrorHandlingBehavior<,>));
                config.AddOpenBehavior(typeof(ValidationBehavior<,>));
                config.AddOpenBehavior(typeof(TransactionalBehavior<,>));
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();

            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await context.Database.MigrateAsync();

                await SeedData.InitializeAsync(context);
            }

            app.Run();
        }
    }
}
