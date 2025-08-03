using MassTransit;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Retry;
using PropostaMS.Dominio.Evento;
using PropostaMS.Dominio.Eventos;
using PropostaMS.Dominio.Utils;
using PropostaMS.Infraestrutura.Contexto;
using PropostaMS.Modelos;

namespace PropostaMS.Aplicacao.Servicos
{
    public class CriarPropostaConsumidor : IConsumer<CriarPropostaEvento>
    {
        private readonly SqlContexto _sqlContexto;
        private readonly IPublishEndpoint _bus;
        private readonly AsyncRetryPolicy _retryPolicy;
        private readonly ILogger<CriarPropostaConsumidor> _logger;

        public CriarPropostaConsumidor(SqlContexto contexto, IPublishEndpoint bus, ILogger<CriarPropostaConsumidor> logger)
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

        public async Task Consume(ConsumeContext<CriarPropostaEvento> context)
        {
            Cliente cliente;
            try
            {

                cliente = _sqlContexto.Set<Cliente>()
                .AsNoTracking()
                .Include(x => x.Proposta)
                .FirstOrDefault(x => x.Id == context.Message.idCliente);

                if (cliente == null)
                    throw new Exception($"Cliente com Id {context.Message.idCliente} não encontrado.");



                var proposta = PropostaUtils.GerarProposta(cliente.Renda);
                if (cliente.Proposta == null || cliente.Proposta.Count == 0)
                    cliente.Proposta = new List<Proposta>();
                cliente.Proposta.Add(proposta);
                await _retryPolicy.ExecuteAsync(async () =>
                {
                    await _sqlContexto.AddAsync(proposta);
                    _sqlContexto.Update(cliente);
                    await _sqlContexto.SaveChangesAsync();
                });

                await _retryPolicy.ExecuteAsync(() => _bus.Publish(new PropostaCriadaEvento { Id = proposta.Id }));

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar ClienteCriadoEvento");

                await _sqlContexto.AddAsync(PropostaUtils.SalvaErro(context.Message.idCliente, context.Message.GetType().Name, ex.Message, ex.StackTrace));
                await _retryPolicy.ExecuteAsync(() => _sqlContexto.SaveChangesAsync());
            }
        }
    }
}
