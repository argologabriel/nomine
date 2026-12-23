using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class SessaoEstudoConfiguration : IEntityTypeConfiguration<SessaoEstudo>
{
    public void Configure(EntityTypeBuilder<SessaoEstudo> builder)
    {
        builder.ToTable("SessoesEstudo");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.ConcursoId)
            .IsRequired();

        builder.Property(s => s.TopicoId)
            .IsRequired();

        builder.Property(s => s.MaterialEstudoId);

        builder.Property(s => s.TipoAtividade)
            .IsRequired();

        builder.Property(s => s.DataSessao)
            .IsRequired();

        builder.Property(s => s.DuracaoMinutos)
            .IsRequired();

        builder.Property(s => s.PaginaInicial);
        builder.Property(s => s.PaginaFinal);
        builder.Property(s => s.QuestoesFeitas);
        builder.Property(s => s.QuestoesAcertadas);

        builder.Property(s => s.CriadoEmUtc)
            .IsRequired();

        builder.Property(s => s.AtualizadoEmUtc)
            .IsRequired();

        builder.HasIndex(s => new { s.ConcursoId, s.TopicoId })
            .HasDatabaseName("IX_SessoesEstudo_ConcursoId_TopicoId");

        builder.HasIndex(s => new { s.ConcursoId, s.DataSessao })
            .IsDescending(false, true)
            .HasDatabaseName("IX_SessoesEstudo_ConcursoId_DataSessao");

        builder.HasIndex(s => s.MaterialEstudoId)
            .HasDatabaseName("IX_SessoesEstudo_MaterialEstudoId");

        builder.HasOne(s => s.Concurso)
            .WithMany(c => c.Sessoes)
            .HasForeignKey(s => s.ConcursoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Topico)
            .WithMany(t => t.Sessoes)
            .HasForeignKey(s => s.TopicoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.MaterialEstudo)
            .WithMany(m => m.Sessoes)
            .HasForeignKey(s => s.MaterialEstudoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
