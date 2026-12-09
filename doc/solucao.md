# Visão Geral

## Escopo

O Dracarys executa automações .NET legadas mantidas em um monorepo no GitHub. Quando uma execução falha por mudança na aplicação-alvo, o Dracarys abre uma issue e prepara uma correção da automação para revisão da equipe. Também tenta, uma vez por dia, portar uma automação legada (.NET Framework ou .NET anterior ao destino) para o .NET moderno no Linux e entrega o porte em um pull request para a equipe validar.

### Agentes MHL

| Agente | Função | Responsabilidades |
| --- | --- | --- |
| [Drogon](#passo-a-passo-do-drogon) | Executor | Executa as automações, registra os resultados, abre issues quando uma falha exige correção e comunica a abertura ao monitor. |
| [Three-Eyed Raven](#passo-a-passo-do-three-eyed-raven) | Monitor | Sincroniza o monorepo, recebe as notificações dos agentes e é o único agente autorizado a abrir pull requests. |
| [Gendry](#passo-a-passo-do-gendry) | Corretor | Investiga as falhas, valida e publica a candidata em uma branch e solicita ao monitor a abertura do pull request. |
| [Samwell Tarly](#passo-a-passo-do-samwell-tarly) | Migrador | Porta uma automação legada por dia por monorepo para o .NET moderno no Linux, mantém o histórico de migração, publica o porte em uma branch e solicita ao monitor a abertura do pull request. |

### Automações atendidas

As automações são aplicações .NET Console ou Windows Forms. Cada automação referencia um [perfil de execução](#perfis-de-execução-net) com o .NET Framework, o .NET Core ou o .NET moderno que exige.

| Tipo de automação | Linux com Docker | Windows nativo |
| --- | --- | --- |
| Console | Sim, quando o runtime e as dependências da automação são compatíveis com Linux. | Sim. |
| Windows Forms | Não. | Sim, na sessão de desktop dedicada. |

### Incluído

- **Execução.** Execução sob demanda pela API, com limites de tentativas, simultaneidade e timeout. O resultado fica no SQLite do Drogon e pode ser consultado pela API.
- **Sincronização do monorepo.** Clone e atualização da cópia local a partir da branch configurada, preservando a versão usada pelas execuções em andamento.
- **Triagem de falhas.** Classificação da falha e abertura de issue padronizada quando a automação exige correção.
- **Correção assistida por IA.** Reserva da issue, alteração por CLI ou API de IA, validação da versão candidata pelo Drogon e abertura de pull request pelo Three-Eyed Raven.
- **Migração de automações legadas.** Um ciclo por dia por monorepo seleciona até uma automação em .NET Framework ou em um .NET anterior ao destino, avalia suas dependências e tenta portá-la para o .NET moderno no Linux, convertendo Windows Forms em Console. Quando a candidata compila e passa nas verificações no Linux, o Three-Eyed Raven abre um pull request para uma pessoa da equipe validar a migração. O histórico preserva os resultados de todos os ciclos com automação selecionada.
- **Implantação.** Linux com Docker e Windows nativo, em EC2 e on-premises, a partir do mesmo pacote versionado.

### Fora do escopo

- **Integração das correções.** O Three-Eyed Raven abre o pull request. A equipe revisa e integra a correção.
- **Alteração das aplicações-alvo.** As correções e migrações se limitam ao código das automações no monorepo.
- **Outros tipos de automação.** Automações .NET que não sejam Console ou Windows Forms.
- **Licenças de terceiros.** O Windows e as aplicações de terceiros vêm da imagem homologada ou do ambiente de implantação.
- **Agendamento.** O Dracarys não agenda execuções. Quem precisa de uma execução num horário usa um agendador externo que chama a API, como o cron ou o Agendador de Tarefas do Windows. [Sem agendamento](#decisões-de-implementação).

## Restrições da solução

- **Linguagem de implementação.** A API HTTP é escrita em C# com ASP.NET Core sobre .NET 11. O restante do código próprio do Dracarys deve ser escrito em MHL, incluindo os agentes, os workflows e a lógica de instalação e operação. As automações .NET do monorepo são executadas, corrigidas e migradas como aplicações .NET. O Dracarys pode consumir ferramentas e serviços de terceiros e usar arquivos declarativos de configuração.
- **Abertura de pull requests.** A permissão de abertura de pull requests entre os agentes é exclusiva do Three-Eyed Raven. Os outros agentes notificam o monitor sobre seus resultados. [Notificações entre agentes](#notificações-entre-agentes).
- **Limitações do MHL.** Quando a linguagem ou o runtime impedir o atendimento de um requisito de um componente MHL, registre o impacto no projeto e prepare uma solicitação aos mantenedores com a versão testada, os passos para reproduzir a limitação, o comportamento observado e o esperado e os critérios de aceite. O requisito afetado fica pendente até existir uma forma de atendê-lo em MHL.

## Tecnologias

| Camada | Tecnologias |
| --- | --- |
| Agentes e workflows | MHL nos quatro agentes. [Referência do MHL](https://mh-language.github.io/mhl-core-runtime/Docs-Reference.dc.html), [skills para desenvolvimento em MHL](../.claude/skills/). |
| Entrada HTTP | Gateway externo à instalação, representado pelo NGINX no diagrama. |
| API e dados | ASP.NET Core Minimal APIs em .NET 11. A API acessa o SQLite do Drogon, que persiste comandos e resultados. Cada agente MHL mantém seu próprio banco SQLite. [Minimal APIs no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/apis?view=aspnetcore-11.0), [extensão de acesso a SQLite no MHL](https://github.com/mh-language/mhl-core-runtime/blob/main/src/mhl-packages/mhl.data.sqlite/README.md). |
| Repositório | Git na cópia local do monorepo. GitHub para o repositório, as issues e os pull requests. |
| Automações | .NET Framework, .NET Core e .NET moderno, com SDKs, runtimes e ferramentas de compilação definidos por [perfil de execução](#perfis-de-execução-net). |
| IA no Gendry | Claude Code, Codex CLI ou GitHub Copilot CLI, ou chamada direta às APIs da Anthropic e da OpenAI. [Investigação sobre CLIs e APIs de IA](#investigação-sobre-clis-e-apis-de-ia-no-mhl). |
| Implantação | Docker no Linux e instalação nativa no Windows, sem Docker. |

Os SDKs 8 e 9 chegaram ao fim do suporte da Microsoft em 10 de novembro de 2026 e não recebem mais atualizações de segurança. A permanência desses SDKs no pacote e o uso de runtimes fora do suporte pelos perfis legados seguem em aberto. [Fim do suporte do .NET 8 e do .NET 9](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/).

## Premissas

- **Autenticação da API.** A API aceita requisições sem autenticação em todas as rotas, inclusive na validação interna solicitada pelo Gendry. Se o ambiente exigir autenticação, ela ocorre fora da aplicação.
- **Monorepo.** As automações ficam em um único monorepo no GitHub. Cada automação tem um identificador e referencia um perfil de execução. Um índice na raiz, `dracarys.json`, lista as automações e os perfis que o Dracarys conhece, com o caminho do manifesto de cada automação e do arquivo de cada perfil; a automação pode ficar em qualquer pasta. Ver [Índice do monorepo](#decisões-de-implementação).
- **Instâncias autônomas.** Cada instância mantém sua cópia do monorepo, seus registros e um banco SQLite por agente habilitado. As instâncias compartilham as issues e os pull requests do monorepo, as reservas de correção e a reserva do ciclo diário de migração.
- **Conectividade.** A instância alcança as aplicações-alvo, o GitHub e, quando o Gendry está habilitado, o fornecedor de IA configurado.
- **Sessão gráfica no Windows.** As instâncias Windows que executam automações Windows Forms dispõem de uma sessão de desktop dedicada ao Drogon.

## Requisitos de configuração e entrega

- **Repositório.** A URL do monorepo, a branch monitorada pelo Three-Eyed Raven e as branches base das correções e das migrações são configuráveis por instância.
- **Automações habilitadas.** Cada instância define quais automações do monorepo executa e corrige. Instâncias diferentes podem atender conjuntos diferentes para dividir o trabalho. A configuração de migração define, por monorepo, quais automações o Samwell Tarly pode migrar.
- **Perfis .NET.** Cada instância define os perfis de execução que atende e as versões de SDK, runtime e .NET Framework correspondentes.
- **SDK alvo da imagem.** Quem prepara a imagem Docker deve informar a versão do SDK .NET para as automações no argumento de build obrigatório `DRACARYS_DOTNET_SDK_VERSION`. A versão escolhida deve ser compatível com os projetos habilitados e com a arquitetura da imagem. [Imagens oficiais do SDK .NET](https://github.com/dotnet/dotnet-docker/blob/main/README.sdk.md).
- **Variáveis de ambiente.** Cada agente recebe parâmetros operacionais e credenciais por variáveis de ambiente na inicialização. [Configuração por agente](#configuração-por-agente).
- **Credenciais mínimas.** Cada agente recebe somente as credenciais que usa. No GitHub, o Three-Eyed Raven lê o repositório e é o único agente com permissão para criar pull requests. O Drogon abre issues. O Gendry atualiza issues, publica branches e recebe a credencial do fornecedor de IA configurado. O Samwell Tarly publica as branches de migração, lê os pull requests e recebe a própria credencial do fornecedor de IA. Drogon, Gendry e Samwell Tarly têm cada um seu token para notificar o Three-Eyed Raven. [Permissões para criar pull requests](https://docs.github.com/en/rest/pulls/pulls#create-a-pull-request).
- **Pacote.** A entrega é um pacote único e versionado, com o instalador Windows, a imagem e os arquivos de implantação Docker para Linux e as instruções das duas modalidades. [Publicação em EC2 e on-premises](#publicação-em-ec2-e-on-premises).

## Publicação em EC2 e on-premises

A proposta é publicar um único arquivo versionado, `dracarys-<versão>.zip`, para EC2 e on-premises. O pacote oferece a mesma arquitetura em duas instalações autônomas, Linux com Docker e Windows nativo. Ambas incluem a API do Dracarys, SQLite, Git, Drogon, Three-Eyed Raven, Gendry e Samwell Tarly. O Drogon executa as automações diretamente nas duas instalações. As verificações do Samwell Tarly rodam no perfil Linux de destino, por isso ele fica habilitado só na instalação Linux. O ambiente fornece o gateway HTTP separadamente.

| Ambiente | Linux com Docker | Windows nativo |
| --- | --- | --- |
| AWS | Uma instância EC2 Linux com Docker. | Uma instância EC2 Windows com AMI homologada para os perfis selecionados. |
| On-premises | Uma máquina física ou VM Linux com Docker. | Uma máquina física ou VM Windows dedicada às automações. |

### Linux com Docker

O gateway externo encaminha as solicitações à API ASP.NET Core no contêiner. O NGINX fica fora da imagem Docker final. A API é compilada com o SDK .NET 11 e publicada para `net11.0`. A imagem final inclui o runtime ASP.NET Core 11 para iniciar a API e o SDK indicado para compilar as automações. O build registra no manifesto a versão efetivamente instalada. Se o argumento com o SDK alvo estiver ausente, o build é interrompido com uma mensagem que identifica o parâmetro. [Imagens do runtime ASP.NET Core](https://github.com/dotnet/dotnet-docker/blob/main/README.aspnet.md).

Os workflows MHL rodam no contêiner, onde o Drogon inicia as automações Console compatíveis com Linux. A implantação aplica as variáveis de ambiente de cada agente e mantém os arquivos SQLite, a cópia do monorepo e os registros em armazenamento persistente. A imagem versionada e o manifesto de implantação vêm no pacote. [Carregamento de imagens Docker a partir de arquivo](https://docs.docker.com/reference/cli/docker/image/load/).

### Windows nativo

O instalador executa os mesmos componentes e workflows diretamente no Windows, sem Docker. Para automações que exigem acesso à tela, o próprio Drogon roda na sessão de desktop dedicada e inicia a automação nessa sessão. Os componentes que independem do desktop podem iniciar em segundo plano. [Releases do MHL](https://github.com/mh-language/mhl-core-runtime/releases), [Sessões interativas no Windows](https://learn.microsoft.com/en-us/windows/win32/services/interactive-services).

No EC2, uma AMI aprovada deve ser compatível tanto com as automações quanto com a pilha Dracarys. O uso de uma imagem Windows legada importada depende também das regras de importação e licença. [AMIs Windows da AWS](https://docs.aws.amazon.com/ec2/latest/windows-ami-reference/windows-ami-versions.html), [Requisitos do VM Import/Export](https://docs.aws.amazon.com/vm-import/latest/userguide/prerequisites.html), [Licenciamento no VM Import/Export](https://docs.aws.amazon.com/vm-import/latest/userguide/licensing-considerations.html).

### Conteúdo e instalação do pacote

1. **Instalação nativa.** O instalador configura a API publicada e os demais processos, incluindo a inicialização do Drogon na sessão dedicada para os perfis que exigem desktop. O pacote inclui o binário MHL, o runtime ASP.NET Core 11 para a API e os SDKs e runtimes exigidos pelos perfis habilitados no Windows. Os arquivos SQLite de cada agente, o monorepo e os registros ficam em diretórios persistentes da instância. [Instalação do .NET no Windows](https://learn.microsoft.com/en-us/dotnet/core/install/windows).
2. **Entrada HTTP.** Nas duas modalidades, o gateway externo encaminha as requisições dos clientes ao endereço da API da instância.
3. **Configuração e verificação.** O pacote inclui manifesto da versão, modelos de variáveis por agente e instruções para habilitar os perfis .NET. A verificação inicial confirma a conectividade com o GitHub, o acesso à API pelo gateway, a leitura e a escrita de cada agente em seu próprio banco, o acesso às aplicações-alvo e a disponibilidade da sessão gráfica quando exigida.

### Configuração por agente

Os parâmetros são definidos por instância. Cada agente deve validar suas variáveis na inicialização e informar quais valores obrigatórios estão ausentes ou inválidos. Os modelos de implantação devem documentar as variáveis, os formatos aceitos e as unidades de tempo.

| Agente | Parâmetros operacionais em variáveis de ambiente |
| --- | --- |
| Drogon | Máximo de tentativas por trabalho, limite de trabalhos simultâneos e timeout por tentativa. |
| Three-Eyed Raven | Branch monitorada, intervalo da sincronização (o fuso horário fica reservado para uma agenda futura), máximo de tentativas, falhas elegíveis para retentativa e timeout por tentativa de sincronização. |
| Gendry | Máximo de tentativas por issue, limite de correções simultâneas e timeout por tentativa de correção. |
| Samwell Tarly | Habilitação, horário diário e fuso horário do monorepo, automações elegíveis, branch base das migrações, versão .NET de destino e perfil Linux de destino. |

O máximo de tentativas inclui a tentativa inicial. O Drogon aplica os limites de execução e o Gendry aplica os limites do fluxo de correção. As falhas elegíveis para retentativa no Drogon estão em "Decisões de implementação", no item "Execução no Drogon". Os valores padrão ficam em aberto.

### Perfis de execução .NET

Cada automação referencia um perfil com o sistema operacional e sua versão, a arquitetura do processo (`x86` ou `x64`), o runtime, a ferramenta de compilação quando necessária e os requisitos de desktop e dependências locais. O Drogon verifica a compatibilidade da instância com o perfil e inclui o commit do monorepo no trabalho. O Gendry usa o mesmo perfil para compilar ou testar a alteração quando necessário.

O pull request de migração troca o perfil da automação pelo perfil Linux de destino. Depois do merge, o Drogon executa a versão migrada como qualquer outra versão do monorepo, nas instâncias que habilitam a automação e esse perfil.

- **.NET Framework.** O perfil identifica a combinação homologada de Windows e Framework. O .NET Framework 3.5 é um recurso opcional do Windows Server nas versões compatíveis. A família 4.x admite uma versão instalada por sistema, com atualização no lugar. Uma combinação antiga incompatível com o Windows das outras automações pode exigir outra instalação completa e independente, desde que esse Windows também suporte a pilha Dracarys. [Versões e dependências do .NET Framework](https://learn.microsoft.com/en-us/dotnet/framework/install/versions-and-dependencies), [Instalação do .NET Framework no Windows](https://learn.microsoft.com/en-us/dotnet/framework/install/on-windows-and-server).
- **.NET moderno e .NET Core.** O perfil declara o runtime exigido pela aplicação e a versão do SDK utilizada para compilá-la. O `global.json` pode fixar o SDK da CLI nos projetos compatíveis. Antes de habilitar um perfil no Linux, verifique se o SDK indicado para a imagem atende ao projeto e se o runtime requerido pela automação está instalado. [Seleção do SDK com `global.json`](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json).
- **Dependências legadas.** O pacote inclui os pré-requisitos redistribuíveis necessários aos perfis homologados. Os componentes sujeitos a licenças próprias, como o Windows ou aplicações de terceiros, são fornecidos pela imagem homologada ou pelo ambiente de implantação.

A homologação deve verificar os fluxos de execução e correção em EC2 e on-premises nas duas modalidades. Em Linux, deve verificar uma automação Console compatível. Em Windows, deve verificar automações Console e Windows Forms, incluindo a retomada da sessão gráfica após reinicialização. A homologação da migração deve cobrir o porte de uma automação .NET Framework para o perfil Linux de destino, a abertura do pull request e a execução da versão migrada no Linux depois do merge. As versões mínimas de Windows e .NET e o mecanismo para preparar a sessão gráfica sem intervenção seguem em aberto.

## Arquitetura compartilhada entre Linux e Windows

O diagrama mostra a implantação Linux. No Windows, os componentes do agrupamento **Contêiner** rodam nativamente. Em ambos os ambientes, o cliente acessa a API por um gateway externo, representado pelo NGINX.

A API registra comandos e consulta resultados no banco do Drogon. O Three-Eyed Raven registra as sincronizações, as notificações recebidas e os pull requests abertos no próprio banco. O Gendry acompanha as tentativas de correção por issue. O Samwell Tarly preserva o histórico de migração no seu SQLite persistente. O controle compartilhado coordena as reservas por issue, por abertura de pull request e por ciclo diário de migração.

```mermaid
graph TB
    CLIENT[Cliente]
    HTTP[Gateway externo<br/>NGINX]
    GITHUB_ISSUES[(GitHub Issues)]
    GITHUB_REPO[(Repositório GitHub)]

    subgraph "Contêiner"
        API[API ASP.NET Core]
        MONOREPO[(Monorepo local)]
        subgraph "Drogon"
            DB_EXEC[(SQLite do Drogon)]
            subgraph "Sandbox"
                AGENTE(Drogon)
                Automacao[Automação .NET]
            end
            AGENTE -->|Executa| Automacao
        end
        subgraph "Three-Eyed Raven"
            AGENTM("Three-Eyed Raven")
            AGENTM -->|Registra sincronizações e pull requests| DB_MON[("SQLite do Three-Eyed Raven")]
        end
        subgraph "Gendry"
            AGENTC(Gendry)
            AGENTC -->|Registra tentativa de correção| DB_COR[(SQLite do Gendry)]
        end
        subgraph "Samwell Tarly"
            AGENTU(Samwell Tarly)
            AGENTU -->|Mantém o histórico de migração| DB_MIG[(SQLite do Samwell Tarly)]
        end
    end

    CLIENT <-->|HTTP| HTTP
    HTTP <-->|HTTP| API
    API -->|Registra comando| DB_EXEC
    DB_EXEC -->|Retorna resultado| API
    DB_EXEC -->|Entrega comando| AGENTE
    AGENTE -->|Grava resultado| DB_EXEC
    AGENTM -->|Fetch e pull| GITHUB_REPO
    AGENTM -->|Atualiza| MONOREPO
    MONOREPO -->|Fornece a versão da automação| AGENTE
    AGENTE -->|Abre issue quando há falha a corrigir| GITHUB_ISSUES
    GITHUB_ISSUES -->|Fornece issue| AGENTC
    GITHUB_REPO -->|Fornece a branch base| AGENTC
    AGENTC -->|Publica branch da candidata| GITHUB_REPO
    AGENTE -->|Notifica issue criada| AGENTM
    AGENTC -->|Solicita abertura de pull request| AGENTM
    AGENTM -->|Abre pull request| GITHUB_REPO
    AGENTM -->|Confirma o pull request| AGENTC
    AGENTU -->|Publica a branch de migração| GITHUB_REPO
    AGENTU -->|Solicita o pull request de migração| AGENTM
```

## Passo a passo do Drogon

Em *Game of Thrones*, Drogon é o maior dos três dragões de Daenerys Targaryen. Em Astapor, ele lança fogo ao ouvir “Dracarys”, a ordem em alto valiriano dada por Daenerys. A resposta ao comando inspira o nome do executor do Dracarys, que recebe as solicitações e inicia as automações. [Resumo do episódio em Astapor](https://www.westeros.org/GoT/Episode/And_Now_His_Watch_is_Ended/Episode_Spoilers/), [o comando “Dracarys” na série](https://www.gamespot.com/articles/dracarys-the-meaning-of-danys-dragon-command-in-ga/1100-6466664/).

1. **Buscar o comando de execução.** O Drogon busca em seu banco SQLite um comando pendente para uma automação habilitada na instância. Na execução sob demanda, o gateway externo encaminha a requisição do cliente à API, que registra o comando nesse banco. O Drogon não agenda execuções: uma execução num horário vem de um agendador externo que chama a API.
2. **Identificar e preparar a automação.** O Drogon seleciona o commit da automação no monorepo local mantido pelo Three-Eyed Raven, verifica a compatibilidade do perfil e prepara o ambiente .NET.
3. **Executar a automação.** O Drogon inicia diretamente a automação e coleta o resultado. No Windows, quando a automação exige desktop, a execução ocorre na sessão gráfica dedicada em que o Drogon está rodando.
4. **Registrar o resultado.** O Drogon grava em seu banco o resultado e as informações coletadas durante a execução, associados ao comando original. A API lê o resultado nesse banco e o devolve ao cliente pelo gateway externo.
5. **Avaliar a falha.** Se a execução falhar, o Drogon analisa o erro capturado para determinar se a automação precisa de correção. A avaliação deve distinguir mudanças na aplicação que exigem ajuste da automação de indisponibilidades temporárias.
6. **Abrir a issue de correção e notificar o monitor.** Quando a avaliação indicar necessidade de correção, o Drogon abre uma issue no GitHub do monorepo. O corpo segue o padrão da solução e identifica a automação afetada e a falha observada. O Drogon informa ao Three-Eyed Raven o número da issue e o identificador da execução. O Gendry usa a issue no GitHub para iniciar a correção.

O Drogon abre a issue só para as falhas cujo código está em `DROGON_ISSUE_FAILURES` e nunca abre uma segunda issue para a mesma execução. O corpo e os campos obrigatórios estão em "Decisões de implementação", no item "Correção no Gendry". As evidências capturadas estão no item "Execução no Drogon".

## Passo a passo do Three-Eyed Raven

Em *Game of Thrones*, o Three-Eyed Raven é um vidente que guia Bran Stark em visões do passado. Em uma delas, Bran vê seu pai ainda criança em Winterfell. Esse papel de observador inspira o nome do monitor do Dracarys, que acompanha as mudanças no GitHub e mantém a cópia local do monorepo sincronizada para as próximas execuções. [Episódio “Home” na HBO Max](https://www.hbomax.com/bb/en/show/4f6b4985-2dc9-4ab6-ac79-d60f0860b0ac/s6/e2-home/0e1c850f-d643-4b2f-b828-9c2e20f923a5), [resumo do episódio](https://winteriscoming.net/2016/05/02/book-readers-recap-game-of-thrones-episode-602-home/).

1. **Preparar a cópia local.** Ao iniciar um ciclo de sincronização, o Three-Eyed Raven verifica se existe uma cópia local do monorepo. Na primeira sincronização, clona o repositório do GitHub e seleciona a branch configurada.
2. **Consultar atualizações no GitHub.** Quando a cópia local já existe, o Three-Eyed Raven executa `git fetch` e compara o commit disponível localmente com o da branch remota.
3. **Atualizar o monorepo local.** Quando a branch remota tiver novos commits, o Three-Eyed Raven executa `git pull` para atualizar a cópia local.
4. **Disponibilizar a versão sincronizada.** Após a sincronização bem-sucedida, o Three-Eyed Raven disponibiliza a versão atualizada para novas execuções do Drogon. As execuções em andamento continuam usando a versão com que foram iniciadas.
5. **Tratar falhas de sincronização.** Se a sincronização da branch falhar, o Three-Eyed Raven registra o erro em seu banco SQLite e preserva a última versão sincronizada com sucesso. Se a falha ocorrer na primeira sincronização, registra que a branch ainda está indisponível para execução.

A branch de origem é a de `RAVEN_BRANCH`. O gatilho da sincronização é um intervalo: o ciclo seguinte começa `RAVEN_INTERVAL` depois do fim do anterior. A versão sincronizada fica disponível na ref local `refs/dracarys/available`, e o Drogon fixa o SHA dessa ref no início do processo de execução de cada comando, logo depois da reserva, e materializa a versão no diretório do comando. Assim, a sincronização seguinte não altera as execuções em andamento. Os detalhes estão em "Decisões de implementação", no item "Sincronização do monorepo".

## Passo a passo do Gendry

Em *Game of Thrones*, Gendry é um ferreiro que trabalha na forja de Winterfell. Ele fabrica armas de vidro de dragão e prepara uma sob medida a pedido de Arya Stark. Sua habilidade para criar uma peça adequada ao problema inspira o nome do corretor do Dracarys, que investiga a falha e prepara uma alteração de código para revisão. [A forja de Winterfell e o pedido de Arya](https://www.independent.co.uk/arts-entertainment/tv/game-of-thrones/game-of-thrones-season-8-episode-2-arya-weapon-gendry-dragonglass-note-hbo-a8880061.html), [a peça que Gendry entrega a Arya](https://www.gamespot.com/articles/game-of-thrones-heres-what-gendry-made-for-arya-st/1100-6466264/).

1. **Recuperar a issue de correção.** A criação de uma issue no GitHub do monorepo inicia o fluxo. O Gendry lê o corpo padronizado e identifica a automação afetada. Quando a automação está habilitada na instância, reúne as evidências disponíveis e segue para a reserva.
2. **Reservar a issue e marcá-la como Em andamento.** O Gendry solicita uma reserva atômica, identificada pelo repositório e pelo número da issue, no controle compartilhado entre instâncias. Se outra instância do Gendry já tem a reserva ou se a issue já está em revisão, o agente passa para outra issue disponível. Com a reserva confirmada, marca a issue como **Em andamento** no GitHub e registra a tentativa em seu banco SQLite antes de iniciar a correção.
3. **Preparar a branch de trabalho.** O Gendry atualiza sua cópia do monorepo com `git pull` e cria uma branch de trabalho para a correção a partir da branch base configurada.
4. **Investigar a falha.** O Gendry localiza o código da automação e compara o comportamento esperado com o descrito na issue para identificar o ajuste necessário.
5. **Implementar e verificar a alteração.** O Gendry aplica o ajuste e roda as verificações de código disponíveis. Quando a validação exige executar a própria automação, o Gendry solicita uma execução da versão candidata ao Drogon com o perfil correspondente. Registra os resultados para a equipe revisar.
6. **Publicar a candidata e solicitar o pull request.** O Gendry cria um commit, publica a branch com `git push` e envia ao Three-Eyed Raven a issue, as branches de origem e destino, o commit validado, a descrição da correção e os resultados das verificações.
7. **Confirmar o encaminhamento para revisão.** Após receber do monitor o número e a URL do pull request, o Gendry registra o encaminhamento no controle compartilhado e marca a issue como **Em revisão** no GitHub.

A issue precisa trazer os dados da falha que o Drogon grava no corpo. Uma issue sem esses dados, ou de uma automação desconhecida, recebe um comentário e não é corrigida. A branch base é a de `GENDRY_BASE_BRANCH`. Para pedir o pull request, a alteração precisa compilar e passar na validação da candidata pelo Drogon. Os estados são labels da issue. As reservas são refs no monorepo, com prazo, e outra instância assume a reserva vencida. Os detalhes estão em "Decisões de implementação", no item "Correção no Gendry".

## Passo a passo do Samwell Tarly

Na série, Samwell Tarly pesquisa registros antigos na Cidadela para entender problemas do presente. A pesquisa inspira o nome do agente que examina a estrutura e as dependências de cada automação antes de migrá-la. [A pesquisa de Samwell Tarly na Cidadela](https://time.com/4860875/game-of-thrones-samwell-tarly-citadel-dragonglass/).

1. **Reservar o dia e selecionar uma automação.** No horário e fuso configurados para o monorepo, o agente reserva um ciclo único para a data local. A reserva compartilhada permite apenas um ciclo ativo por monorepo, mesmo com várias instâncias. O agente seleciona uma automação legada habilitada para migração: uma automação em .NET Framework, de qualquer versão, ou em um .NET Core ou .NET moderno anterior ao destino. As automações em .NET Framework têm prioridade. Ficam de fora as automações com pull request de migração aberto e as que tiveram a migração bloqueada ou o pull request fechado sem merge no mesmo commit de origem. O agente grava o identificador e o commit de origem na reserva antes de iniciar a avaliação. Se faltar uma candidata elegível, encerra o ciclo. A seleção ocupa a vaga do dia mesmo em caso de falha ou bloqueio. Reinícios e retentativas retomam a mesma automação e o mesmo commit dentro do ciclo reservado.
2. **Avaliar a solução e suas dependências.** O agente examina todos os projetos da solução, as referências diretas e transitivas, os pacotes NuGet, as bibliotecas locais e nativas, COM, as APIs específicas do Windows, os requisitos de arquitetura e desktop e o que impede a execução no Linux, como o registro do Windows e os caminhos com `\`. Para cada dependência, registra a compatibilidade com o .NET moderno no Linux, uma substituição viável ou o bloqueio identificado. O destino é uma versão LTS do .NET moderno ainda em suporte, definida na configuração, no perfil Linux de destino. [Migração do .NET Framework para .NET](https://learn.microsoft.com/en-us/dotnet/core/porting/framework-overview).
3. **Portar a automação para o Linux.** O agente prepara a candidata em uma área de trabalho isolada, com o projeto convertido para o formato SDK e o framework de destino. Windows Forms não roda no Linux: para uma automação Windows Forms, o agente separa a lógica da interface e substitui as interações da própria automação por argumentos, configuração, saída e códigos de retorno, convertendo-a em Console. Se a conversão for inviável, ou se uma dependência da automação ou da aplicação-alvo exigir Windows ou sessão gráfica, a migração fica bloqueada: o agente registra o controle, a dependência ou o comportamento que a impediu e não publica a candidata. [Migração de Windows Forms](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/migration/).
4. **Verificar a candidata no Linux.** O agente compila a candidata no perfil Linux de destino, executa os testes do projeto, quando existem, e confere que o analisador de compatibilidade de plataforma do .NET (CA1416) não aponta nenhuma API exclusiva do Windows. A origem não é executada: uma automação legada pode nunca ter rodado no Linux nem no Drogon, e a equivalência de comportamento fica para a validação humana. Quando uma verificação falha, o agente registra a evidência e as condições para retomar o trabalho, e a migração fica bloqueada. [Analisador de compatibilidade de plataforma](https://learn.microsoft.com/en-us/dotnet/standard/analyzers/platform-compat-analyzer).
5. **Publicar a branch de migração.** O agente cria um commit com a candidata na branch de migração da automação, a partir da branch base configurada. O commit troca, no manifesto da automação, o tipo para Console e o perfil pelo perfil Linux de destino. O nome da branch vem da automação e do commit de origem, então uma publicação retomada usa a mesma branch.
6. **Solicitar o pull request.** O Samwell Tarly envia ao Three-Eyed Raven a automação, as branches de origem e destino, o commit verificado, a descrição da migração e os resultados das verificações. A descrição traz a avaliação das dependências, as mudanças feitas, a conversão de Windows Forms quando houve e um roteiro de validação: executar a versão migrada no Linux com dados reais e comparar o resultado com o da versão legada. O monitor abre o pull request e devolve o número e a URL. [Abertura de pull request pelo Three-Eyed Raven](#abertura-de-pull-request-pelo-three-eyed-raven).
7. **Validação humana.** Uma pessoa da equipe valida a migração no pull request e decide o merge. O merge substitui a versão legada na branch base; depois da sincronização, o Drogon executa a versão migrada no perfil Linux. Um pull request fechado sem merge deixa a automação fora da seleção até um novo commit de origem.

### Histórico de migração

O Samwell Tarly abre um registro no SQLite persistente para cada automação selecionada. O registro identifica o monorepo, a data local do ciclo, a automação, o commit de origem e o destino .NET. O agente registra as dependências avaliadas, as retentativas, as verificações, a conversão de Windows Forms em Console e o desfecho da migração. Quando há falha ou bloqueio, guarda a justificativa e as evidências. Quando há pull request, guarda a branch, o commit verificado e o número e a URL do pull request. Uma tentativa em outro dia gera um novo registro e preserva o resultado anterior.

## Notificações entre agentes

| Origem | Quando notifica o Three-Eyed Raven | Ação do monitor |
| --- | --- | --- |
| Drogon | Após abrir a issue de uma falha que exige correção. | Registra a relação entre issue e execução. |
| Gendry | Após validar a candidata e publicar seu commit na branch de correção. | Confere a candidata, abre o pull request e devolve seu número e URL. |
| Samwell Tarly | Após verificar a candidata e publicar a branch de migração. | Confere a candidata, abre o pull request de migração e devolve seu número e URL. |

Cada notificação identifica o remetente, o monorepo e a operação. O remetente registra a entrega pendente e usa o mesmo identificador nas retentativas. O monitor registra o resultado e devolve a mesma confirmação para entregas repetidas.

### Abertura de pull request pelo Three-Eyed Raven

1. O monitor verifica que a solicitação veio do Gendry ou do Samwell Tarly autorizado para o monorepo, confere a issue (na correção) ou a automação (na migração) e o destino e verifica se a branch de origem aponta para o commit validado. Se a branch mudou, o monitor solicita nova validação ao remetente.
2. Com a reserva de abertura para a issue, o monitor consulta o GitHub. Se já houver um pull request aberto para a candidata, recupera o número e a URL. Caso contrário, abre o pull request com o vínculo à issue, a descrição da correção e os resultados das verificações. A reserva impede que instâncias diferentes abram um pull request em paralelo para a mesma issue. Na migração, o pull request é único pela branch de migração e leva a descrição da migração e os resultados das verificações.
3. O monitor registra e devolve o número e a URL ao remetente. Até a confirmação, o encaminhamento permanece pendente; na correção, a issue fica **Em andamento**.

O A2A está em avaliação como transporte interno. A investigação verificou a descoberta da skill e a consulta do resultado no MHL. A prova de conceito ainda precisa validar a autorização por agente e a recuperação da resposta com estado persistente. [Comunicação A2A entre os agentes](comunicacao-a2a.md).

## Investigação sobre CLIs e APIs de IA no MHL

O MHL pode iniciar diferentes CLIs como subprocessos. O agente MHL define o executável, os argumentos, o diretório de trabalho, a entrada e o timeout, e recebe a saída do CLI. A integração usa uma configuração por fornecedor, pois os argumentos, a autenticação e os formatos de resposta diferem. [Skill MHL para agentes](../.claude/skills/mhl-agents/SKILL.md).

| Fornecedor | Execução não interativa | Instalação e autenticação |
| --- | --- | --- |
| Anthropic | Claude Code com `claude -p`. | A Anthropic documenta a instalação em contêiner Linux e em Windows nativo. Em automação, o CLI aceita `ANTHROPIC_API_KEY`. [Instalação](https://code.claude.com/docs/en/setup), [Contêineres](https://code.claude.com/docs/en/devcontainer), [Modo não interativo](https://code.claude.com/docs/en/headless), [Autenticação](https://code.claude.com/docs/en/authentication). |
| OpenAI | Codex CLI com `codex exec`. | A distribuição oficial oferece instalação Linux e Windows. O binário Linux pode integrar a imagem Docker. Para `codex exec`, a OpenAI documenta `CODEX_API_KEY` no processo que precisa da credencial. [Instalação](https://developers.openai.com/codex/cli), [Automação e autenticação](https://developers.openai.com/codex/noninteractive). |
| GitHub | GitHub Copilot CLI com `copilot -p`. | O GitHub documenta a montagem de uma imagem Docker com o binário Linux e a instalação nativa no Windows. A autenticação por `COPILOT_GITHUB_TOKEN` deve usar um token aceito pelo Copilot e respeitar a política da organização. O comando `gh` pode cuidar das operações de repositório, issues e pull requests. [Instalação](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/install-copilot-cli), [Docker](https://docs.github.com/en/copilot/how-tos/copilot-sdk/setup/backend-services), [Modo programático](https://docs.github.com/en/copilot/how-tos/copilot-cli/automate-copilot-cli/run-cli-programmatically), [Autenticação](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/authenticate-copilot-cli), [GitHub CLI](https://cli.github.com/manual/). |

### Integração por API

- **Inferência direta.** Uma ferramenta MHL pode usar `http.post` para chamar a Anthropic Messages API ou a OpenAI Responses API. Nesse modo, o Gendry fornece o contexto da issue e do código, interpreta a resposta e aplica e valida a alteração na branch de trabalho. A instalação pode usar esse caminho sem o CLI do fornecedor. [HTTP no MHL](../.claude/skills/mhl-language/references/stdlib.md#http), [Anthropic Messages API](https://platform.claude.com/docs/en/api/messages), [OpenAI Responses API](https://developers.openai.com/api/reference/resources/responses/methods/create).
- **SDK do agente.** O Claude Agent SDK, o Codex SDK e o Copilot SDK oferecem integração programática com os respectivos agentes. O Copilot SDK pode iniciar ou se conectar a um Copilot CLI em modo headless. O GitHub Models, que oferecia uma API de inferência, foi descontinuado em julho de 2026. [Claude Agent SDK](https://code.claude.com/docs/en/headless), [Codex SDK](https://developers.openai.com/codex/sdk/), [Copilot SDK](https://docs.github.com/en/copilot/how-tos/copilot-sdk/setup/backend-services), [Descontinuação do GitHub Models](https://docs.github.com/en/github-models).

### Aplicação no Dracarys

A proposta é selecionar o fornecedor e o modo de integração do Gendry por variáveis de ambiente, junto com modelo, timeout e limite de tentativas. Os três CLIs podem ser empacotados na mesma imagem Docker em suas versões Linux. O instalador Windows pode configurar as versões nativas dos CLIs habilitados. As credenciais são fornecidas na inicialização e cada integração recebe somente as credenciais que usa.

O Gendry entrega ao CLI o diretório de trabalho da issue ou recebe uma alteração proposta pela API. Em ambos os casos, o Gendry valida a alteração, publica a branch e solicita ao Three-Eyed Raven a abertura do pull request. O Drogon continua responsável por executar a automação quando o fluxo de validação exigir sua execução. O padrão é o Claude Code CLI, e os demais fornecedores e o modo API são selecionáveis por configuração, como diz o item "IA" de "Decisões de implementação".

### Verificações realizadas

- Em um teste local no macOS, o MHL iniciou Claude Code 2.1.330, Codex CLI 0.147.0 e GitHub Copilot CLI 1.0.110 como agentes `cli/*` e capturou a saída de `--version` de cada CLI.
- O runtime aceitou em `mhl lint` uma ferramenta com `http.post`, autenticação Bearer, corpo JSON e timeout. A política local bloqueou o servidor HTTP de teste e o acesso ao socket Docker. A homologação ainda deve confirmar a chamada autenticada a cada fornecedor, a execução na imagem Linux e no Windows nativo e a produção de uma alteração em um repositório de teste.

## Diagramas de sequência dos fluxos MHL

### Three-Eyed Raven e sincronização do monorepo

O Three-Eyed Raven sincroniza o monorepo em ciclos independentes da execução. Cada execução conserva a versão selecionada no início.

```mermaid
sequenceDiagram
    participant Monitor as Three-Eyed Raven
    participant DB as SQLite do Three-Eyed Raven
    participant GitHub
    participant Repo as Monorepo local

    alt Primeira sincronização
        Monitor->>GitHub: Clona a branch configurada
    else Cópia local já existe
        Monitor->>GitHub: Consulta a branch com git fetch
        opt Há novos commits
            Monitor->>GitHub: Atualiza a cópia com git pull
        end
    end

    alt Sincronização bem-sucedida
        Monitor->>Repo: Disponibiliza a versão para novas execuções
        Monitor->>DB: Registra a sincronização e o commit disponível
    else Falha na sincronização
        Monitor->>DB: Registra o erro
        Note over Monitor,Repo: Preserva a última versão válida, se houver
    end
```

### Drogon e execução da automação

```mermaid
sequenceDiagram
    actor Operacoes as Operações
    participant Gateway as Gateway externo
    participant API as API ASP.NET Core
    participant DB as SQLite do Drogon
    participant Executor as Drogon
    participant Repo as Monorepo local
    participant Automacao as Automação
    participant Issues as GitHub Issues
    participant Monitor as Three-Eyed Raven

    Note over Operacoes: Um agendador externo pode fazer a solicitação num horário
    Operacoes->>Gateway: Solicita execução
    Gateway->>API: Encaminha a solicitação
    API->>DB: Registra o comando pendente
    API-->>Gateway: Retorna 202 e URL de consulta
    Gateway-->>Operacoes: Devolve a resposta

    Executor->>DB: Busca comando de automação habilitada
    DB-->>Executor: Entrega o comando
    Executor->>Repo: Seleciona a versão da automação
    Repo-->>Executor: Disponibiliza o código
    Executor->>Executor: Prepara o ambiente .NET
    Executor->>Automacao: Inicia a automação
    Automacao-->>Executor: Devolve o resultado
    Executor->>DB: Grava o resultado no comando

    opt A execução falhou
        Executor->>Executor: Classifica a falha
        opt A falha exige correção
            Executor->>Issues: Abre issue com o corpo padronizado
            Issues-->>Executor: Confirma o número da issue
            Executor->>Monitor: Notifica a issue e a execução associada
        end
    end

    opt Operações consulta a execução
        Operacoes->>Gateway: Consulta pelo identificador
        Gateway->>API: Encaminha a consulta
        API->>DB: Lê estado e resultado
        DB-->>API: Retorna os dados da execução
        API-->>Gateway: Retorna estado e resultado
        Gateway-->>Operacoes: Entrega estado e resultado
    end
```

### Gendry e revisão da correção

A issue de correção inicia este fluxo. Se as verificações exigirem rodar a automação, o Gendry usa o [fluxo de validação da versão candidata](#validação-da-versão-candidata) antes de solicitar a abertura do pull request.

```mermaid
sequenceDiagram
    participant Corretor as Gendry
    participant DB as SQLite do Gendry
    participant Monitor as Three-Eyed Raven
    participant GitHub
    participant Reservas as Controle de reservas
    actor Equipe as Equipe revisora

    Corretor->>GitHub: Lê a issue e identifica a automação
    opt Automação habilitada na instância
        Corretor->>Reservas: Tenta reservar a issue
        alt Reserva confirmada
            Reservas-->>Corretor: Confirma a reserva exclusiva
            Corretor->>GitHub: Marca a issue como Em andamento
            Corretor->>DB: Registra a tentativa de correção
            Corretor->>GitHub: Atualiza sua cópia com git pull
            Corretor->>Corretor: Cria a branch, corrige e valida
            Corretor->>GitHub: Publica a branch da candidata
            Corretor->>Monitor: Solicita o pull request com o commit validado
            Monitor->>GitHub: Confere a candidata e procura o pull request existente
            opt Pull request ainda pendente de abertura
                Monitor->>GitHub: Abre o pull request vinculado à issue
            end
            Monitor-->>Corretor: Confirma o número e a URL do pull request
            Corretor->>Reservas: Registra o encaminhamento para revisão
            Corretor->>GitHub: Marca a issue como Em revisão
            Equipe->>GitHub: Revisa o pull request
        else Issue já reservada ou em revisão
            Reservas-->>Corretor: Informa que a issue está indisponível
            Corretor->>Corretor: Passa para outra issue disponível
        end
    end
```

### Validação da versão candidata

```mermaid
sequenceDiagram
    participant Corretor as Gendry
    participant API as API ASP.NET Core
    participant DB as SQLite do Drogon
    participant Executor as Drogon
    participant Automacao as Automação

    Corretor->>API: Solicita execução da candidata
    API->>DB: Registra versão e perfil de execução
    API-->>Corretor: Retorna 202 e URL de consulta
    Executor->>DB: Busca o comando de validação
    DB-->>Executor: Entrega versão e perfil
    Executor->>Automacao: Executa a versão candidata
    Automacao-->>Executor: Devolve o resultado
    Executor->>DB: Grava o resultado da validação
    Corretor->>API: Consulta o resultado
    API->>DB: Lê o resultado da validação
    DB-->>API: Retorna o resultado
    API-->>Corretor: Entrega o resultado para revisão
```

### Samwell Tarly e pull request de uma migração

```mermaid
sequenceDiagram
    participant Migrador as Samwell Tarly
    participant GitHub as Monorepo no GitHub
    participant DB as SQLite do Samwell Tarly
    participant Monitor as Three-Eyed Raven
    participant Equipe
    participant Drogon

    Migrador->>Migrador: Reserva o ciclo da data local e seleciona uma automação
    Migrador->>GitHub: Confere o commit de origem e os pull requests de migração da automação
    Migrador->>DB: Registra a seleção no histórico
    Migrador->>Migrador: Avalia as dependências e porta a automação
    Migrador->>Migrador: Compila, testa e analisa a candidata no perfil Linux de destino
    alt Candidata aprovada nas verificações
        Migrador->>GitHub: Publica a branch de migração
        Migrador->>DB: Registra as verificações e a branch
        Migrador->>Monitor: Solicita a abertura do pull request
        Monitor->>GitHub: Abre o pull request de migração
        Monitor-->>Migrador: Devolve o número e a URL
        Migrador->>DB: Registra o pull request
        Equipe->>GitHub: Valida a migração e faz o merge
        Monitor->>GitHub: Sincroniza a branch monitorada
        Monitor-->>Drogon: Disponibiliza a versão migrada
    else Migração bloqueada ou com falha
        Migrador->>DB: Registra a causa e as evidências
    end
```

## Decisões de implementação

Estas decisões fecham pontos que esta especificação deixa abertos. Os testes do MHL 3.0.0 e as verificações do 3.1.0, do 3.2.0, do 3.3.1 e do 3.5.1 que as sustentam estão em [`investigacao-mhl-3.md`](investigacao-mhl-3.md), e o plano completo está em [`specs/plano.md`](../specs/plano.md).

- **Runtime.** Os componentes MHL usam o MHL 3.5.1 e o pacote `mhl.data.sqlite` 1.0.1. O 3.1.0 atendeu as seis [solicitações](solicitacoes-mhl/) abertas durante o 3.0.0, o 3.2.0 atendeu a do mascaramento de valor em branco, o 3.3.1 atendeu a da saída das skills servidas, e o `mhl.a2a` 1.2.0, que o 3.5.1 lista, atendeu a do prazo das requisições A2A.
- **Idioma do código.** O código e os contratos são escritos em inglês: identificadores, arquivos, mensagens, bancos, variáveis de ambiente, API HTTP, códigos de falha, skills A2A, labels e refs. Esta especificação continua em português e cita os nomes em inglês. [Glossário de nomes](glossario.md).
- **Controle compartilhado.** As reservas usam refs atômicas `refs/dracarys/...` no próprio monorepo do GitHub. Criar uma reserva é um `git push --force-with-lease=<ref>:`, que tem um único vencedor. Assumir uma reserva é uma troca condicional pelo SHA esperado. Há reservas por issue, pelo ciclo diário de migração e para os bloqueios de migração. O pull request único se apoia no 422 do GitHub, seguido da busca do PR existente.
- **Notificações.** O Three-Eyed Raven roda um servidor A2A por remetente, cada um com seu token e só com a skill daquele remetente. O servidor em que a chamada chega identifica o remetente. O MHL 3.1.0 também pode identificar o chamador por um cabeçalho (`--principal-header`), mas o token é um só por servidor, e um remetente poderia se declarar outro; por isso o desenho por remetente continua. Uma tarefa A2A `failed` ou `rejected` é recusa definitiva. A falha passageira de uma skill do Raven, como o banco ocupado, volta como a resposta `{status: "retry", reason}`, que mantém a entrega pendente para reenvio com o mesmo identificador (decisão do usuário de 2026-12-06).
- **IA.** O Gendry usa por padrão o Claude Code CLI. Codex CLI, Copilot CLI, Anthropic Messages API e OpenAI Responses API são selecionáveis por configuração. O Samwell Tarly reutiliza o mesmo módulo, com credencial própria.
- **Correção no Gendry.**
  - **Issue de correção:** o Drogon abre a issue com a label `dracarys:fix` e a seção `## Failure data`, um bloco YAML com quatro campos obrigatórios: `automation_id`, `execution_id`, `executed_version` e `failure_code`. O Gendry lê o mesmo bloco.
  - **Dados insuficientes:**
    - sem `automation_id`, ou com uma automação fora do catálogo, qualquer instância sinaliza a issue;
    - uma automação conhecida, mas fora de `GENDRY_ENABLED_AUTOMATIONS`, é ignorada, sem nenhuma mudança na issue;
    - a falta de outro campo é sinalizada só pelas instâncias que habilitam a automação.

    Sinalizar é registrar o problema no SQLite e comentar na issue uma vez por versão do corpo, sem reserva, label nem edição de código. O comentário leva um marcador, para que várias instâncias não o repitam. Um corpo corrigido é lido de novo.
  - **Branch:** a correção fica em `fix/<issue>-<automação>`, criada a partir de `GENDRY_BASE_BRANCH`, que também é o destino do pull request.
  - **Verificações exigidas para o pull request:**
    - a alteração não é vazia e fica dentro da pasta da automação;
    - o projeto compila com `dotnet build`; o `msbuild` só roda no Windows, e fora dele a compilação fica com o Drogon, na validação;
    - a candidata passa na validação pelo Drogon, pela API interna, com o perfil da automação e a aplicação-alvo como ela está.

    Os resultados vão no pedido ao Three-Eyed Raven e no corpo do pull request. Os testes do projeto da automação não são exigidos (decisão do usuário de 2026-12-07).
  - **Estados no GitHub:** são labels da issue: `dracarys:fix` (issue de correção), `dracarys:in-progress` (**Em andamento**), `dracarys:in-review` (**Em revisão**) e `dracarys:fix-failed`, que tira a issue da fila até um humano remover a label.
  - **Reservas e recuperação:**
    - a reserva da issue é a ref `refs/dracarys/reservations/issue-<n>` e vale por `GENDRY_RESERVATION_TTL` (padrão `30m`), contado da última renovação;
    - o Gendry renova as reservas das tentativas em andamento a cada terço desse prazo;
    - vencida a reserva, outra instância a assume por troca condicional;
    - o dono antigo renova a reserva antes do push e antes de pedir o pull request; se a perdeu, desiste da tentativa e cancela o pedido pendente sem enviá-lo;
    - uma reserva **Em revisão**, com o pull request aberto, não vence;
    - na partida, a instância retoma as próprias tentativas em andamento;
    - uma tentativa que perdeu a reserva antes do encerramento não conta para `GENDRY_MAX_ATTEMPTS`, porque perder a reserva não é falha da correção.
  - **Falhas da IA:**
    - uma falha de credencial conta uma tentativa, libera a reserva e devolve a issue à fila, e a instância para de pegar issues até reiniciar;
    - as demais se repetem conforme `GENDRY_AI_RETRY_HTTP` até `GENDRY_MAX_ATTEMPTS`;
    - ao esgotar as tentativas, ou numa falha que não se repete, o Gendry comenta a causa, aplica `dracarys:fix-failed`, libera a reserva e não abre pull request.
  - **Validação nos dois layouts:** em produção, o Gendry não troca o layout da aplicação real. Por isso, só o teste de ponta a ponta confere a candidata também no layout original da aplicação simulada.

  As regras de dados insuficientes, de reserva, de falha da IA e de validação foram decididas pelo usuário em 2026-12-07.
- **Migração por pull request.** O Samwell Tarly porta para o .NET moderno no Linux as automações em .NET Framework, de qualquer versão, e em .NET Core ou .NET moderno anterior a `SAMWELL_TARGET_DOTNET`, com prioridade para o .NET Framework. A migração só conta quando a automação roda no Linux: Windows Forms precisa virar Console, e uma dependência que exige Windows bloqueia a migração. O Samwell não executa a origem nem compara resultados, porque uma automação legada pode nunca ter rodado no Drogon e muitas só rodam depois de portadas. As verificações automáticas são a compilação no perfil Linux de destino (`SAMWELL_TARGET_PROFILE`), os testes do projeto, quando existem, e o analisador CA1416 sem nenhuma API exclusiva do Windows. A validação do comportamento é humana: o Three-Eyed Raven abre o pull request da branch `migration/<automation>/<commit>`, e a equipe decide o merge. Não há tag, release nem catálogo de versões migradas; depois do merge, a versão migrada é a versão da branch base. Decisão do usuário de 2026-12-06.
- **Sem agendamento.** O Dracarys não agenda execuções: o Drogon executa só o que chega pela API, os pedidos de `POST /v1/executions` (origem `manual`) e as validações (origem `validation`). Quem precisa de uma execução num horário usa um agendador externo que chama a API pelo gateway, como o cron no Linux ou o Agendador de Tarefas do Windows, sem código do Dracarys. A orientação para esse agendador:
  - cada disparo envia uma `Idempotency-Key` própria do horário, por exemplo `<automação>-<AAAA-MM-DD>-<HHMM>`, para que um disparo repetido dentro da janela de retenção devolva o mesmo comando em vez de criar outro;
  - os parâmetros da automação, como a data de referência, são calculados pelo agendador e vão no corpo do pedido;
  - um disparo perdido com o agendador parado não é recuperado pelo Dracarys.

  Esta decisão (do usuário, de 2026-12-06) substitui o agendamento pelo sistema operacional de 2026-12-05, com o `supercronic` no serviço `drogon-scheduler`, o Agendador de Tarefas e o disparo que só enfileirava.
- **Drogon contínuo.** O Drogon fica ativo o tempo todo, como os demais agentes, e atende os comandos da API em segundos. Cada comando reservado roda em um processo de execução próprio, sem credenciais, que materializa a versão, compila, executa as tentativas e grava o resultado. A vaga de simultaneidade se libera quando esse processo termina, sem esperar os demais comandos. O limite é global e contado no banco, e cada reserva tem prazo: um processo de execução que morre deixa o comando órfão até o prazo vencer, e o Drogon o devolve à fila. A triagem, a abertura de issue e as notificações ficam no processo principal do Drogon, que guarda as credenciais.
- **Contrato da automação.** O Drogon passa os parâmetros e recebe o resultado por arquivos (`--dracarys-parameters <file>` e `--dracarys-result <file>`). O resultado traz `summary`, `data` e `failure.code` e vem junto do código de saída. A automação é compilada uma vez por comando, fora do timeout da tentativa.
- **Índice do monorepo.** A raiz do monorepo tem o índice `dracarys.json`, com dois objetos: `automations`, do id da automação para o caminho do seu manifesto, e `profiles`, do id do perfil para o caminho do seu arquivo. Os caminhos são relativos à raiz, com `/`. As regras:
  - só o que o índice lista entra no catálogo do Drogon; um manifesto ou um perfil fora do índice é ignorado;
  - a automação pode ficar em qualquer pasta: o manifesto se chama `dracarys.json`, a pasta dele é a pasta da automação, e o `project` do manifesto é relativo a ela;
  - o id que o índice dá à automação é igual ao `id` do manifesto, e o id do perfil é a chave no índice, não o nome do arquivo;
  - um manifesto ou um perfil ausente ou inválido, ou uma entrada inválida do índice, afeta só aquela automação ou aquele perfil, que fica fora do catálogo com o problema no log;
  - uma versão sem índice, ou com o índice inválido, não carrega catálogo: o Drogon mantém o catálogo anterior e registra o erro no log. Sem catálogo nenhum, a API continua respondendo 503 `CATALOG_UNAVAILABLE`.

  O processo de execução lê o índice da versão fixada para achar a pasta da automação e o perfil, e materializa só o índice, essa pasta e os perfis listados. Esta decisão é do usuário, de 2026-12-06.
- **Timeout da tentativa.** No Linux, o Drogon aplica o timeout de cada tentativa com `timeout -k <carência> <limite>` do GNU coreutils, que dá à automação uma carência para encerrar. O estouro vira a falha `TIMEOUT`. O timeout do `cmd.exec` do MHL serve de rede de segurança. No Windows, esse timeout do `cmd.exec` é o próprio timeout da tentativa, porque não há como pedir o encerramento a um processo sem console.
- **Sincronização do monorepo.**
  - O gatilho é o intervalo `RAVEN_INTERVAL`, contado do fim de um ciclo ao início do seguinte, de modo que dois ciclos nunca se sobrepõem. `RAVEN_TIME_ZONE` fica reservado para uma agenda futura: é validado quando definido, mas não é usado.
  - A cópia local fica em `DRACARYS_DATA_DIR/monorepo`. Cada ciclo faz o `git clone` na primeira vez e, depois, o `git fetch`, seguido do `git pull --ff-only` só quando a branch remota mudou. A versão disponível só avança no fim de um ciclo bem-sucedido, com `git update-ref refs/dracarys/available <sha>`, que é atômico.
  - Uma retentativa repete só a operação que falhou (clone, fetch ou pull), quando a classificação da falha está em `RAVEN_RETRY_FAILURES`, até `RAVEN_MAX_ATTEMPTS` tentativas no ciclo. `RAVEN_ATTEMPT_TIMEOUT` limita cada comando `git`.
  - Uma falha nunca apaga a cópia nem a versão disponível. Na primeira sincronização, o erro registra que o monorepo está indisponível para execução.
  - A estabilidade das execuções em andamento vem do Drogon: ele fixa o SHA de `refs/dracarys/available` no início do processo de execução do comando, logo depois da reserva, e materializa essa versão com `git archive` em `work/<command>/` (Fase 05). A extração usa o `bsdtar` (ver "Extração das versões").
- **Extensão SQLite.** O pacote `mhl.data.sqlite` 1.0.1 é fixado por URL e sha256 em `src/deployment/extensions.pin.json` e distribuído em bundle ao lado do binário do MHL, na imagem e no instalador Windows. Cada processo de agente escolhe o próprio banco, com o caminho lido da configuração no ponto de uso.
- **Credenciais.**
  - Cada credencial é lida no ponto de uso, marcada como segredo (`sensitive: true`), e fica fora de argv, logs e checkpoints.
  - Os comandos `git` com remoto recebem o token por um credential helper que lê a variável de ambiente. Antes dele vem um helper vazio, que impede o cofre de credenciais do sistema de gravar o token.
  - As credenciais com nome definido pelo Dracarys terminam em `_TOKEN` e são lidas sem valor padrão. O sufixo também entra na regra automática de mascaramento do MHL, uma segunda proteção além da marcação explícita.
  - Os processos que os agentes iniciam (builds, automações e CLIs de IA) não recebem as credenciais do agente: elas são removidas do ambiente do processo filho. Cada chamada mantém só a credencial de que precisa, como o token do `git` com remoto ou a chave do fornecedor de IA.
- **Fuso horário.** A hora local vem da conversão de fuso do próprio MHL (`time.format` com `zone:`), com a base de fusos embutida no `mhl`, igual no Linux e no Windows. Um fuso desconhecido é recusado na validação da configuração.
- **Idempotência da API.** A janela padrão de retenção das chaves `Idempotency-Key` é de 24 horas, ajustável por `DRACARYS_API_IDEMPOTENCY_RETENTION`. Dentro dela, a mesma chave com o mesmo conteúdo, na mesma operação, devolve o identificador do comando original, e com outro conteúdo devolve 409 `IDEMPOTENCY_CONFLICT`. O conteúdo é o corpo canonizado pela RFC 8785 (JCS), com `parameters` vazio quando ausente, e comparado pelo SHA-256. Vinte e quatro horas cobrem as retentativas de um cliente ou do Gendry ao longo de um dia de operação, sem prender as chaves por tempo indeterminado. Depois da janela, a chave pode ser reutilizada: a API libera a chave vencida da linha antiga na mesma transação em que grava o novo comando, porque o índice único do SQLite não distingue a janela.
- **Testes.** Os dublês que servem HTTP (GitHub, aplicação-alvo e fornecedor de IA simulados) são escritos em C#, como ferramental de teste, fora da regra que reserva o código próprio ao MHL.
- **Execução no Drogon.**
  - **Versão:** o Drogon fixa a versão no início do processo de execução de cada comando, logo depois da reserva. Uma execução em andamento nunca troca de versão.
  - **Evidências de cada execução:**
    - o resultado da automação, com o código de saída, gravado no comando;
    - uma linha por tentativa, com início, fim, desfecho, código e mensagem da falha e código de saída;
    - o log do processo de execução, `DRACARYS_DATA_DIR/logs/worker/<command>.log`, com o fim do stdout e do stderr de cada tentativa (os últimos 2000 caracteres) e o desfecho;
    - na falha de compilação, o fim da saída do build na mensagem da falha.
    
    A pasta de trabalho é removida depois do fim do comando, e não há captura de tela.
  - **Retentativa:** só se repetem as falhas listadas em `DROGON_RETRY_FAILURES`, até `DROGON_MAX_ATTEMPTS` tentativas contando a inicial. Sem a variável, nenhuma falha se repete.
    - Encerram o comando de uma vez as falhas antes da primeira tentativa (versão indisponível, automação ausente, manifesto inválido, perfil incompatível e falha de compilação) e um resultado inválido.
    - Um comando órfão volta para a fila enquanto ainda tiver tentativas, e a tentativa interrompida conta.
- **Extração das versões.** O Drogon extrai a versão materializada e as candidatas do Gendry com o `bsdtar` (libarchive), que é o `tar.exe` do Windows e vai na imagem Linux pelo pacote `libarchive-tools`. O GNU tar do Ubuntu 26.04, a base da imagem do .NET 11, não cria pastas aninhadas quando a imagem `linux/amd64` roda emulada pelo Rosetta num Mac arm64 (Docker Desktop), porque usa a chamada `openat2`, que o Rosetta não implementa. Assim, o mesmo programa extrai as versões no Linux, no Windows e no ambiente de teste.
- **Implantação Linux.** O Docker Compose tem um serviço por processo, todos da mesma imagem: API, Drogon, sincronização do Three-Eyed Raven, um servidor A2A por remetente, Gendry e Samwell Tarly. Cada agente tem um serviço de validação da configuração, que roda antes dele.

## Cenários de teste

Os cenários descrevem as precondições, os gatilhos e os resultados esperados dos fluxos MHL e da implantação. O plano do MVP prevê como primeiro passo o teste local em Docker de uma aplicação Console .NET. [Plano do MVP](mvp.md), [cenários de teste do Dracarys](cenarios-de-teste.md).

## Contrato HTTP da API

O contrato OpenAPI 0.1.0 define a criação assíncrona de comandos, a consulta de execuções pelo identificador e a solicitação interna de validação da versão candidata pelo Gendry. A API ASP.NET Core devolve `202 Accepted` e `Location` após persistir o comando no SQLite. O Drogon em MHL processa o comando e grava o resultado consultado pela API. [Contrato OpenAPI](openapi.yaml).
