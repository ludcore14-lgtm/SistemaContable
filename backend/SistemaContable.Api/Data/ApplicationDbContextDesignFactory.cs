using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace SistemaContable.Api.Data;
public sealed class ApplicationDbContextDesignFactory:IDesignTimeDbContextFactory<ApplicationDbContext>{
 public ApplicationDbContext CreateDbContext(string[] args)=>new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")??"Server=(localdb)\\MSSQLLocalDB;Database=SistemaContableDb;Trusted_Connection=True;TrustServerCertificate=True").Options);
}
