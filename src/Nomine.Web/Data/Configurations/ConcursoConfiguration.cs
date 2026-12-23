using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class ConcursoConfiguration : IEntityTypeConfiguration<Concurso>
{
    public void Configure(EntityTypeBuilder<Concurso> builder)
    {
        builder.ToTable("Concursos");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.UsuarioId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(c => c.Nome)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.CargoOrgao)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(c => c.Banca)
            .HasMaxLength(100);

        builder.Property(c => c.DataProva);

        builder.Property(c => c.Ativo)
            .IsRequired();

        builder.Property(c => c.CriadoEmUtc)
            .IsRequired();

        builder.Property(c => c.AtualizadoEmUtc)
            .IsRequired();

        builder.HasIndex(c => c.UsuarioId)
            .HasDatabaseName("IX_Concursos_UsuarioId");

        builder.HasIndex(c => c.UsuarioId)
            .IsUnique()
            .HasFilter("[Ativo] = 1")
            .HasDatabaseName("IX_Concursos_UsuarioId_Ativo");

        builder.HasOne(c => c.Usuario)
            .WithMany()
            .HasForeignKey(c => c.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
