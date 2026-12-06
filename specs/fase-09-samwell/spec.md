# Fase 09: Migração de automações (Samwell Tarly) e consumo de releases pelo Raven

## Objetivo
Implementar o "Passo a passo do Samwell Tarly" e o "Histórico de migração" da `solucao.md`. Uma vez por dia e por monorepo, o Samwell:
- reserva o ciclo da data local;
- seleciona uma automação .NET Framework elegível;
- avalia as dependências;
- tenta a migração para o .NET LTS de destino, com a conversão de Windows Forms em Console quando aplicável, usando IA;
- valida a candidata comparando-a com a origem;
- publica a tag e a release de forma idempotente;
- notifica o Raven.

Do lado do Raven, esta fase implementa o passo 5: o monitor sincroniza a release, registra a versão no catálogo local e confirma o consumo. O Drogon passa a executar a versão migrada quando ela está habilitada.

## Dependências
- Fase 08: módulo de IA e reservas por refs.
- Fase 07: entregas e A2A.
- Fase 04: sincronização do Raven.
- Fase 05: execução e catálogo.
- Fase 03: variantes do monorepo de teste.

## Cenários cobertos
MI-01, MI-04, MI-05 e MI-07, além da parte de consumo de MI-02: sincronizar a release com a branch no mesmo commit e executar a versão habilitada. MI-02, MI-03 e MI-06 dependem de host Windows para executar a origem .NET Framework (Fase 11).

## Entregas
| ID | Entrega | Caminho |
|---|---|---|
| F09-E01 | Ciclo diário: horário e fuso, reserva `refs/dracarys/migracao/<data>` e retomada | `src/agentes/samwell/samwell.mh`, `src/agentes/samwell/ciclo.mh` |
| F09-E02 | Seleção: elegíveis ∩ .NET Framework ∩ ainda não publicadas para (automação, commit, destino) ∩ sem bloqueio no commit atual | `src/agentes/samwell/selecao.mh` |
| F09-E03 | Avaliação de projetos e dependências | `src/agentes/samwell/avaliacao.mh` |
| F09-E04 | Migração por IA em área isolada (Console, ou Windows Forms em .NET moderno) | `src/agentes/samwell/migracao.mh` |
| F09-E05 | Validação: compilação, execução da origem e da candidata com os mesmos dados e comparação | `src/agentes/samwell/validacao.mh` |
| F09-E06 | Publicação: commit, tag `migracao/<automacao>/<versao>`, release com manifesto, idempotente | `src/agentes/samwell/publicacao.mh` |
| F09-E07 | Histórico de migração no SQLite do Samwell | `src/agentes/samwell/esquema.sql`, `historico.mh` |
| F09-E08 | Skill do Raven para o Samwell e sincronização periódica de releases | `src/agentes/raven/a2a-samwell/RegistrarRelease.mh`, `src/agentes/raven/sinc.mh` |
| F09-E09 | Seleção da versão migrada pelo Drogon | `src/agentes/drogon/versoes.mh`, `src/agentes/comum/automacoes.mh` |
| F09-E10 | Testes MHL e cenários E2E | `src/agentes/samwell/*.test.mh`, `src/testes/e2e/migracao.test.mh` |

## Tarefas
- [ ] **F09-T01** Escrever o ciclo diário. No horário `SAMWELL_HORARIO` do fuso `SAMWELL_FUSO`, quando `SAMWELL_HABILITADO=true`:
  - criar `refs/dracarys/migracao/<AAAA-MM-DD>` por compare-and-swap, com `{instancia, automacao_id, commit_origem, destino, reservado_em}`, gravando a automação e o commit **antes** da avaliação;
  - se a ref já existir para a data, retomar a mesma automação e o mesmo commit (reinício ou retentativa);
  - se não houver candidata elegível, encerrar o ciclo registrando "sem candidata". (F09-E01)
- [ ] **F09-T02** Escrever a seleção:
  - parte das automações de `SAMWELL_AUTOMACOES_ELEGIVEIS` cujo projeto usa .NET Framework (`TargetFrameworkVersion` ou `net4x` no csproj);
  - exclui as que já têm release para (automação, commit de origem, destino);
  - exclui as que têm `refs/dracarys/migracao-bloqueios/<automacao>/<commit>`;
  - usa uma ordem determinística. (F09-E02)
- [ ] **F09-T03** Escrever a avaliação, cobrindo:
  - todos os projetos da solução;
  - `ProjectReference`, `PackageReference` e `packages.config`;
  - `Reference` com `HintPath`, DLLs nativas e COM (`COMReference`);
  - APIs específicas do Windows: `System.Windows.Forms`, `System.Web`, WCF, Remoting e AppDomain;
  - arquitetura e desktop.

  Para cada dependência, grava a compatibilidade, a substituição viável ou o bloqueio em `dependencia_avaliada`. A IA ajuda a classificar casos não catalogados, mas o registro é sempre estruturado. (F09-E03)
- [ ] **F09-T04** Escrever a migração em `DRACARYS_DADOS/migracao/<ciclo>/`:
  - a IA converte o csproj para SDK-style com o `TargetFramework` de `SAMWELL_DOTNET_DESTINO`;
  - para Windows Forms, tenta separar a lógica da interface e trocar as interações por argumentos, configuração, saída e códigos de retorno;
  - se a conversão for inviável, registra o controle, a dependência ou o comportamento que a impediu e prepara uma candidata Windows Forms em .NET moderno.

  O módulo de IA da Fase 08 é usado com as variáveis `SAMWELL_IA_*` e credencial própria. (F09-E04)
- [ ] **F09-T05** Escrever a validação:
  - compilar a origem e a candidata nos perfis de `SAMWELL_PERFIS_VALIDACAO`;
  - executar as duas com os mesmos parâmetros e dados;
  - comparar entradas aceitas, `dados`, códigos de saída e efeitos relevantes;
  - executar os testes disponíveis;
  - verificar cada perfil de destino anunciado.

  Quando o ambiente não executa a origem (.NET Framework fora do Windows), o desfecho é `bloqueada` com `AMBIENTE_VALIDACAO_INDISPONIVEL` e as condições para retomar. Quando o comportamento diverge, o desfecho é `bloqueada` com `DIVERGENCIA` e os resultados dos dois lados. (F09-E05)
- [ ] **F09-T06** Definir o caminho de teste da validação no Linux: o perfil de validação `referencia-gravada`, aceito **somente** com `DRACARYS_MODO_TESTE=true`, que usa como resultado da origem o arquivo de referência versionado no monorepo de teste. A decisão é provisória e precisa de confirmação do usuário, porque a origem .NET Framework só executa no Windows. (F09-E05)
- [ ] **F09-T07** Escrever a publicação:
  - commit da candidata validada em uma branch `migracao/<automacao>/<versao>`;
  - tag `migracao/<automacao>/<versao>` exclusiva;
  - release com o manifesto JSON: `automacao_id`, versão, commits de origem e destino, runtime, tipo, perfis validados;
  - notas com o resultado da avaliação e a justificativa quando a conversão para Console fica bloqueada.

  Antes de criar, procura a tag e a release. Se a tag já existir com o mesmo commit, cria a release sobre ela; se a release já existir, reutiliza (MI-05). A versão legada continua disponível. (F09-E06)
- [ ] **F09-T08** Escrever o histórico: um registro por automação selecionada, com o monorepo, a data local, a automação, o commit de origem e o destino. Ele acumula:
  - as dependências avaliadas, as retentativas e a validação;
  - a decisão sobre Windows Forms e Console;
  - o desfecho e, em caso de bloqueio, a justificativa e as evidências;
  - em caso de publicação, o commit de destino, a tag, a URL da release e a confirmação do monitor.

  Um bloqueio também cria `refs/dracarys/migracao-bloqueios/<automacao>/<commit>` com a justificativa. Uma tentativa em outro dia cria um novo registro. (F09-E07)
- [ ] **F09-T09** Notificar o Raven: entrega `RegistrarRelease` com `{automacao_id, release_id, tag, commit}`, reenviada até a resposta `consumida`. A confirmação vai para o histórico. (F09-E07)
- [ ] **F09-T10** Escrever `RegistrarRelease` no Raven, que grava a release como `pendente` e devolve `pendente` ou `consumida`. Escrever também o passo de releases no loop de sincronização:
  - listar as releases com tag `migracao/*`, mesmo com a branch no mesmo commit;
  - buscar a tag e conferir o commit e o manifesto;
  - criar `refs/dracarys/catalogo/<automacao>/<versao>` no clone;
  - marcar `consumida`.

  Uma falha deixa a release pendente para o próximo ciclo. (F09-E08)
- [ ] **F09-T11** No Drogon:
  - o catálogo inclui as versões migradas consumidas, com perfil próprio;
  - `DROGON_VERSOES_MIGRADAS` (por exemplo `extrair-pedidos@<versao>`) habilita a versão;
  - com versão e perfil habilitados, o Drogon seleciona o commit e o perfil da migração;
  - sem essa habilitação, continua com a versão legada. (F09-E09)
- [ ] **F09-T12** No E2E:
  - duas instâncias do Samwell com o mesmo horário e fuso;
  - o relógio deslocado;
  - as variantes de `fixtures-de-teste.md`: `duas-elegiveis`, `dependencia-incompativel`, `publicacao-interrompida` e `historico-migracao`;
  - o FornecedorIaSimulado ou um CLI simulado com o patch de migração da fixture. (F09-E10)

## Resultado esperado
Em cada data local, um único ciclo por monorepo seleciona no máximo uma automação. O histórico preserva todos os ciclos. Uma migração validada vira tag e release únicas, e o Raven a consome e a disponibiliza ao Drogon. Bloqueios ficam justificados e não impedem as outras automações nos dias seguintes.

## Critérios de aceite
- **F09-CA01 (MI-01)**
  - Dadas duas instâncias no mesmo horário e fuso, com duas automações elegíveis,
  - quando chega o horário,
  - então só uma instância obtém `refs/dracarys/migracao/<data>`, só uma automação é selecionada e avaliada, um reinício durante o processamento retoma a mesma automação e o mesmo commit, e a outra automação continua elegível no dia seguinte.
- **F09-CA02 (MI-04)**
  - Dada uma dependência transitiva que exige .NET Framework e não tem substituição, com outra automação elegível,
  - quando o Samwell avalia,
  - então o histórico registra a dependência, o projeto que a usa e a incompatibilidade, nenhuma release é criada e a outra automação fica para um ciclo posterior.
- **F09-CA03 (MI-05)**
  - Dada a candidata validada e a publicação interrompida depois de gravar a tag,
  - quando o mesmo ciclo é retomado,
  - então a release é publicada sobre a tag existente depois da conferência do commit, existe uma única release, e o Raven registra a versão uma única vez.
- **F09-CA04 (MI-07)**
  - Dada uma primeira tentativa bloqueada e um commit posterior que substitui a dependência,
  - quando o Samwell migra em outro dia e reinicia,
  - então existem dois registros distintos (datas e commits diferentes): o anterior preserva o motivo do bloqueio, e o novo traz a validação, o commit de destino, a tag e a URL da release.
- **F09-CA05 (MI-02, consumo)**
  - Dada uma release de migração publicada, com a branch monitorada no mesmo commit,
  - quando o Raven recebe a notificação e roda o ciclo,
  - então a versão aparece em `refs/dracarys/catalogo/...`, a entrega do Samwell termina `consumida`, o Drogon executa a versão migrada quando habilitada e a legada continua disponível.
- **F09-CA06**
  - Dado o ambiente Linux sem a origem .NET Framework executável e sem modo de teste,
  - quando o Samwell valida,
  - então o desfecho é `bloqueada`, com `AMBIENTE_VALIDACAO_INDISPONIVEL`, e nenhuma release é criada.

## Verificação
```sh
mhl lint src/agentes && mhl test src/agentes/samwell src/agentes/raven
docker compose -f src/testes/e2e/compose.teste.yml up -d --build
mhl test src/testes/e2e/migracao.test.mh
```

## Fora do escopo e pendências
- MI-02, a conversão Windows Forms → Console validada contra a origem.
- MI-03, a candidata Windows Forms com perfil Windows.
- MI-06, a divergência com a origem Console .NET Framework.

Os três exigem a execução da origem no Windows e ficam pendentes para a Fase 11. A decisão de F09-T06 (`referencia-gravada`) depende de confirmação do usuário.
