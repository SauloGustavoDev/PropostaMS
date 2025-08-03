using MassTransit;
using Polly;
using Polly.Retry;
using PropostaMS.Aplicacao.Servicos;
using RabbitMQ.Client;

namespace PropostaMS.Aplicacao.Servicos
{
    public static class RabbitMqApp
    {
        public static void AddRabbitMqApp(this IServiceCollection services, IConfiguration _config)
        {
            var retryPolicy = Policy
                            .Handle<Exception>()
                            .WaitAndRetry(3, retry => TimeSpan.FromSeconds(2));

            retryPolicy.Execute(() => TestaRabbitConnection(_config));


            services.AddMassTransit(busConfigurator =>
            {
                busConfigurator.AddConsumer<ClienteCriadoPropostaConsumidor>();
                busConfigurator.AddConsumer<CriarPropostaConsumidor>();

                busConfigurator.UsingRabbitMq((ctx, cfg) => {
                    cfg.Host(_config["RabbitConnection:host"], host =>
                    {
                        host.Username(_config["RabbitConnection:username"]);
                        host.Password(_config["RabbitConnection:password"]);
                    });

                    cfg.ReceiveEndpoint("cliente-criado-proposta", e =>
                    {
                        e.ConfigureConsumer<ClienteCriadoPropostaConsumidor>(ctx);
                    });
                    cfg.ReceiveEndpoint("gerar-proposta-cliente", e =>
                    {
                        e.ConfigureConsumer<CriarPropostaConsumidor>(ctx);
                    });

                });
            });
        }

        private static void TestaRabbitConnection(IConfiguration config)
        {
            var factory = new ConnectionFactory()
            {
                Uri = new Uri(config["RabbitConnection:host"]),
                UserName = config["RabbitConnection:username"],
                Password = config["RabbitConnection:password"]
            };

            using var connection = factory.CreateConnection();
            using var channel = connection.CreateModel();
        }
    }
}
