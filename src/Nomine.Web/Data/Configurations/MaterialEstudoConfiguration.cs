using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class MaterialEstudoConfiguration : IEntityTypeConfiguration<MaterialEstudo>
{
    public void Configure(EntityTypeBuilder<MaterialEstudo> builder)
    {
        builder.ToTable("MateriaisEstudo");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.TopicoId)
            .IsRequired();

        builder.Property(m => m.Tipo)
            .IsRequired();

        builder.Property(m => m.Nome)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(m => m.TotalUnidades)
            .IsRequired();

        builder.Property(m => m.UrlExterna)
            .HasMaxLength(500);

        builder.Property(m => m.Ordem)
            .IsRequired();

        builder.Property(m => m.CriadoEmUtc)
            .IsRequired();

        builder.Property(m => m.AtualizadoEmUtc)
            .IsRequired();

        builder.HasIndex(m => new { m.TopicoId, m.Ordem })
            .HasDatabaseName("IX_MateriaisEstudo_TopicoId_Ordem");

        builder.HasOne(m => m.Topico)
            .WithMany(t => t.Materiais)
            .HasForeignKey(m => m.TopicoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
