using Microsoft.EntityFrameworkCore;
using PolicyService.Models;

namespace PolicyService.Data;

public class PolicyDbContext(DbContextOptions<PolicyDbContext> options) : DbContext(options)
{
    public DbSet<Policy> Policies => Set<Policy>();
}
