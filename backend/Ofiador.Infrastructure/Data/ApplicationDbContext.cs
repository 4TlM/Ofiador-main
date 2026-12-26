using Microsoft.EntityFrameworkCore;
using Ofiador.Domain.Entities;

namespace Ofiador.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            //Modelo de Usuario
            modelBuilder.Entity<Usuario>()
                .HasKey(u => u.IdUsuario);

            //Modelo de Empresa
            modelBuilder.Entity<Empresa>().HasKey(e => e.IdEmpresa);

            modelBuilder.Entity<Empresa>()
                .HasIndex(e => e.Cnpj)
                .IsUnique();

            //Modelo do Cliente
            modelBuilder.Entity<Cliente>()
            .HasKey(c => c.IdCliente);

            modelBuilder.Entity<Cliente>()
                .HasOne(c => c.Empresa)
                .WithMany()
                .HasForeignKey(c => c.IdEmpresa)
                .IsRequired();

            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.Cpf_Cnpj)
                .IsUnique();

            modelBuilder.Entity<Cliente>()
                .Property(c => c.IsConsumidorFinal)
                .HasDefaultValue(false);

            //Modelo Compra
            modelBuilder.Entity<Compra>()
            .HasKey(c => c.IdCompra);

            modelBuilder.Entity<Compra>()
                .HasOne(c => c.Cliente)
                .WithMany()
                .HasForeignKey(c => c.IdCliente);

            modelBuilder.Entity<Compra>()
                .HasOne(c => c.Empresa)
                .WithMany()
                .HasForeignKey(c => c.IdEmpresa);
            modelBuilder.Entity<Compra>()
                .Property(c => c.ParcelasPagas)
                .HasDefaultValue(0);

            modelBuilder.Entity<Compra>()
                .HasIndex(c => c.CupomToken)
                .IsUnique();

            modelBuilder.Entity<Compra>()
                .Property(c => c.CupomToken)
                .HasMaxLength(64);

            modelBuilder.Entity<Produto>()
                .HasIndex(p => new { p.IdEmpresa, p.CodigoBarras })
                .IsUnique();

            modelBuilder.Entity<Produto>()
                .Property(p => p.Preco)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Produto>()
                .HasOne(p => p.Empresa)
                .WithMany()
                .HasForeignKey(p => p.IdEmpresa)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CompraItem>()
                .HasOne(i => i.Compra)
                .WithMany(c => c.Itens)
                .HasForeignKey(i => i.IdCompra)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CompraItem>()
                .HasOne(i => i.Produto)
                .WithMany()
                .HasForeignKey(i => i.IdProduto)
                .OnDelete(DeleteBehavior.Restrict);

            //compra Parcela
            modelBuilder.Entity<CompraParcela>()
                .HasOne(cp => cp.Compra)
                .WithMany(c => c.CompraParcelas)
                .HasForeignKey(cp => cp.IdCompra)
                .OnDelete(DeleteBehavior.Cascade); 

            modelBuilder.Entity<CompraParcela>()
                .HasOne(cp => cp.Fatura)
                .WithMany(f => f.CompraParcelas)
                .HasForeignKey(cp => cp.IdFatura)
                .OnDelete(DeleteBehavior.Restrict); 
            // modelo Fatura

            modelBuilder.Entity<Fatura>()
                .HasKey(f => f.IdFatura);

            modelBuilder.Entity<Fatura>()
                .HasOne(f => f.Cliente)
                .WithMany()
                .HasForeignKey(f => f.IdCliente);

            // Model de Pagamento

            modelBuilder.Entity<Pagamento>()
                .HasKey(p => p.IdPagamento);
            
            modelBuilder.Entity<Pagamento>()
            .HasOne(p => p.Fatura)
            .WithMany()
            .HasForeignKey(p => p.IdFatura);

            modelBuilder.Entity<Pagamento>()
            .HasOne(p => p.Fatura)
            .WithMany(f => f.Pagamentos)
            .HasForeignKey(p => p.IdFatura)
            .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Pagamento>()
                .HasOne<Compra>()
                .WithMany()
                .HasForeignKey(p => p.IdCompra)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Pagamento>()
                .HasIndex(p => p.IdCompra);
        }

        // Por enquanto, sem DbSets - vamos adicionar depois
        // Quando criar os modelos, descomente as linhas abaixo:
        public DbSet<Empresa> Empresas { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Compra> Compras { get; set; }
        public DbSet<CompraParcela> CompraParcelas { get; set; }
        public DbSet<Produto> Produtos { get; set; }
        public DbSet<CompraItem> CompraItens { get; set; }
        public DbSet<Fatura> Faturas { get; set; }
        public DbSet<Pagamento> Pagamentos { get; set; }
    }
}