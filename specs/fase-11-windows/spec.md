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
Fase 10: pacote, manifesto e `verificar.mh`. Fases 03, 05 e 09: automações e fluxos.

## Cenários cobertos
- Escritos aqui e **pendentes de host Windows**: EX-02, IN-05, IN-03 (Windows on-premises e EC2 Windows), MI-02, MI-03 e MI-06.
- Coberto aqui: a lógica do instalador, pelo modo simulação.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F11-E01 | Instalador Windows: diretórios, binários, runtimes, serviço da API, tarefas agendadas e ACLs | `src/agentes/operacao/instalar-windows.mh` |
| F11-E02 | Desinstalador, que preserva os dados por padrão | `src/agentes/operacao/desinstalar-windows.mh` |
| F11-E03 | Modelos de variáveis do Windows | `src/implantacao/windows/modelos/*.env.modelo` |
| F11-E04 | Suporte do Drogon à sessão de desktop: perfil `requer_desktop`, detecção de sessão interativa, registro de stderr e do código de saída | `src/agentes/drogon/execucao.mh`, `src/agentes/comum/automacoes.mh` |
| F11-E05 | Automação Windows Forms e tela de teste com `DataGridView` (`Name="pedidos"` ou `"pedidos-v2"`) | `src/testes/monorepo-teste/automacoes/extrair-pedidos-winforms/`, `src/testes/TelaPedidosWinForms/` |
| F11-E06 | Roteiro de homologação Windows e EC2 | `specs/fase-11-windows/homologacao.md` |
| F11-E07 | Testes do instalador em modo simulação | `src/agentes/operacao/instalar-windows.test.mh` |

## Tarefas
- [ ] **F11-T01** Escrever `instalar-windows.mh` com a entrada `simular: bool` (padrão `false`). No modo simulação, devolve a lista ordenada de ações e comandos sem executar nada. As ações:
  1. Criar `C:\Dracarys\{bin,dados,config,logs}`, com o caminho configurável, e aplicar ACLs restritas em `config` e `dados`.
  2. Copiar `mhl.exe` 3.0.0, conferido por checksum, e o bundle `windows/amd64` de `src/implantacao/extensoes.pin.json` em `extensions\` ao lado do `mhl.exe` (F00-T08).
  3. Instalar os runtimes e SDKs dos perfis habilitados com `dotnet-install.ps1`, e o PowerShell 7 (`pwsh`), que o `relogio.mh` usa para converter fusos IANA (F00-T14).
  4. Publicar a API e registrá-la com `sc.exe create`, já que ela usa `UseWindowsService()`.
  5. Criar as tarefas com `schtasks`:
     - `ONSTART` para raven-sinc, os três raven-a2a, gendry e samwell, como conta de serviço;
     - `ONLOGON` do usuário da sessão dedicada para o drogon.

     Cada tarefa roda `cmd /c mhl run … --env-file C:\Dracarys\config\<agente>.env 1>> logs\<agente>.out 2>> logs\<agente>.err`, para registrar stderr e o código de saída.
  6. Rodar `verificar.mh`. (F11-E01)
- [ ] **F11-T02** Escrever `desinstalar-windows.mh`: remove as tarefas, o serviço e os binários, e mantém `dados` e `config`, salvo com `remover_dados=true`. Também tem o modo simulação. (F11-E02)
- [ ] **F11-T03** Escrever os modelos `.env` do Windows: caminhos `C:\…` e `--env-file` em vez de `env_file` do compose. Qualquer `--env-file` desliga o carregamento do `./.env` do diretório de trabalho (F00-T03), então não é preciso `NUL`. (F11-E03)
- [ ] **F11-T04** No Drogon:
  - um perfil com `requer_desktop=true` só executa quando o Drogon está em sessão interativa (`SESSIONNAME=Console` ou a detecção definida na homologação);
  - fora dela, a falha é `PERFIL_INCOMPATIVEL: sessão de desktop indisponível`;
  - a automação Windows Forms é iniciada diretamente, na mesma sessão;
  - a arquitetura `x86` é verificada;
  - o timeout da tentativa no Windows, onde não há o `timeout` do GNU (F00-T06). A forma é decidida na homologação: por exemplo, cada automação iniciada por `pwsh` com `Start-Process` e `Wait-Process -Timeout`, encerrando a árvore com `taskkill /T /F` e saindo com 124, ou execução de um item por vez com o `timeout:` do `cmd.exec`. (F11-E04)
- [ ] **F11-T05** Escrever a tela de teste Windows Forms, com a grade `pedidos` e o layout alterável, e a automação `extrair-pedidos-winforms` (`net48` x86), que lê a grade por UI Automation e devolve o mesmo resultado da fixture. (F11-E05)
- [ ] **F11-T06** Escrever `homologacao.md`, com o passo a passo e as evidências esperadas de cada cenário:
  - EX-02;
  - IN-05, com a política de autologon e a sessão dedicada a definir;
  - IN-03 Windows, on-premises e EC2 com AMI homologada;
  - MI-02, MI-03 e MI-06, com o Samwell validando a origem .NET Framework;
  - a retomada da sessão gráfica depois de reinício;
  - as pendências da Fase 00 no Windows: a extensão SQLite carregada do bundle, o `pwsh` 7 convertendo IDs IANA (com ICU) e lançando para fuso inválido, o timeout da tentativa do Drogon e a ausência de credenciais do agente no Gerenciador de Credenciais depois de um push (o Git for Windows configura `credential.helper=manager` no sistema).

  Ao fim, o resultado de cada cenário volta para o `progresso.md`. (F11-E06)
- [ ] **F11-T07** Escrever os testes do instalador em modo simulação, conferindo a lista exata de comandos (`sc.exe`, `schtasks` e `dotnet-install.ps1`) para uma configuração de exemplo, e a lógica de detecção de sessão com entradas simuladas. (F11-E07)
- [ ] **F11-T08** Incluir no `empacotar.mh` (Fase 10) os arquivos do Windows: instalador, desinstalador, modelos e o binário `mhl.exe` com as extensões do bundle `windows/amd64`.

## Resultado esperado
O pacote traz uma instalação Windows completa e coerente com a Linux. Em macOS, o lint e os testes do modo simulação passam. Em um host Windows, o roteiro de homologação basta para executar e registrar os cenários pendentes.

## Critérios de aceite
- **F11-CA01**
  - Dado `src/agentes/operacao`,
  - quando se roda `mhl lint` e `mhl test`,
  - então ambos passam.
- **F11-CA02**
  - Dada uma configuração de exemplo, com `simular=true`,
  - quando o instalador roda,
  - então a lista de ações tem, na ordem, a criação dos diretórios, a cópia dos binários, a instalação dos runtimes, o serviço da API, as tarefas `ONSTART` e `ONLOGON` com redirecionamento de saída, e a verificação inicial.
- **F11-CA03**
  - Dado o desinstalador em modo simulação sem `remover_dados`,
  - quando roda,
  - então nenhuma ação remove `dados` ou `config`.
- **F11-CA04**
  - Dado um perfil `requer_desktop=true` e o Drogon fora de sessão interativa, em entrada simulada,
  - quando avalia a compatibilidade,
  - então o resultado é `PERFIL_INCOMPATIVEL`, citando a sessão de desktop.
- **F11-CA05**
  - Dado o pacote gerado,
  - quando inspecionado,
  - então contém o instalador, o desinstalador, os modelos Windows e o `mhl.exe` com as extensões `windows/amd64`.
- **F11-CA06 (homologação, pendente de host)**
  - Dado um host Windows preparado,
  - quando se executa `homologacao.md`,
  - então EX-02, IN-05, IN-03 Windows, MI-02, MI-03 e MI-06 são registrados no `progresso.md` com evidências.

## Verificação
```sh
mhl lint src/agentes/operacao && mhl test src/agentes/operacao
mhl run src/agentes/operacao/instalar-windows.mh --input simular=true --dry-run
```
No host Windows, siga `specs/fase-11-windows/homologacao.md`.

## Fora do escopo e pendências
- A homologação real (EX-02, IN-05, IN-03 Windows e EC2, MI-02, MI-03 e MI-06), que depende de host Windows.
- O mecanismo de preparação da sessão gráfica sem intervenção (autologon e política) continua em aberto na `solucao.md`, e é decidido na homologação.
