using ClaimsService.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaimsService.Data;

public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
}
