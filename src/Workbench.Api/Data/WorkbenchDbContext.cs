using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Workbench.Api.Data;

public class WorkbenchDbContext(DbContextOptions<WorkbenchDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    // Login cookies are encrypted with these keys. Storing them in Postgres keeps you
    // logged in across Railway redeploys (the container's disk is wiped on every deploy).
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
}
