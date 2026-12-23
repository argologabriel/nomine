using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class TopicoConfiguration : IEntityTypeConfiguration<Topico>
{
    public void Configure(EntityTypeBuilder<Topico> builder)
    {
        builder.ToTable("Topicos");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.MateriaId)
            .IsRequired();

        builder.Property(t => t.TopicoPaiId);

        builder.Property(t => t.Titulo)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(t => t.Ordem)
            .IsRequired();

        builder.HasIndex(t => new { t.MateriaId, t.Ordem })
            .HasDatabaseName("IX_Topicos_MateriaId_Ordem");

        builder.HasIndex(t => t.TopicoPaiId)
            .HasDatabaseName("IX_Topicos_TopicoPaiId");

        builder.HasOne(t => t.Materia)
            .WithMany(m => m.Topicos)
            .HasForeignKey(t => t.MateriaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(t => t.TopicoPai)
            .WithMany(t => t.Subtopicos)
            .HasForeignKey(t => t.TopicoPaiId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
