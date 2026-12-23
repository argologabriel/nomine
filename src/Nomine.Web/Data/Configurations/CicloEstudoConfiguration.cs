using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class CicloEstudoConfiguration : IEntityTypeConfiguration<CicloEstudo>
{
    public void Configure(EntityTypeBuilder<CicloEstudo> builder)
    {
        builder.ToTable("CiclosEstudo");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.ConcursoId)
            .IsRequired();

        builder.Property(c => c.BlocoAtualId);

        builder.Property(c => c.NumeroVolta)
            .IsRequired()
            .HasDefaultValue(1);

        builder.Property(c => c.AtualizadoEmUtc)
            .IsRequired();

        builder.HasIndex(c => c.ConcursoId)
            .IsUnique()
            .HasDatabaseName("IX_CiclosEstudo_ConcursoId");

        builder.HasOne(c => c.Concurso)
            .WithOne(co => co.CicloEstudo)
            .HasForeignKey<CicloEstudo>(c => c.ConcursoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
