using Microsoft.EntityFrameworkCore;
using PropostaMS.Modelos;

namespace PropostaMS.Infraestrutura.Contexto
{
    public class SqlContexto : DbContext
    {
        public SqlContexto(DbContextOptions<SqlContexto> option ): base( option ) {
        
        }
        public DbSet<Cliente> Cliente { get; set; }
        public DbSet<Erro> Erro { get; set; }

    }
}
