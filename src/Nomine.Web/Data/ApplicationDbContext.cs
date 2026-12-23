using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<Usuario>(options)
{
    public DbSet<PreferenciaEstudo> PreferenciasEstudo => Set<PreferenciaEstudo>();
    public DbSet<Concurso> Concursos => Set<Concurso>();
    public DbSet<Materia> Materias => Set<Materia>();
    public DbSet<Topico> Topicos => Set<Topico>();
    public DbSet<CicloEstudo> CiclosEstudo => Set<CicloEstudo>();
    public DbSet<BlocoCiclo> BlocosCiclo => Set<BlocoCiclo>();
    public DbSet<MaterialEstudo> MateriaisEstudo => Set<MaterialEstudo>();
    public DbSet<SessaoEstudo> SessoesEstudo => Set<SessaoEstudo>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
