using DevFlow.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DevFlow.Infrastructure.Persistence;

/// <summary>Usado só pelo "dotnet ef" para gerar migrations.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<DevFlowDbContext>
{
    public DevFlowDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<DevFlowDbContext>()
            .UseSqlite("Data Source=devflow-design.db")
            .Options;
        return new DevFlowDbContext(options, new SystemClock(), new LocalCurrentUserService());
    }
}
