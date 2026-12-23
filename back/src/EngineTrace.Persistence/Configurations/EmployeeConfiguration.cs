using EngineTrace.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EngineTrace.Persistence.Configurations;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> b)
    {
        b.Property(x => x.EmployeeNumber).HasMaxLength(Employee.EmployeeNumberMaxLength);
        b.HasIndex(x => x.EmployeeNumber).IsUnique();

        b.Property(x => x.GivenName).HasMaxLength(Employee.GivenNameMaxLength);
        b.Property(x => x.FamilyName).HasMaxLength(Employee.FamilyNameMaxLength);
        b.Property(x => x.Role);
    }
}
