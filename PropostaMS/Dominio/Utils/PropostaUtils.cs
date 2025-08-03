using PropostaMS.Enum;
using PropostaMS.Modelos;

namespace PropostaMS.Dominio.Utils
{
    public static class PropostaUtils
    {
        public static Proposta GerarProposta(decimal renda)
        {
            return new Proposta
            {
                Id = Guid.NewGuid(),
                ValorOfertado = renda * 10,
                Status = StatusProposta.Pendente
            };
        }

        public static Erro SalvaErro(Guid id, string tipo, string mensagem, string trace)
        {
            return new Erro
            {
                Id = Guid.NewGuid(),
                ClienteId = id,
                Tipo = tipo,
                DtErro = DateTime.Now,
                Mensagem = mensagem,
                StackTrace = trace
            };
        }
    }
}
