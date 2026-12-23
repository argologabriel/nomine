using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Data.Configurations;

public sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.Property(u => u.Nome)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(u => u.DataCriacaoUtc)
            .IsRequired();
    }
}
