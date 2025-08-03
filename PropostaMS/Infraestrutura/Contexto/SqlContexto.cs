using Microsoft.EntityFrameworkCore;
using Shared.Modelos;

namespace PropostaMS.Infraestrutura.Contexto
{
    public class SqlContexto : DbContext
    {
        public SqlContexto(DbContextOptions<SqlContexto> option ): base( option ) {
        
        }
        public DbSet<Proposta> Cliente { get; set; }

    }
}
