using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class BlocoCicloConfiguration : IEntityTypeConfiguration<BlocoCiclo>
{
    public void Configure(EntityTypeBuilder<BlocoCiclo> builder)
    {
        builder.ToTable("BlocosCiclo");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.CicloEstudoId)
            .IsRequired();

        builder.Property(b => b.MateriaId)
            .IsRequired();

        builder.Property(b => b.DuracaoMinutos)
            .IsRequired();

        builder.Property(b => b.Ordem)
            .IsRequired();

        builder.HasIndex(b => new { b.CicloEstudoId, b.Ordem })
            .HasDatabaseName("IX_BlocosCiclo_CicloEstudoId_Ordem");

        builder.HasIndex(b => b.MateriaId)
            .HasDatabaseName("IX_BlocosCiclo_MateriaId");

        builder.HasOne(b => b.CicloEstudo)
            .WithMany(c => c.Blocos)
            .HasForeignKey(b => b.CicloEstudoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(b => b.Materia)
            .WithMany(m => m.BlocosCiclo)
            .HasForeignKey(b => b.MateriaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
