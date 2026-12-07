# Fase 10: Imagem Docker, implantação Linux e pacote versionado

## Objetivo
Completar a modalidade Linux com Docker da "Publicação em EC2 e on-premises" da `solucao.md`:
- a imagem final, com o SDK alvo obrigatório e o manifesto de versões;
- o compose de produção, com um serviço por processo;
- os modelos de variáveis por agente;
- a verificação inicial da instância;
- a geração do pacote único `dracarys-<version>.zip`.

## Dependências
Fases 01 a 09, com todos os agentes funcionando no E2E.

## Cenários cobertos
IN-07, IN-08 e IN-03 na variante Linux on-premises, simulada localmente. EC2 Linux fica pendente de conta AWS.

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F10-E01 | Dockerfile final | `src/deployment/docker/Dockerfile` |
| F10-E02 | Compose de produção (sem os dublês) e exemplo de configuração do gateway externo | `src/deployment/docker/compose.yml`, `src/deployment/docker/gateway-nginx.example.conf` |
| F10-E03 | Modelos de variáveis por agente e pela API, com formatos e unidades | `src/deployment/docker/templates/*.env.template` |
| F10-E04 | Manifesto da versão do Dracarys | `src/deployment/manifest.json` |
| F10-E05 | Verificação inicial da instância | `src/agents/operations/verify.mh` |
| F10-E06 | Geração do pacote | `src/agents/operations/package.mh` |
| F10-E07 | Instruções de instalação das duas modalidades | `src/deployment/INSTALL.md` |
| F10-E08 | Cenários IN-07, IN-08 e IN-03 (Linux local) | `src/tests/e2e/deployment.test.mh` |

## Tarefas
- [ ] **F10-T01** Escrever o Dockerfile final, com estes estágios e conteúdo:
  - um estágio que falha cedo quando `DRACARYS_DOTNET_SDK_VERSION` está vazio, com a mensagem "o argumento de build DRACARYS_DOTNET_SDK_VERSION é obrigatório: informe a versão do SDK .NET das automações";
  - o build da API com o SDK 11 e `publish` para `net11.0`;
  - o estágio final com:
    - o runtime ASP.NET Core 11;
    - o SDK de `DRACARYS_DOTNET_SDK_VERSION` e os runtimes de `DRACARYS_DOTNET_RUNTIMES`, por `dotnet-install.sh`;
    - git, `bsdtar` (`libarchive-tools`, a extração das versões), `coreutils` (o `timeout` do Drogon) e `tzdata` (os fusos do sistema que as automações .NET leem; o `mhl` tem a própria base de fusos);
    - `mhl` 3.2.0 conferido por checksum, com `mhl version` igual a `mhl 3.2.0`;
    - o bundle de `src/deployment/extensions.pin.json` para a arquitetura da imagem, em `extensions/` ao lado do binário do `mhl` (F00-T08: `mhl extension list` mostra `bundled ok`);
    - um `.dockerignore` que exclui `.mhl/`, porque um lock de projeto sombrearia o bundle;
    - os CLIs Claude Code, Codex e Copilot;
    - o usuário não-root.
  - `/opt/dracarys/image-manifest.json`, gerado no build com as versões **efetivamente instaladas** (SDK, runtimes, mhl, extensões, CLIs, git).
  - O NGINX fica fora da imagem. (F10-E01)
- [ ] **F10-T02** Escrever o compose de produção:
  - serviços `api`, `drogon`, `raven-sync`, `raven-a2a-drogon`, `raven-a2a-gendry`, `raven-a2a-samwell`, `gendry` e `samwell`, mais os `validate-*` com `service_completed_successfully`;
  - tudo da mesma imagem versionada, com o volume persistente para os bancos, o monorepo, o trabalho, as candidatas e os registros;
  - `env_file` por agente e `restart: unless-stopped` nos daemons, inclusive o `drogon`;
  - o serviço `drogon` roda o loop contínuo com `init: true`, para o init do contêiner recolher os processos de execução;
  - healthcheck da API;
  - cada agente recebe só as próprias credenciais;
  - os servidores `raven-a2a-*` recebem o token em `MHL_SERVE_TOKEN`, nunca em `--token`;
  - cada daemon parte com `--env-file` apontando para um arquivo vazio, para não carregar um `./.env` do diretório de trabalho (F00-T03). (F10-E02)
- [ ] **F10-T03** Escrever um `.env.template` por agente e pela API, gerado a partir de `VARIABLES.md`, com descrição, formato, unidade, padrão e obrigatoriedade, e com os campos de credencial vazios. O modelo do Drogon traz `DROGON_RETRY_FAILURES` e `DROGON_ISSUE_FAILURES` preenchidas, porque, ausentes, nenhuma falha se repete nem abre issue. (F10-E03)
- [ ] **F10-T04** Escrever `verify.mh`, a verificação inicial da `solucao.md`. Ela confere:
  - a conectividade com o GitHub (API e git);
  - o acesso à API pelo gateway (URL informada);
  - a leitura e a escrita de cada agente habilitado no próprio banco;
  - o acesso às aplicações-alvo listadas em `DRACARYS_VERIFY_TARGETS`;
  - a sessão gráfica, quando exigida, o que é não aplicável no Linux;
  - `mhl version` igual a 3.2.0.

  A saída é um relatório por item (ok ou falha, com o motivo) e o código de saída 1 quando há falha. (F10-E05)
- [ ] **F10-T05** Escrever `package.mh`. Ele recebe a versão de `src/deployment/manifest.json` e:
  - constrói a imagem;
  - faz `docker save | gzip`;
  - copia o compose, os modelos, o exemplo do gateway, o instalador Windows (da Fase 11, se existir), `INSTALL.md` e o manifesto;
  - gera `dist/dracarys-<version>.zip` com `SHA256SUMS`;
  - falha se faltar um item obrigatório. (F10-E06)
- [ ] **F10-T06** Escrever `INSTALL.md`, cobrindo:
  - os pré-requisitos e o `docker load`;
  - a configuração das variáveis e a escolha do SDK alvo e dos runtimes;
  - o gateway externo e a habilitação dos perfis;
  - a verificação inicial;
  - a execução num horário: o Dracarys não agenda execuções (decisão do usuário de 2026-12-06), e o `INSTALL.md` orienta a configurar um agendador externo (cron no Linux, Agendador de Tarefas no Windows) que chama `POST /v1/executions` pelo gateway, com uma `Idempotency-Key` por horário e os parâmetros calculados pelo agendador (item "Sem agendamento" da `solucao.md`);
  - a atualização e a remoção;
  - a instalação Windows, que aponta para a Fase 11. (F10-E07)
- [ ] **F10-T07** Escrever os cenários IN-07 (SDK 10 com a automação `net10.0` de perfil `linux-dotnet10-x64`), IN-08 (build sem o argumento) e IN-03 Linux (instalar a partir do zip em diretório limpo, configurar, subir, verificar e executar a automação de teste pelo gateway). (F10-E08)
- [ ] **F10-T08** Registrar na `solucao.md` a decisão sobre os SDKs 8 e 9 fora do suporte: o pacote não fixa SDK e aceita o que o build informar, e a escolha é do responsável pela imagem. Registrar também o ponto ainda em aberto.

## Resultado esperado
Um único `dracarys-<version>.zip` instala a modalidade Linux em uma máquina com Docker. O build da imagem exige o SDK alvo e registra o que foi instalado. A verificação inicial aponta problemas de configuração e conectividade antes do uso.

## Critérios de aceite
- **F10-CA01 (IN-08)**
  - Dado o argumento `DRACARYS_DOTNET_SDK_VERSION` ausente,
  - quando se roda `docker build`,
  - então o build é interrompido, e a mensagem cita `DRACARYS_DOTNET_SDK_VERSION`.
- **F10-CA02 (IN-07)**
  - Dado um SDK 10 informado, com versão principal diferente da API,
  - quando a imagem é montada,
  - então o manifesto da imagem registra o SDK 10 instalado, a API inicia com o runtime ASP.NET Core 11, e a automação `net10.0` compila com o SDK do perfil e executa no runtime correspondente.
- **F10-CA03 (IN-03, Linux local)**
  - Dado o zip em um diretório limpo,
  - quando a equipe segue o `INSTALL.md` e solicita uma execução sob demanda,
  - então:
    - a API responde pelo gateway externo;
    - o runtime ASP.NET Core 11 e os componentes dos perfis estão presentes;
    - o SQLite e os quatro agentes funcionam;
    - o resultado da automação de teste fica disponível na API.
- **F10-CA04**
  - Dada uma instância sem acesso ao GitHub,
  - quando se roda `verify.mh`,
  - então o relatório aponta a conectividade com o GitHub como falha, e o código de saída é 1.
- **F10-CA05**
  - Dado `package.mh` executado duas vezes na mesma versão,
  - quando se comparam os zips,
  - então a lista de arquivos é a mesma, e `SHA256SUMS` confere com o conteúdo.
- **F10-CA06**
  - Dado o compose de produção,
  - quando inspecionado,
  - então cada serviço recebe só as próprias credenciais: só o Raven tem o token com permissão de PR.

## Verificação
```sh
docker build -f src/deployment/docker/Dockerfile .            # deve falhar e citar a variável
docker build -f src/deployment/docker/Dockerfile --build-arg DRACARYS_DOTNET_SDK_VERSION=10.0 --build-arg DRACARYS_DOTNET_RUNTIMES=10.0 -t dracarys:test .
mhl run src/agents/operations/package.mh
mhl test src/tests/e2e/deployment.test.mh
```

## Fora do escopo e pendências
- A homologação em EC2 Linux depende de conta AWS e de uma AMI.
- IN-06 depende de tokens reais do GitHub.
- Riscos da sincronização do Raven, registrados na Fase 04 ("Bloqueios e decisões" do `progresso.md`), a avaliar nesta fase com a operação:
  - um `SIGKILL` de timeout durante um fetch ou pull pode deixar um `.lock` do git na cópia; as tentativas seguintes falham como `GIT_PERMANENT` até a remoção manual;
  - um processo morto no meio do primeiro clone deixa um `.git` parcial, que a partida seguinte vê como cópia `valid`; as atualizações falham até a remoção manual.

  Ou o Raven passa a tratá-los na partida, ou o procedimento de operação e a verificação inicial (`verify.mh`) explicam como reconhecê-los e corrigi-los.
