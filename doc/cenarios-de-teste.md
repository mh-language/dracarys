# Cenários de teste do Dracarys

Os cenários verificam os fluxos do Drogon, do Three-Eyed Raven, do Gendry e do Samwell Tarly, além da integração entre eles. Use um monorepo de teste, automações com resultados reproduzíveis e um banco SQLite isolado por cenário. Para os testes do ciclo diário do Samwell Tarly, controle o relógio e o fuso horário. Para testes de concorrência, sincronize o início dos agentes para que disputem o mesmo trabalho.

Execute os cenários comuns no Linux com Docker e no Windows nativo. Use uma automação Console compatível com o perfil de cada ambiente e uma automação Windows Forms de teste para validar a sessão de desktop no Windows. [Arquitetura e fluxos](solucao.md) · [Fixtures de teste](fixtures-de-teste.md).

## Drogon (execução)

```gherkin
# language: pt
Funcionalidade: Executar automações legadas

  Cenário: EX-01 Executar uma automação Console sob demanda
    Dado que uma automação Console está habilitada, com perfil compatível e versão sincronizada
    Quando Operações solicita a execução pelo NGINX e consulta o resultado
    Então a API do Dracarys registra o comando no SQLite
    E o Drogon inicia a automação diretamente e grava o sucesso associado ao comando
    E a consulta devolve o resultado da mesma execução

  Cenário: EX-02 Executar uma automação Windows Forms na sessão dedicada
    Dado que há uma automação Windows Forms de teste
    E o Drogon roda na sessão de desktop dedicada do Windows
    Quando o Drogon recebe o comando de execução
    Então o Drogon inicia a automação nessa mesma sessão
    E a automação lê o valor esperado na tela de teste
    E o resultado fica associado ao comando no SQLite

  # EX-03 (execução no horário agendado) e EX-04 (agendador desativado) foram
  # removidos em 2026-12-06, por decisão do usuário: o Dracarys não agenda
  # execuções, e um horário vem de um agendador externo que chama a API (EX-01).
  # Os IDs EX-03 e EX-04 não são reaproveitados.

  Cenário: EX-05 Selecionar apenas automações habilitadas na instância
    Dado que há comandos pendentes no SQLite para as automações A e B
    E somente A está habilitada na instância
    Quando o Drogon busca trabalho
    Então o Drogon seleciona o comando de A
    E o comando de B permanece disponível para uma instância que atende B

  Cenário: EX-06 Impedir a execução com um perfil incompatível
    Dado que o perfil de uma automação habilitada exige um runtime ou arquitetura indisponível na instância
    Quando o Drogon verifica o perfil antes da execução
    Então o Drogon impede o início da automação
    E informa qual requisito do perfil está indisponível

  Cenário: EX-07 Respeitar o limite de execuções simultâneas
    Dado que o limite é de uma execução simultânea
    E há dois comandos pendentes, sendo o primeiro para uma automação de teste deliberadamente lenta
    Quando o Drogon processa a fila
    Então há no máximo uma execução ativa
    E a execução do segundo comando começa após a conclusão do primeiro
    E cada resultado fica vinculado ao comando correspondente

  Cenário: EX-08 Registrar a falha após atingir o limite de tentativas
    Dado que o Drogon tem um timeout por tentativa e um limite de duas tentativas
    E a política de teste admite nova tentativa após timeout
    Quando a automação ultrapassa o timeout nas duas tentativas
    Então o Drogon registra os dois timeouts
    E devolve a falha do comando ao atingir o limite configurado

  Cenário: EX-09 Abrir uma issue quando a falha exige correção
    Dado que uma execução apresenta uma falha reproduzível que atende aos critérios de correção do cenário
    Quando o Drogon avalia a falha
    Então o resultado fica registrado no SQLite
    E o Drogon abre uma issue no monorepo com corpo padronizado, automação afetada e falha observada
    E o Three-Eyed Raven recebe o número da issue e o identificador da execução

  Cenário: EX-10 Registrar a indisponibilidade temporária da aplicação
    Dado que a aplicação está temporariamente indisponível
    E a política de teste classifica essa indisponibilidade como falha transitória
    Quando o Drogon avalia a falha e aplica a política configurada
    Então o resultado da execução indica falha transitória
    E há zero novas issues de correção vinculadas a essa execução
```

## Three-Eyed Raven (sincronização)

```gherkin
# language: pt
Funcionalidade: Sincronizar o monorepo de automações

  Cenário: MO-01 Preparar a cópia local na primeira sincronização
    Dado que a instalação ainda não tem uma cópia local do monorepo
    E o monorepo está acessível e tem uma branch configurada
    Quando o Three-Eyed Raven executa a primeira sincronização
    Então a cópia local contém o commit da branch configurada
    E esse commit fica disponível para o Drogon

  Cenário: MO-02 Manter a versão quando o remoto não mudou
    Dado que a cópia local e a branch remota estão no mesmo commit
    Quando o Three-Eyed Raven consulta o GitHub
    Então o ciclo termina com o mesmo commit disponível para execução

  Cenário: MO-03 Preservar a versão de uma execução em andamento
    Dado que uma execução iniciada com o commit A ainda está em andamento
    E a branch remota recebeu o commit B
    Quando o Three-Eyed Raven sincroniza B e o Drogon inicia um novo comando
    Então a execução em andamento termina usando A
    E a nova execução usa B

  Cenário: MO-04 Preservar a última versão válida após falha de sincronização
    Execute este cenário uma vez com falha no git fetch e outra com falha no git pull.

    Dado que há uma cópia local válida no commit A
    E a operação Git sob teste está configurada para falhar
    Quando o Three-Eyed Raven tenta sincronizar o monorepo
    Então o erro de sincronização fica registrado
    E o commit A continua disponível para novas execuções

  Cenário: MO-05 Registrar uma falha no primeiro clone
    Dado que a instalação ainda não tem uma cópia local do monorepo
    E o clone do monorepo está configurado para falhar
    Quando o Three-Eyed Raven tenta a primeira sincronização
    Então o erro fica registrado
    E o monorepo consta como indisponível para execução

  Cenário: MO-06 Sincronizar após uma falha transitória
    Dado que o Three-Eyed Raven está configurado para no máximo duas tentativas
    E a primeira tentativa de sincronização falha de forma elegível para nova tentativa
    Quando a segunda tentativa termina com sucesso
    Então o Three-Eyed Raven disponibiliza o commit sincronizado
    E encerra o ciclo

  Cenário: MO-07 Recuperar o pull request após perda da confirmação
    Dado que o Three-Eyed Raven abriu o pull request para a candidata validada
    E a confirmação com o número e a URL se perdeu antes de chegar ao Gendry
    Quando o Gendry reenvia a solicitação com o mesmo identificador
    Então o monitor devolve o número e a URL do pull request existente
    E há um único pull request para a candidata
    E o Gendry marca a issue como Em revisão ao receber a confirmação

  Cenário: MO-08 Receber uma solicitação para um commit diferente do validado
    Dado que a branch publicada passou a apontar para outro commit
    Quando o Three-Eyed Raven processa a solicitação de abertura do pull request
    Então solicita nova validação ao Gendry
    E nenhum pull request é aberto e a issue segue Em andamento
```

## Gendry (correção)

```gherkin
# language: pt
Funcionalidade: Preparar correções para revisão

  Cenário: CO-01 Encaminhar uma correção validada ao monitor para abertura do pull request
    Dado que há uma issue padronizada para uma automação habilitada, com evidências e uma correção reproduzível
    Quando o Gendry assume a issue, cria a branch a partir da base configurada e prepara a correção
    Então a issue passa para Em andamento antes da primeira edição
    E o Gendry publica a branch validada e solicita a abertura ao Three-Eyed Raven
    E o Three-Eyed Raven abre o pull request e devolve o número e a URL ao Gendry
    E o pull request referencia a issue e inclui os resultados das verificações
    E a issue passa para Em revisão após a confirmação do pull request

  Cenário: CO-02 Reservar a issue com exclusividade entre instâncias do Gendry
    Dado que duas instâncias do Gendry podem processar a mesma issue disponível
    Quando ambas tentam reservar a issue simultaneamente
    Então exatamente uma instância recebe a reserva
    E somente essa instância modifica o código e solicita ao monitor a abertura do pull request

  Cenário: CO-03 Encontrar novamente uma issue em revisão
    Dado que a issue está em revisão e tem um pull request vinculado
    Quando o Gendry volta a encontrar a issue
    Então a issue permanece em revisão
    E a issue mantém somente o pull request já vinculado

  Cenário: CO-04 Encontrar uma issue de uma automação desabilitada na instância
    Dado que há uma issue válida para uma automação fora do conjunto habilitado na instância
    Quando o Gendry lê o corpo da issue
    Então a issue permanece disponível para outra instância
    E a instância atual deixa a issue sem nova reserva, mudança de estado ou pull request

  Cenário: CO-05 Identificar dados insuficientes no corpo da issue
    Execute este cenário com o identificador da automação ausente e com um identificador inexistente.
    O tratamento no GitHub depende da regra em aberto.

    Dado que a issue contém o corpo da variante sob teste
    Quando o Gendry interpreta o corpo da issue
    Então o Gendry identifica o problema com os dados da automação antes de editar o código

  Cenário: CO-06 Validar a versão candidata da automação
    Dado que a validação de uma correção candidata exige executar a automação
    E as versões base e candidata produzem resultados diferentes
    Quando o Gendry solicita a validação com o perfil indicado
    Então o Drogon executa a versão candidata com esse perfil
    E o Gendry recebe o resultado dessa execução e o inclui na solicitação ao monitor

  Cenário: CO-07 Obter uma correção pelo CLI
    Repita a homologação com cada CLI habilitado.

    Dado que o modo CLI está configurado com um subprocesso de teste que produz uma alteração conhecida
    Quando o Gendry chama o CLI configurado
    Então o subprocesso recebe o diretório da branch de trabalho da issue
    E o Gendry valida a alteração e registra o resultado da verificação

  Cenário: CO-08 Obter uma proposta de correção pela API
    Dado que o modo API está configurado e o fornecedor simulado devolve uma alteração válida
    Quando o Gendry solicita uma proposta e recebe a resposta
    Então o Gendry interpreta e aplica a alteração à branch da issue
    E valida o resultado
    E publica a branch e solicita ao monitor a abertura do pull request para revisão

  Cenário: CO-09 Tratar uma falha do fornecedor de IA
    Execute este cenário com credencial inválida e com uma resposta de indisponibilidade.

    Dado que o fornecedor configurado apresenta a falha sob teste
    Quando o Gendry tenta obter a alteração
    Então a falha fica registrada com sua causa
    E as tentativas respeitam o limite e a política configurados
    E a issue mantém um estado coerente com a política de falhas
    E são abertos zero pull requests para a tentativa sem correção

  Cenário: CO-10 Recuperar a reserva de uma instância do Gendry interrompida
    A condição e o prazo de recuperação dependem da política em aberto.

    Dado que uma instância do Gendry é interrompida depois da reserva e antes de receber a confirmação do pull request
    Quando uma segunda instância tenta assumir a issue e a rotina de recuperação entra em ação
    Então somente a primeira instância tem permissão de editar enquanto sua reserva está válida
    E há apenas um responsável ativo após a recuperação
```

## Samwell Tarly (migração)

```gherkin
# language: pt
Funcionalidade: Portar automações legadas para o .NET moderno no Linux

  Cenário: MI-01 Processar uma automação por dia e por monorepo
    Dado que duas instâncias do Samwell Tarly atendem ao mesmo monorepo e usam o mesmo horário e fuso
    E há duas automações elegíveis para migração
    Quando chega o horário de migração e ambas tentam iniciar o ciclo
    Então apenas uma instância obtém a reserva para a data local
    E apenas uma automação é selecionada e avaliada nessa data
    E um reinício durante o processamento retoma a mesma automação e o mesmo commit
    E a outra automação continua elegível para o ciclo do dia seguinte

  Cenário: MI-02 Portar Windows Forms para Console e abrir o pull request
    Dado que a automação .NET Framework Windows Forms permite substituir a entrada da interface por argumentos
    E as dependências são compatíveis com o perfil Linux de destino
    Quando a candidata Console em .NET moderno compila, passa nos testes e no analisador de plataforma no Linux
    Então o Samwell Tarly publica a branch de migração com o manifesto no tipo Console e no perfil Linux de destino
    E o Samwell Tarly solicita ao Three-Eyed Raven a abertura do pull request
    E o Three-Eyed Raven abre um único pull request com a avaliação, as verificações e o roteiro de validação
    E o histórico registra o número e a URL do pull request
    E depois do merge e da sincronização o Drogon executa a versão migrada no perfil Linux

  Cenário: MI-03 Bloquear a migração quando a conversão para Console é inviável
    Dado que a automação Windows Forms tem uma interação gráfica indispensável
    Quando o Samwell Tarly tenta convertê-la em Console
    Então o histórico registra a interação que impediu a conversão
    E o monorepo tem zero branches de migração e zero pull requests produzidos por essa tentativa

  Cenário: MI-04 Registrar um bloqueio de migração
    Dado que uma dependência transitiva da automação selecionada exige o .NET Framework e carece de substituição compatível
    E há outra automação elegível no mesmo monorepo
    Quando o Samwell Tarly avalia a solução
    Então o histórico registra a dependência, o projeto que a usa e a incompatibilidade observada
    E o monorepo tem zero pull requests produzidos por essa tentativa
    E a outra automação fica para um ciclo posterior

  Cenário: MI-05 Recuperar uma publicação interrompida
    Dado que a candidata passou nas verificações e a publicação foi interrompida depois do push da branch de migração
    Quando o Samwell Tarly retoma o mesmo ciclo
    Então reutiliza a branch existente depois de conferir o commit
    E há um único pull request para a migração

  Cenário: MI-06 Bloquear a migração quando a candidata usa API exclusiva do Windows
    Dado que a candidata Console em .NET moderno compila
    E o analisador de compatibilidade de plataforma aponta uma API exclusiva do Windows
    Quando o Samwell Tarly verifica a candidata no Linux
    Então o histórico registra a API, o local de uso e a saída do analisador
    E o monorepo tem zero pull requests produzidos por essa tentativa

  Cenário: MI-07 Preservar o histórico de migração entre ciclos
    Dado que a primeira tentativa de migrar uma automação ficou bloqueada por uma dependência incompatível
    E um commit posterior substitui a dependência por uma versão compatível
    Quando o Samwell Tarly migra essa automação em outro dia, abre o pull request e depois reinicia
    Então o histórico mantém registros distintos para as duas datas e os dois commits de origem
    E o registro anterior preserva o motivo do bloqueio
    E o novo registro preserva as verificações, a branch, o commit verificado e o número e a URL do pull request

  Cenário: MI-08 Selecionar automações legadas de qualquer versão
    Dado que as automações elegíveis usam .NET Framework 3.5, .NET Core 2.1, .NET 6 e o .NET de destino
    E nenhuma delas tem pull request de migração
    Quando o Samwell Tarly seleciona a automação do dia
    Então seleciona a automação .NET Framework 3.5
    E as automações .NET Core 2.1 e .NET 6 continuam elegíveis para os ciclos seguintes
    E a automação no .NET de destino nunca é selecionada

  Cenário: MI-09 Respeitar a decisão humana sobre o pull request
    Dado que uma automação tem um pull request de migração aberto
    E outra automação teve o pull request de migração fechado sem merge no commit de origem atual
    Quando o Samwell Tarly seleciona a automação do dia
    Então nenhuma das duas é selecionada
    E a automação do pull request fechado volta a ser elegível depois de um novo commit de origem
```

## Integração e implantação

```gherkin
# language: pt
Funcionalidade: Integrar os agentes e implantar a solução

  Cenário: IN-01 Rastrear uma falha da execução ao pull request
    Dado que há uma automação sincronizada com uma falha corrigível reproduzível
    E o Gendry está configurado para atender a automação
    Quando Operações inicia a execução pelo fluxo normal
    Então o resultado no SQLite, a issue no GitHub e o pull request são rastreáveis à mesma falha
    E o Three-Eyed Raven consta como autor do pull request aberto para revisão humana

  Cenário: IN-02 Executar novamente após integrar uma correção
    Dado que uma automação falhava antes da correção
    E a correção já foi integrada à branch monitorada
    Quando o Three-Eyed Raven sincroniza a branch e Operações executa novamente a automação
    Então o Drogon usa o commit da correção e obtém o resultado esperado
    E a execução anterior conserva o resultado e a versão originais

  Cenário: IN-03 Instalar e executar nas modalidades suportadas
    Repita este cenário em EC2 Linux, EC2 Windows, Linux on-premises e Windows on-premises.

    Dado que o mesmo pacote versionado está disponível e o host de teste está preparado
    Quando a equipe instala a modalidade correspondente e solicita uma execução sob demanda
    Então a API ASP.NET Core responde pelo gateway externo
    E o runtime ASP.NET Core 11 e os componentes .NET exigidos pelos perfis habilitados estão disponíveis na instalação
    E o SQLite e os quatro agentes MHL funcionam quando habilitados na instância
    E a automação de teste executa e seu resultado fica disponível na API
    E no Windows a automação Windows Forms de teste também executa na sessão dedicada

  Cenário: IN-04 Identificar erros de configuração na inicialização
    Execute este cenário com uma variável obrigatória ausente e com um timeout em formato inválido.

    Dado que a configuração do agente contém o erro sob teste
    Quando o agente é inicializado
    Então a validação identifica a variável e o problema antes de iniciar o fluxo

  # IN-05 adaptado em 2026-12-06: a execução vem da API, porque o Dracarys não agenda execuções.
  Cenário: IN-05 Executar uma automação gráfica pedida pela API após reinicialização
    Dado que a instalação Windows tem uma política homologada para preparar a sessão dedicada
    E a máquina reiniciou
    Quando Operações solicita pela API a execução de uma automação gráfica
    Então o Drogon roda na sessão gráfica prevista pela política e inicia a automação
    E o resultado fica disponível no SQLite

  Cenário: IN-06 Restringir a abertura de pull requests ao monitor
    Dado que cada agente usa sua própria credencial do GitHub
    Quando a equipe verifica as permissões das credenciais no monorepo de teste
    Então somente a credencial do Three-Eyed Raven pode criar pull requests
    E as credenciais dos demais agentes permitem a publicação de suas issues ou branches conforme o papel de cada um

  Cenário: IN-07 Incluir na imagem o SDK alvo informado
    Dado que a equipe informa um SDK compatível com a automação e de versão principal diferente da API
    Quando monta a imagem Docker com DRACARYS_DOTNET_SDK_VERSION
    Então a imagem contém o SDK informado e o manifesto registra a versão instalada
    E a API inicia com o runtime ASP.NET Core 11
    E a automação compila com o SDK do perfil e executa no runtime correspondente

  Cenário: IN-08 Exigir a indicação do SDK alvo
    Dado que o argumento DRACARYS_DOTNET_SDK_VERSION está ausente
    Quando a equipe tenta montar a imagem Docker
    Então o build é interrompido e a mensagem de erro identifica DRACARYS_DOTNET_SDK_VERSION
```

## Critérios ainda em definição

- **Drogon.** Fechar as evidências obrigatórias e a política de classificação e retentativa de falhas. Os cenários EX-08 a EX-10 usam regras explícitas nos dados de teste enquanto essas decisões estão em aberto.
- **Gendry.** Fechar o modelo de issue, o tratamento de dados insuficientes, as verificações que condicionam a solicitação do pull request e a recuperação de reservas. Esses pontos afetam os critérios finais de CO-01, CO-05, CO-09 e CO-10.
- **Notificações entre agentes.** Definir o transporte após avaliar o A2A e homologar a entrega, a identificação dos remetentes e a recuperação da confirmação em MO-07.
- **Samwell Tarly.** Homologar as ferramentas de migração com uma automação .NET Framework real, do porte para o perfil Linux de destino até o merge do pull request e a execução no Drogon.
- **Implantação.** Homologar os perfis Windows e .NET, a preparação da sessão gráfica após reinicialização e as combinações de fornecedor e modo CLI ou API. As respostas simuladas em CO-07 e CO-08 permitem verificar o fluxo, e a homologação com credenciais de teste confirma a integração real.

As fixtures detalham as entradas, os estados simulados e os resultados esperados. [Fixtures de teste](fixtures-de-teste.md).
