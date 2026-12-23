using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class MateriaConfiguration : IEntityTypeConfiguration<Materia>
{
    public void Configure(EntityTypeBuilder<Materia> builder)
    {
        builder.ToTable("Materias");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.ConcursoId)
            .IsRequired();

        builder.Property(m => m.Nome)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(m => m.Sigla)
            .IsRequired()
            .HasMaxLength(15);

        builder.Property(m => m.Peso)
            .IsRequired();

        builder.Property(m => m.Ordem)
            .IsRequired();

        builder.Property(m => m.PausadaNoCiclo)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasIndex(m => new { m.ConcursoId, m.Ordem })
            .HasDatabaseName("IX_Materias_ConcursoId_Ordem");

        builder.HasOne(m => m.Concurso)
            .WithMany(c => c.Materias)
            .HasForeignKey(m => m.ConcursoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
