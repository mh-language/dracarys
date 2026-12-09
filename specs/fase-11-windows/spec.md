# Fase 11: Instalação Windows nativa (escrita, homologação pendente de host)

## Objetivo
Escrever a modalidade Windows nativa da `solucao.md`, sem Docker:
- o instalador e o desinstalador em MHL;
- a API como serviço Windows;
- os agentes em segundo plano;
- o Drogon na sessão de desktop dedicada, para as automações Windows Forms;
- os modelos de variáveis do Windows;
- os perfis .NET Framework;
- o roteiro de homologação.

Tudo o que dá para conferir em macOS (lint, testes de lógica e modo simulação do instalador) é conferido aqui. A homologação real depende de um host Windows.

## Dependências
Fase 10: pacote, manifesto e `verify.mh`. Fases 03, 05 e 09: automações e fluxos.

## Cenários cobertos
- Escritos aqui e **pendentes de host Windows**: EX-02, IN-05 e IN-03 (Windows on-premises e EC2 Windows). Os cenários de migração saíram daqui em 2026-12-06: com a migração por pull request, eles rodam no Linux (Fase 09).
- Coberto aqui: a lógica do instalador, pelo modo simulação.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F11-E01 | Instalador Windows: diretórios, binários, runtimes, serviço da API, tarefas do Agendador de Tarefas para os agentes e ACLs | `src/agents/operations/install-windows.mh` |
| F11-E02 | Desinstalador, que preserva os dados por padrão | `src/agents/operations/uninstall-windows.mh` |
| F11-E03 | Modelos de variáveis do Windows | `src/deployment/windows/templates/*.env.template` |
| F11-E04 | Suporte do Drogon à sessão de desktop: perfil `requires_desktop`, detecção de sessão interativa, registro de stderr e do código de saída | `src/agents/drogon/lib/execution.mh`, `src/agents/common/automations.mh` |
| F11-E05 | Automação Windows Forms e tela de teste com `DataGridView` (`Name="orders"` ou `"orders-v2"`) | `src/tests/test-monorepo/automations/extract-orders-winforms/`, `src/tests/OrdersScreenWinForms/` |
| F11-E06 | Roteiro de homologação Windows e EC2 | `specs/fase-11-windows/homologacao.md` |
| F11-E07 | Testes do instalador em modo simulação | `src/agents/operations/install-windows.test.mh` |

## Tarefas
- [ ] **F11-T01** Escrever `install-windows.mh` com a entrada `simulate: bool` (padrão `false`). No modo simulação, devolve a lista ordenada de ações e comandos sem executar nada. As ações:
  1. Criar `C:\Dracarys\{bin,data,config,logs}`, com o caminho configurável, e aplicar ACLs restritas em `config` e `data`.
  2. Copiar `mhl.exe` 3.5.1, conferido por checksum, e o bundle `windows/amd64` de `src/deployment/extensions.pin.json` em `extensions\` ao lado do `mhl.exe` (F00-T08).
  3. Instalar os runtimes e SDKs dos perfis habilitados com `dotnet-install.ps1`. O `clock.mh` converte fusos IANA com a base embutida no `mhl`, sem PowerShell 7.
  4. Publicar a API e registrá-la com `sc.exe create`, já que ela usa `UseWindowsService()`.
  5. Criar as tarefas com `schtasks`:
     - `ONSTART` para raven-sync, `raven-a2a-drogon`, `raven-a2a-gendry` e gendry, como conta de serviço. O Samwell e o `raven-a2a-samwell` ficam fora da instalação Windows, porque as verificações da migração exigem o perfil Linux de destino;
     - para o Drogon, uma tarefa na sessão dedicada (só com o usuário conectado), criada por XML (`schtasks /create /xml`): no logon, ela roda o loop contínuo `drogon.mh`, com reinício automático se ele sair e `MultipleInstancesPolicy=IgnoreNew`.
     - O instalador não cria tarefas de execução agendada: o Dracarys não agenda execuções (decisão do usuário de 2026-12-06). Uma execução num horário vem de um agendador externo que chama a API, orientado no `INSTALL.md` (F10-T06).

     Cada tarefa roda `cmd /c mhl run … --env-file C:\Dracarys\config\<agent>.env 1>> logs\<agent>.out 2>> logs\<agent>.err`, para registrar stderr e o código de saída.
  6. Rodar `verify.mh`. (F11-E01)
- [ ] **F11-T02** Escrever `uninstall-windows.mh`: remove as tarefas, o serviço e os binários, e mantém `data` e `config`, salvo com `remove_data=true`. Também tem o modo simulação. (F11-E02)
- [ ] **F11-T03** Escrever os modelos `.env` do Windows: caminhos `C:\…` e `--env-file` em vez de `env_file` do compose. Qualquer `--env-file` desliga o carregamento do `./.env` do diretório de trabalho (F00-T03), então não é preciso `NUL`. (F11-E03)
- [ ] **F11-T04** No Drogon:
  - um perfil com `requires_desktop=true` só executa quando o Drogon está em sessão interativa (`SESSIONNAME=Console` ou a detecção definida na homologação);
  - fora dela, a falha é `PROFILE_INCOMPATIBLE: desktop session unavailable`;
  - a automação Windows Forms é iniciada diretamente, na mesma sessão;
  - a arquitetura `x86` é verificada;
  - o disparo do processo de execução com `Start-Process`, sem janela, na mesma sessão de desktop e sem as credenciais, voltando na hora como o `nohup … &` do Linux;
  - o timeout da tentativa no Windows, onde não há o `timeout` do GNU: o `timeout:` do `cmd.exec` com `on_timeout: "result"` (MHL 3.1.0) encerra a árvore da tentativa que estoura e devolve `timed_out: true`, que vira `TIMEOUT`. No Windows não há carência: o runtime encerra a árvore direto (F00-T06, revisto). (F11-E04)
- [ ] **F11-T05** Escrever a tela de teste Windows Forms, com a grade `orders` e o layout alterável, e a automação `extract-orders-winforms` (`net48` x86), que lê a grade por UI Automation e devolve o mesmo resultado da fixture. (F11-E05)
- [ ] **F11-T06** Escrever `homologacao.md`, com o passo a passo e as evidências esperadas de cada cenário:
  - EX-02;
  - IN-05 (uma execução gráfica pedida pela API depois da reinicialização), com a política de autologon e a sessão dedicada a definir;
  - IN-03 Windows, on-premises e EC2 com AMI homologada;
  - a retomada da sessão gráfica depois de reinício;
  - as pendências da Fase 00 e do MHL 3.1.0 no Windows: a extensão SQLite carregada do bundle, a conversão de fuso do `mhl` e a recusa de fuso inválido, o timeout da tentativa pelo `cmd.exec`, o disparo do processo de execução com `Start-Process`, a remoção das credenciais do ambiente dos processos filhos (no Windows os nomes não diferenciam maiúsculas) e a ausência de credenciais do agente no Gerenciador de Credenciais depois de um push (o Git for Windows configura `credential.helper=manager` no sistema).

  Ao fim, o resultado de cada cenário volta para o `progresso.md`. (F11-E06)
- [ ] **F11-T07** Escrever os testes do instalador em modo simulação, conferindo a lista exata de comandos (`sc.exe`, `schtasks` e `dotnet-install.ps1`) para uma configuração de exemplo, e a lógica de detecção de sessão com entradas simuladas. (F11-E07)
- [ ] **F11-T08** Incluir no `package.mh` (Fase 10) os arquivos do Windows: instalador, desinstalador, modelos e o binário `mhl.exe` com as extensões do bundle `windows/amd64`.

## Resultado esperado
O pacote traz uma instalação Windows completa e coerente com a Linux. Em macOS, o lint e os testes do modo simulação passam. Em um host Windows, o roteiro de homologação basta para executar e registrar os cenários pendentes.

## Critérios de aceite
- **F11-CA01**
  - Dado `src/agents/operations`,
  - quando se roda `mhl lint` e `mhl test`,
  - então ambos passam.
- **F11-CA02**
  - Dada uma configuração de exemplo, com `simulate=true`,
  - quando o instalador roda,
  - então a lista de ações tem, na ordem, a criação dos diretórios, a cópia dos binários, a instalação dos runtimes, o serviço da API, as tarefas `ONSTART` e `ONLOGON` com redirecionamento de saída, e a verificação inicial.
- **F11-CA03**
  - Dado o desinstalador em modo simulação sem `remove_data`,
  - quando roda,
  - então nenhuma ação remove `data` ou `config`.
- **F11-CA04**
  - Dado um perfil `requires_desktop=true` e o Drogon fora de sessão interativa, em entrada simulada,
  - quando avalia a compatibilidade,
  - então o resultado é `PROFILE_INCOMPATIBLE`, citando a sessão de desktop.
- **F11-CA05**
  - Dado o pacote gerado,
  - quando inspecionado,
  - então contém o instalador, o desinstalador, os modelos Windows e o `mhl.exe` com as extensões `windows/amd64`.
- **F11-CA06 (homologação, pendente de host)**
  - Dado um host Windows preparado,
  - quando se executa `homologacao.md`,
  - então EX-02, IN-05 e IN-03 Windows são registrados no `progresso.md` com evidências.

## Verificação
```sh
mhl lint src/agents/operations && mhl test src/agents/operations
mhl run src/agents/operations/install-windows.mh --input simulate=true --dry-run
```
No host Windows, siga `specs/fase-11-windows/homologacao.md`.

## Fora do escopo e pendências
- A homologação real (EX-02, IN-05, IN-03 Windows e EC2), que depende de host Windows.
- O mecanismo de preparação da sessão gráfica sem intervenção (autologon e política) continua em aberto na `solucao.md`, e é decidido na homologação.
