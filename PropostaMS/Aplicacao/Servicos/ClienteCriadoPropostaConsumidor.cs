using CartaoMS.Dominio.Eventos;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Retry;
using PropostaMS.Infraestrutura.Contexto;
using Shared.Enum;
using Shared.Modelos;

namespace PropostaMS.Aplicacao.Servicos
{
    public class ClienteCriadoPropostaConsumidor : IConsumer<ClienteCriadoEvento>
    {
        private readonly SqlContexto _sqlContexto;
        private readonly IPublishEndpoint _bus;
        private readonly AsyncRetryPolicy _retryPolicy;
        private readonly ILogger<ClienteCriadoPropostaConsumidor> _logger;

        public ClienteCriadoPropostaConsumidor(SqlContexto contexto, IPublishEndpoint bus, ILogger<ClienteCriadoPropostaConsumidor> logger)
        {
            _sqlContexto = contexto;
            _logger = logger;
            _bus = bus;

            _retryPolicy = Policy
                .Handle<Exception>()
                .WaitAndRetryAsync(
                    retryCount: 3,
                    sleepDurationProvider: attempt => TimeSpan.FromSeconds(2),
                    onRetry: (exception, timeSpan, retryCount, context) =>
                    {
                        _logger.LogWarning(exception, $"Erro ao publicar evento (tentativa {retryCount}). Tentando novamente em {timeSpan.TotalSeconds} segundos.");
                    });
        }

        public async Task Consume(ConsumeContext<ClienteCriadoEvento> context)
        {
            Cliente cliente;
            try
            {
                if (context.Message.SimularErro)
                {
                    throw new Exception($"Erro ao gerar a proposta do cliente de Id:{context.Message.Id}");
                }

                cliente = _sqlContexto.Set<Cliente>()
                .AsNoTracking()
                .FirstOrDefault(x => x.Id == context.Message.Id);

                if (cliente == null)
                    throw new Exception($"Cliente com Id {context.Message.Id} não encontrado.");

               

                var proposta = GerarProposta(cliente.Renda);
                await _retryPolicy.ExecuteAsync(async () =>
                {
                    await _sqlContexto.AddAsync(proposta);
                    await _sqlContexto.SaveChangesAsync();
                });

                await _retryPolicy.ExecuteAsync(() => _bus.Publish(new PropostaCriadaEvento { Id = proposta.Id }));

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar ClienteCriadoEvento");

                await _sqlContexto.AddAsync(SalvaErro(context.Message.Id, context.Message.GetType().Name, ex.Message, ex.StackTrace));
                await _retryPolicy.ExecuteAsync(() => _sqlContexto.SaveChangesAsync());

                await _retryPolicy.ExecuteAsync(() =>
                       _bus.Publish(new PropostaFalhaEvento
                       {
                           ClienteId = context.Message.Id,
                           Motivo = ex.Message,
                           DataOcorrencia = DateTime.Now
                       })
                   );

            }

        }
        private Proposta GerarProposta(decimal renda)
        {
            return new Proposta
            {
                Id = Guid.NewGuid(),
                ValorOfertado = renda * 10,
                Status = StatusProposta.Pendente
            };
        }

        private Erro SalvaErro(Guid id, string tipo, string mensagem, string trace)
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
