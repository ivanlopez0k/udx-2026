using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using UDX.BD.Datos;
using UDX.Repositorio.Repositorios;
using UDX.Server.Authorization;
using UDX.Server.Client.Pages;
using UDX.Server.Client.Services;
using UDX.Server.Components;
using UDX.Servicios.ServicioHTTP;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);


string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("No existe la conexion con la bd.");

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddScoped(typeof(IRepositorio<>), typeof(Repositorio<>));
builder.Services.AddScoped<IMateriaRepositorio, MateriaRepositorio>();
builder.Services.AddScoped<IPadreRepositorio, PadreRepositorio>();
builder.Services.AddScoped<IResenaRepositorio, ResenaRepositorio>();
builder.Services.AddScoped<IClaseAgendadaRepositorio, ClaseAgendadaRepositorio>();
builder.Services.AddScoped<IContenidoRepositorio, ContenidoRepositorio>();
builder.Services.AddScoped<ISolicitudClaseRepositorio, SolicitudClaseRepositorio>();
builder.Services.AddScoped<IAcademiaRepositorio, AcademiaRepositorio>();
builder.Services.AddScoped<IDocenteRepositorio, DocenteRepositorio>();
builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped(sp =>
{
    string? baseAddress = null;

    var nav = sp.GetService<Microsoft.AspNetCore.Components.NavigationManager>();
    if (nav != null)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(nav.BaseUri))
            {
                baseAddress = nav.BaseUri;
            }
        }
        catch (InvalidOperationException)
        {
            // NavigationManager.BaseUri throws outside an initialized Blazor circuit.
        }
    }

    if (string.IsNullOrWhiteSpace(baseAddress))
    {
        var accessor = sp.GetService<IHttpContextAccessor>();
        var request = accessor?.HttpContext?.Request;
        if (request != null && request.Host.HasValue)
        {
            baseAddress = $"{request.Scheme}://{request.Host.Value}";
        }
    }

    baseAddress ??= "http://localhost";
    return new HttpClient { BaseAddress = new Uri(baseAddress) };
});
builder.Services.AddScoped<IHttpService, HttpService>();

builder.Services.AddControllers();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            builder.Configuration["Jwt:Key"]))
            };
    });
builder.Services.AddScoped<IAuthorizationHandler, PerfilDocenteHandler>();
builder.Services.AddScoped<ProfilePhotoStateService>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("PerfilDocenteOnly", policy =>
        policy.Requirements.Add(new PerfilDocenteRequirement()));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingresá el token JWT (sin 'Bearer ', solo el token)"
    });

    options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecuritySchemeReference("Bearer", doc, null),
            new List<string>()
        }
    });
});


// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    Seed.Inicializar(context);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
//app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapControllers();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(UDX.Server.Client._Imports).Assembly);

app.Run();
