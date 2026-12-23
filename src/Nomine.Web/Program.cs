using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nomine.Web.Components;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;
using Nomine.Web.Features.Concursos.EditalVerticalizado;
using Nomine.Web.Features.Concursos.ImportarEdital;
using Nomine.Web.Features.Concursos.ListarConcursos;
using Nomine.Web.Features.Conta.Cadastrar;
using Nomine.Web.Features.Conta.EsqueciSenha;
using Nomine.Web.Features.Conta.Login;
using Nomine.Web.Features.Conta.PreferenciasEstudo;
using Nomine.Web.Features.Conta.RedefinirSenha;
using Nomine.Web.Features.Conta.Sair;
using Nomine.Web.Infrastructure.Autenticacao;
using Nomine.Web.Infrastructure.Email;
using Nomine.Web.Infrastructure.IA;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/conta/entrar";
    options.AccessDeniedPath = "/conta/entrar";
    options.ReturnUrlParameter = "returnUrl";
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddAuthorization();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "A connection string 'DefaultConnection' não foi configurada. Configure via User Secrets ou appsettings.Development.json.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped(sp =>
    sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());

builder.Services.AddIdentityCore<Usuario>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<IdentityErrorDescriberPortugues>()
    .AddClaimsPrincipalFactory<UsuarioClaimsPrincipalFactory>();

builder.Services.AddScoped<IEmailSender<Usuario>, EmailSenderDev>();
builder.Services.AddScoped<IUsuarioAtualService, UsuarioAtualService>();
builder.Services.AddScoped<IExtratorEditalService, ExtratorEditalMockService>();

builder.Services.AddScoped<IPreferenciasEstudoRepository, PreferenciasEstudoRepository>();
builder.Services.AddScoped<IPreferenciasEstudoService, PreferenciasEstudoService>();
builder.Services.AddScoped<ICadastrarService, CadastrarService>();
builder.Services.AddScoped<ILoginService, LoginService>();
builder.Services.AddScoped<ISairService, SairService>();
builder.Services.AddScoped<IEsqueciSenhaService, EsqueciSenhaService>();
builder.Services.AddScoped<IRedefinirSenhaService, RedefinirSenhaService>();

builder.Services.AddScoped<IListarConcursosRepository, ListarConcursosRepository>();
builder.Services.AddScoped<IListarConcursosService, ListarConcursosService>();
builder.Services.AddScoped<IImportarEditalRepository, ImportarEditalRepository>();
builder.Services.AddScoped<IImportarEditalService, ImportarEditalService>();
builder.Services.AddScoped<IEditalVerticalizadoRepository, EditalVerticalizadoRepository>();
builder.Services.AddScoped<IEditalVerticalizadoService, EditalVerticalizadoService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapSairEndpoint();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
