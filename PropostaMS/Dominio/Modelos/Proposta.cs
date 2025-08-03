
using PropostaMS.Enum;

namespace PropostaMS.Modelos
{
    public class Proposta
    {
        public Guid Id { get; set; }
        public decimal ValorOfertado { get; set; }
        public StatusProposta Status {get; set;}
    }
}
