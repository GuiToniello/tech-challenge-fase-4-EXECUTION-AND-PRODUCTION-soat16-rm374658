# language: pt-BR
Funcionalidade: Fluxo de produção da ordem de serviço
  Como mecânico da oficina
  Quero diagnosticar, executar e finalizar as ordens de serviço da fila de produção
  Para que o OS Service avance o status da ordem de serviço e o cliente acompanhe o andamento

  Contexto:
    Dado que a Management validou uma ordem de serviço com o serviço "Troca de Vela"

  @bdd
  Cenário: OS validada passa pelo diagnóstico e pela fila de execução até ser finalizada
    Quando o mecânico inicia o diagnóstico
    Então o evento "DiagnosticoIniciado" foi publicado 1 vez
    E a ordem de serviço está na etapa "EmDiagnostico" com o status 1
    Quando o OS Service altera o status da ordem de serviço de 1 para 2
    E o OS Service altera o status da ordem de serviço de 2 para 3
    Então a ordem de serviço não está na fila
    Quando o OS Service altera o status da ordem de serviço de 3 para 4
    Então a ordem de serviço está na fila na etapa "AguardandoExecucao"
    Quando o mecânico inicia a execução
    E o mecânico finaliza a execução
    Então o evento "ExecucaoFinalizada" foi publicado 1 vez
    E a ordem de serviço está na etapa "Finalizada" com o status 4
    E a ordem de serviço não está na fila
    E a linha do tempo registra "DiagnosticoIniciado, EntrouNaFila, ExecucaoIniciada, ExecucaoFinalizada"

  @bdd
  Cenário: Finalizar sem iniciar a execução é recusado e nada é publicado
    Dado que o OS Service alterou o status da ordem de serviço de 3 para 4
    Quando o mecânico finaliza a execução
    Então a ação é recusada com a mensagem "A execucao da ordem de servico precisa ser iniciada antes de ser finalizada."
    E o evento "ExecucaoFinalizada" foi publicado 0 vezes
    E a ordem de serviço está na fila na etapa "AguardandoExecucao"

  @bdd
  Cenário: Finalização repetida antes da confirmação publica de novo e depois é recusada
    Dado que o OS Service alterou o status da ordem de serviço de 3 para 4
    E o mecânico iniciou a execução
    E o mecânico finalizou a execução
    Quando o mecânico finaliza a execução
    Então o evento "ExecucaoFinalizada" foi publicado 2 vezes
    Quando o OS Service altera o status da ordem de serviço de 4 para 5
    E o mecânico finaliza a execução
    Então a ação é recusada com a mensagem "Somente ordem de servico em execucao pode ser finalizada."
    E o evento "ExecucaoFinalizada" foi publicado 2 vezes
    E a ordem de serviço está na etapa "Finalizada" com o status 5
