using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class PreferenciaEstudoConfiguration : IEntityTypeConfiguration<PreferenciaEstudo>
{
    public void Configure(EntityTypeBuilder<PreferenciaEstudo> builder)
    {
        builder.ToTable("PreferenciasEstudo");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.UsuarioId)
            .IsRequired()
            .HasMaxLength(450);

        builder.HasIndex(p => p.UsuarioId)
            .IsUnique();

        builder.HasOne(p => p.Usuario)
            .WithOne(u => u.PreferenciaEstudo)
            .HasForeignKey<PreferenciaEstudo>(p => p.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(p => p.MetaTaxaAcerto)
            .HasPrecision(5, 2)
            .HasDefaultValue(PreferenciaEstudo.MetaTaxaAcertoInicial);

        builder.Property(p => p.ModoDisponibilidade)
            .IsRequired();

        builder.Property(p => p.HorasSemanaisTotais).HasPrecision(5, 2);
        builder.Property(p => p.HorasSegunda).HasPrecision(4, 2);
        builder.Property(p => p.HorasTerca).HasPrecision(4, 2);
        builder.Property(p => p.HorasQuarta).HasPrecision(4, 2);
        builder.Property(p => p.HorasQuinta).HasPrecision(4, 2);
        builder.Property(p => p.HorasSexta).HasPrecision(4, 2);
        builder.Property(p => p.HorasSabado).HasPrecision(4, 2);
        builder.Property(p => p.HorasDomingo).HasPrecision(4, 2);

        builder.Property(p => p.AtualizadoEmUtc)
            .IsRequired();
    }
}
