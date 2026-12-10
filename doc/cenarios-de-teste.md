# Cenários de teste do Dracarys

Os cenários são o critério de aceite do comportamento descrito em [`solucao.md`](solucao.md). Os dados de cada um estão em [`fixtures-de-teste.md`](fixtures-de-teste.md). Os IDs das versões anteriores (MO-03, MO-07, MO-08 e os das outras áreas) saíram com a redução de escopo de 2026-12-09 e não são reaproveitados.

## Three-Eyed Raven (sincronização)

```gherkin
# language: pt
Funcionalidade: Sincronizar o monorepo de automações

  Cenário: MO-01 Preparar a cópia local na primeira sincronização
    Dado que a instalação ainda não tem uma cópia local do monorepo
    E o monorepo está acessível e tem uma branch configurada
    Quando o Three-Eyed Raven executa a primeira sincronização
    Então a cópia local contém o commit da branch configurada
    E esse commit fica disponível em refs/dracarys/available

  Cenário: MO-02 Manter a versão quando o remoto não mudou
    Dado que a cópia local e a branch remota estão no mesmo commit
    Quando o Three-Eyed Raven consulta o GitHub
    Então o ciclo termina com o mesmo commit disponível

  Cenário: MO-04 Preservar a última versão válida após falha de sincronização
    Execute este cenário uma vez com falha no git fetch e outra com falha no git pull.

    Dado que há uma cópia local válida no commit A
    E a operação Git sob teste está configurada para falhar
    Quando o Three-Eyed Raven tenta sincronizar o monorepo
    Então o erro de sincronização fica registrado
    E o commit A continua disponível

  Cenário: MO-05 Registrar uma falha no primeiro clone
    Dado que a instalação ainda não tem uma cópia local do monorepo
    E o clone do monorepo está configurado para falhar
    Quando o Three-Eyed Raven tenta a primeira sincronização
    Então o erro fica registrado
    E o monorepo consta como indisponível

  Cenário: MO-06 Sincronizar após uma falha transitória
    Dado que o Three-Eyed Raven está configurado para no máximo duas tentativas
    E a primeira tentativa de sincronização falha de forma elegível para nova tentativa
    Quando a segunda tentativa termina com sucesso
    Então o Three-Eyed Raven disponibiliza o commit sincronizado
    E encerra o ciclo
```

## Three-Eyed Raven (classificação)

```gherkin
# language: pt
Funcionalidade: Classificar as automações pendentes do monorepo

  Contexto:
    Dado que o Three-Eyed Raven sincronizou a branch main do monorepo de teste
    E o monorepo segue a estrutura automation/<id>/

  Cenário: CL-01 Classificar uma automação Console legada
    Dado que a automação legacy-console não tem dracarys.json
    E o monorepo não tem o índice dracarys.json
    Quando o Three-Eyed Raven classifica a versão disponível
    Então abre um pull request da branch dracarys/classification para main
    E o pull request cria automation/legacy-console/dracarys.json com kind console e o perfil windows-net48-x86-msbuild
    E cria profiles/windows-net48-x86-msbuild.json
    E cria o índice dracarys.json com a automação e o perfil

  Cenário: CL-02 Classificar uma automação Windows Forms legada
    Dado que a automação legacy-winforms não tem dracarys.json
    Quando o Three-Eyed Raven classifica a versão disponível
    Então o manifesto tem kind winforms e o perfil windows-net472-x86-msbuild-desktop
    E o perfil tem requires_desktop true

  Cenário: CL-03 Classificar automações em .NET moderno
    Dado que as automações sdk-console e sdk-winforms não têm dracarys.json
    Quando o Three-Eyed Raven classifica a versão disponível
    Então sdk-console recebe o perfil linux-net8.0-x64-dotnet com o runtime Microsoft.NETCore.App 8.0
    E sdk-winforms recebe o perfil windows-net8.0-x64-dotnet-desktop com o runtime Microsoft.WindowsDesktop.App 8.0

  Cenário: CL-04 Reaproveitar um perfil
    Dado que sdk-console e sdk-console-twin estão pendentes e levam ao mesmo perfil
    E legacy-console está pendente, e o índice já lista o perfil dela, windows-net48-x86-msbuild, usado pela automação classified
    Quando o Three-Eyed Raven classifica a versão disponível
    Então o pull request cria um único arquivo de perfil, profiles/linux-net8.0-x64-dotnet.json
    E não altera profiles/windows-net48-x86-msbuild.json

  Cenário: CL-05 Ignorar uma automação já classificada
    Dado que a automação classified tem dracarys.json
    Quando o Three-Eyed Raven classifica a versão disponível
    Então o pull request não altera automation/classified/dracarys.json
    E mantém a entrada de classified no índice

  Cenário: CL-06 Deixar de fora o que as regras não resolvem
    Dado que as automações two-executables, library-only, multi-target, wpf e property-reference estão pendentes
    Quando o Three-Eyed Raven classifica a versão disponível
    Então nenhuma delas recebe arquivo no pull request
    E o ciclo registra cada uma com o seu código de motivo
    E a descrição do pull request lista as cinco com o motivo
    E as demais automações pendentes são classificadas

  Cenário: CL-07 Não fazer nada quando não há pendentes
    Dado que todas as automações do monorepo têm dracarys.json
    Quando o Three-Eyed Raven classifica a versão disponível
    Então o ciclo termina como nothing_pending
    E nenhuma chamada é feita ao GitHub

  Cenário: CL-08 Manter o pull request aberto quando nada mudou
    Dado que o pull request da classificação está aberto
    E nem a versão disponível nem o conteúdo gerado mudaram
    Quando o Three-Eyed Raven classifica de novo
    Então a branch dracarys/classification não recebe push
    E nenhum pull request novo é aberto

  Cenário: CL-09 Atualizar o pull request aberto
    Dado que o pull request da classificação está aberto
    E a branch main recebeu uma automação pendente nova
    Quando o Three-Eyed Raven sincroniza e classifica
    Então a branch dracarys/classification passa a ter um commit sobre a nova versão disponível
    E o mesmo pull request lista também a automação nova
    E continua havendo um único pull request aberto

  Cenário: CL-10 Encerrar depois do merge
    Dado que o pull request da classificação recebeu merge em main
    Quando o Three-Eyed Raven sincroniza e classifica
    Então as automações do pull request estão classificadas
    E o ciclo não abre outro pull request para elas

  Cenário: CL-11 Não reabrir um pull request recusado
    Dado que o pull request da classificação foi fechado sem merge
    Quando o Three-Eyed Raven classifica sem mudança no conteúdo gerado
    Então o ciclo termina como declined e nenhum pull request é aberto
    Mas quando a branch main recebe uma automação pendente nova
    Então o Three-Eyed Raven abre um pull request novo

  Cenário: CL-12 Recusar um índice inválido
    Dado que o dracarys.json da raiz não é um objeto com automations e profiles
    Quando o Three-Eyed Raven classifica a versão disponível
    Então nenhum arquivo é gerado e nenhum pull request é aberto
    E o ciclo registra INVALID_INDEX
    E a sincronização continua normal

  Cenário: CL-13 Tentar de novo depois de uma falha do GitHub
    Dado que a criação do pull request responde HTTP 503
    Quando o Three-Eyed Raven classifica a versão disponível
    Então o ciclo termina como failed, com o erro registrado
    E o ciclo seguinte abre o pull request
```
