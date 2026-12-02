using Microsoft.AspNetCore.Http.HttpResults;
using Reqnroll;
using TechChallenge.Oficina.Execution.Entities.Features.Execucoes.Enums;
using TechChallenge.Oficina.Execution.Integration.Tests.Infrastructure;
using TechChallenge.Oficina.Execution.UseCases.Features.Eventos;
using TechChallenge.Oficina.Execution.UseCases.Features.Execucoes.ViewModels;
using Xunit;

namespace TechChallenge.Oficina.Execution.Integration.Tests.Bdd.Steps;

// Passos do FluxoProducao.feature. O Reqnroll cria um IntegrationTestFixture por cenario (injecao de contexto) e o descarta no fim.
// Os eventos da Management e do OS Service chegam pela EventosController (JSON do envelope SQS), o mecanico age pelos endpoints
// e o que iria para a fila e conferido no mock do publicador.
[Binding]
public sealed class FluxoProducaoSteps
{
    private readonly IntegrationTestFixture _fixture;
    private Guid _ordemServicoId;
    private object? _resposta;

    public FluxoProducaoSteps(IntegrationTestFixture fixture) => _fixture = fixture;

    [Given(@"^que a Management validou uma ordem de serviço com o serviço ""([^""]*)""$")]
    public async Task DadoQueAManagementValidouAOrdem(string servico)
        => _ordemServicoId = await CenarioOrdemServico.ValidarOrdemServicoAsync(_fixture, null, servico);

    // Status com os valores do contrato do OS Service (1 a 8), como chegam no OrdemServicoStatusAlterado
    [Given(@"^que o OS Service alterou o status da ordem de serviço de (\d+) para (\d+)$")]
    [When(@"^o OS Service altera o status da ordem de serviço de (\d+) para (\d+)$")]
    public async Task QuandoOOsServiceAlteraOStatus(int statusAnterior, int statusNovo)
        => Assert.Equal(
            ResultadoProcessamentoEvento.Processado,
            await CenarioOrdemServico.AlterarStatusAsync(_fixture, _ordemServicoId, statusAnterior, statusNovo));

    [When(@"^o mecânico inicia o diagnóstico$")]
    public async Task QuandoOMecanicoIniciaODiagnostico()
        => _resposta = await _fixture.CriarExecucoesEndpoints().IniciarDiagnostico(_ordemServicoId, CancellationToken.None);

    [When(@"^o mecânico inicia a execução$")]
    public async Task QuandoOMecanicoIniciaAExecucao()
        => _resposta = await _fixture.CriarExecucoesEndpoints().Iniciar(_ordemServicoId, CancellationToken.None);

    [When(@"^o mecânico finaliza a execução$")]
    public async Task QuandoOMecanicoFinalizaAExecucao()
        => _resposta = await _fixture.CriarExecucoesEndpoints().Finalizar(_ordemServicoId, CancellationToken.None);

    // No "Dado", a acao do mecanico faz parte do contexto e precisa dar certo
    [Given(@"^o mecânico iniciou a execução$")]
    public async Task DadoQueOMecanicoIniciouAExecucao()
    {
        await QuandoOMecanicoIniciaAExecucao();
        Assert.IsType<Ok<ExecucaoViewModel>>(_resposta);
    }

    [Given(@"^o mecânico finalizou a execução$")]
    public async Task DadoQueOMecanicoFinalizouAExecucao()
    {
        await QuandoOMecanicoFinalizaAExecucao();
        Assert.IsType<Ok<ExecucaoViewModel>>(_resposta);
    }

    // O que iria para o SQS: o tipo do envelope e o nome da classe do evento, e o grupo FIFO e a OS
    [Then(@"^o evento ""([^""]*)"" foi publicado (\d+) vez(?:es)?$")]
    public void EntaoOEventoFoiPublicado(string evento, int vezes)
        => Assert.Equal(vezes, _fixture.EventosPublisherMock.Invocations.Count(invocacao =>
            invocacao.Method.Name == "PublicarAsync"
            && invocacao.Arguments[0].GetType().Name == evento
            && Equals(invocacao.Arguments[1], _ordemServicoId)));

    [Then(@"^a ordem de serviço está na etapa ""([^""]*)"" com o status (\d+)$")]
    public async Task EntaoAOrdemEstaNaEtapaComOStatus(EtapaExecucao etapa, int status)
    {
        var execucao = Assert.IsType<Ok<ExecucaoViewModel>>(
            await _fixture.CriarExecucoesEndpoints().GetById(_ordemServicoId, CancellationToken.None)).Value!;

        Assert.Equal((int)etapa, execucao.Etapa);
        Assert.Equal(status, execucao.StatusOrdemServico);
    }

    [Then(@"^a ordem de serviço está na fila na etapa ""([^""]*)""$")]
    public async Task EntaoAOrdemEstaNaFilaNaEtapa(EtapaExecucao etapa)
        => Assert.Equal((int)etapa, Assert.Single(await ObterFilaAsync(), execucao => execucao.OrdemServicoId == _ordemServicoId).Etapa);

    [Then(@"^a ordem de serviço não está na fila$")]
    public async Task EntaoAOrdemNaoEstaNaFila()
        => Assert.DoesNotContain(await ObterFilaAsync(), execucao => execucao.OrdemServicoId == _ordemServicoId);

    [Then(@"^a ação é recusada com a mensagem ""([^""]*)""$")]
    public void EntaoAAcaoERecusada(string mensagem)
        => Assert.Equal(mensagem, Assert.IsType<BadRequest<Dictionary<string, string?>>>(_resposta).Value!["message"]);

    // Linha do tempo da producao (DynamoDB, aqui o fake em memoria), em ordem cronologica
    [Then(@"^a linha do tempo registra ""([^""]*)""$")]
    public async Task EntaoALinhaDoTempoRegistra(string tipos)
    {
        var historico = Assert.IsType<Ok<IReadOnlyCollection<EventoHistoricoExecucaoViewModel>>>(
            await _fixture.CriarExecucoesEndpoints().GetHistorico(_ordemServicoId, CancellationToken.None)).Value!;

        Assert.Equal(tipos.Split(", "), historico.Select(evento => evento.Tipo));
    }

    private async Task<IReadOnlyCollection<ExecucaoViewModel>> ObterFilaAsync()
        => Assert.IsType<Ok<IReadOnlyCollection<ExecucaoViewModel>>>(await _fixture.CriarExecucoesEndpoints().GetFila(CancellationToken.None)).Value!;
}
