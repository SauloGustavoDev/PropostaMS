using Microsoft.EntityFrameworkCore;
using PropostaMS.Aplicacao.Servicos;
using PropostaMS.Infraestrutura.Contexto;

Host.CreateDefaultBuilder(args)
    .ConfigureServices((hostContext, services) =>
    {
        // Configura banco de dados
        services.AddDbContext<SqlContexto>(options =>
            options.UseSqlite(hostContext.Configuration.GetConnectionString("localDb")));

        services.AddRabbitMqApp(hostContext.Configuration);

    })
    .Build()
    .Run();
