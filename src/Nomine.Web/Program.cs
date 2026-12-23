using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nomine.Web.Components;
using Nomine.Web.Data;
using Nomine.Web.Data.Entities;
using Nomine.Web.Features.Ciclo.GerenciarCiclo;
using Nomine.Web.Features.Ciclo.RotacaoGuiada;
using Nomine.Web.Features.Concursos.EditalVerticalizado;
using Nomine.Web.Features.Concursos.ImportarEdital;
using Nomine.Web.Features.Concursos.ListarConcursos;
using Nomine.Web.Features.Conta.Cadastrar;
using Nomine.Web.Features.Conta.EsqueciSenha;
using Nomine.Web.Features.Conta.Login;
using Nomine.Web.Features.Conta.PreferenciasEstudo;
using Nomine.Web.Features.Conta.RedefinirSenha;
using Nomine.Web.Features.Conta.Sair;
using Nomine.Web.Features.Desempenho.PainelDesempenho;
using Nomine.Web.Features.Desempenho.ResumoInicial;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;
using Nomine.Web.Features.Sessoes.ListarHistorico;
using Nomine.Web.Features.Sessoes.RegistrarSessao;
using Nomine.Web.Infrastructure.Autenticacao;
using Nomine.Web.Infrastructure.Email;
using Nomine.Web.Infrastructure.IA;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddHubOptions(options =>
    {
        options.MaximumReceiveMessageSize = 512 * 1024;
    });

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

var iaSection = builder.Configuration.GetSection(IAOptions.Secao);
builder.Services.Configure<IAOptions>(iaSection);

var iaOptions = iaSection.Get<IAOptions>() ?? new IAOptions();
var provedorIA = string.IsNullOrWhiteSpace(iaOptions.Provedor)
    ? IAOptions.ProvedorMock
    : iaOptions.Provedor.Trim();

var usarGemini = provedorIA.Equals(IAOptions.ProvedorGemini, StringComparison.OrdinalIgnoreCase);
var usarMock = provedorIA.Equals(IAOptions.ProvedorMock, StringComparison.OrdinalIgnoreCase);

if (!usarGemini && !usarMock)
{
    throw new InvalidOperationException(
        $"Provedor de IA inválido em 'IA:Provedor': '{provedorIA}'. Valores aceitos: '{IAOptions.ProvedorGemini}' ou '{IAOptions.ProvedorMock}'.");
}

var geminiOptions = iaOptions.Gemini ?? new GeminiOptions();
var baseUrlGemini = string.IsNullOrWhiteSpace(geminiOptions.BaseUrl)
    ? "https://generativelanguage.googleapis.com/v1beta/"
    : geminiOptions.BaseUrl.Trim();
if (!baseUrlGemini.EndsWith('/'))
{
    baseUrlGemini += "/";
}

var timeoutSegundos = geminiOptions.TimeoutSegundos > 0 ? geminiOptions.TimeoutSegundos : 90;

builder.Services.AddHttpClient(GeminiOptions.NomeHttpClient, client =>
{
    client.BaseAddress = new Uri(baseUrlGemini, UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(timeoutSegundos);
});

if (usarGemini)
{
    builder.Services.AddScoped<IExtratorEditalService, ExtratorEditalGeminiService>();
}
else
{
    builder.Services.AddScoped<IExtratorEditalService, ExtratorEditalMockService>();
}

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

builder.Services.AddScoped<IGerenciarCicloRepository, GerenciarCicloRepository>();
builder.Services.AddScoped<IGerenciarCicloService, GerenciarCicloService>();
builder.Services.AddScoped<IRotacaoGuiadaRepository, RotacaoGuiadaRepository>();
builder.Services.AddScoped<IRotacaoGuiadaService, RotacaoGuiadaService>();

builder.Services.AddScoped<IGerenciarMateriaisRepository, GerenciarMateriaisRepository>();
builder.Services.AddScoped<IGerenciarMateriaisService, GerenciarMateriaisService>();
builder.Services.AddScoped<IRegistrarSessaoRepository, RegistrarSessaoRepository>();
builder.Services.AddScoped<IRegistrarSessaoService, RegistrarSessaoService>();
builder.Services.AddScoped<IListarHistoricoRepository, ListarHistoricoRepository>();
builder.Services.AddScoped<IListarHistoricoService, ListarHistoricoService>();

builder.Services.AddScoped<IResumoInicialRepository, ResumoInicialRepository>();
builder.Services.AddScoped<IResumoInicialService, ResumoInicialService>();
builder.Services.AddScoped<IPainelDesempenhoRepository, PainelDesempenhoRepository>();
builder.Services.AddScoped<IPainelDesempenhoService, PainelDesempenhoService>();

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
