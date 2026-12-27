# Oficina Mecânica — Sistema Integrado de Atendimento e Execução de Serviços

Back-end para uma oficina mecânica de médio porte gerenciar **ordens de serviço**, **clientes e veículos**, **catálogo de serviços** e **peças/insumos com estoque**, permitindo que o **cliente acompanhe e aprove o orçamento pela API**. Nesta fase, a aplicação passa a rodar em **Kubernetes**, com escala automática, infraestrutura em **Terraform** e deploy por **CI/CD**.

Tech Challenge — Fase 2 · FIAP PosTech Software Architecture (SOAT) · Grupo 68

## Objetivos da Fase 2

Evoluir a aplicação da Fase 1 para ganhar qualidade, resiliência e escalabilidade:

| Objetivo | Como foi atendido |
|---|---|
| Qualidade e organização do código | Refatoração para **um caso de uso por classe**, com presenters para as respostas HTTP |
| Integração com o cliente e com sistemas externos | Abertura completa da OS, consulta de status, decisão externa do orçamento e **e-mail a cada mudança de status** |
| Suportar horários de pico | **Kubernetes** com HPA: de 2 a 5 réplicas, conforme CPU e memória |
| Ambiente reproduzível | Cluster e banco de dados criados por **Terraform** |
| Deploy automatizado | **GitHub Actions**: do build à API respondendo no cluster |

## Objetivo do sistema

Substituir anotações manuais e planilhas por um sistema que:

- conduz a OS por todo o ciclo `Recebida → EmDiagnostico → AguardandoAprovacao → EmExecucao → Finalizada → Entregue`, com regras de transição garantidas pelo domínio;
- gera o **orçamento automaticamente** a partir dos serviços e peças incluídos;
- registra a **aprovação ou recusa** do cliente e **baixa o estoque** na mesma transação da aprovação;
- mede o **tempo médio de execução** dos serviços.

## Descrição da solução

| Fluxo | Como funciona |
|---|---|
| Criação da OS | O atendente informa cliente, veículo, serviços e peças **numa chamada só** e recebe o número da OS. Cliente (CPF/CNPJ) e veículo (placa) que ainda não existem são cadastrados na hora. O mecânico inicia o diagnóstico e pode incluir ou remover itens; o orçamento é recalculado a cada um. |
| Orçamento | O atendente envia o orçamento (a OS vai para `AguardandoAprovacao`). O cliente faz login e **aprova** (estoque baixado, OS em execução) ou **recusa** (OS finalizada como recusada, estoque intocado). A decisão também pode vir de um **sistema externo**, autenticado por token. |
| Acompanhamento | O status muda **somente** pelas ações de negócio; não existe endpoint de "mudar status". Cada transição fica no histórico da OS. O cliente consulta as próprias OS em `/api/v1/me/ordens-servico` e recebe um **e-mail** na abertura e a cada mudança. |
| Gestão | CRUDs de clientes, veículos, serviços e peças; entrada de estoque; listagem de OS priorizada (`EmExecucao` > `AguardandoAprovacao` > `EmDiagnostico` > `Recebida`); detalhe da OS; relatório de tempo médio de execução. |

## Arquitetura

**Monólito em camadas** (Clean Architecture + DDD), com dependências apontando para o domínio.

### Componentes da aplicação

```mermaid
flowchart LR
    subgraph API["Oficina.Api"]
        E[Endpoints]
        P[Presenters]
    end
    subgraph APP["Oficina.Application"]
        U[Casos de uso]
        T[Portas]
    end
    subgraph DOM["Oficina.Domain"]
        D[Agregados, objetos de valor<br/>e eventos]
        R[Interfaces de repositório]
    end
    subgraph INF["Oficina.Infrastructure"]
        EF[EF Core e PostgreSQL]
        M[E-mail SMTP]
        J[JWT e hash de senha]
    end
    E --> U
    E --> P
    U --> D
    U --> R
    U --> T
    EF -. implementa .-> R
    M -. implementa .-> T
    J -. implementa .-> T
```

| Camada | Contém |
|---|---|
| `Oficina.Domain` | Agregados (`OrdemDeServico`, `Peca`, `Cliente`, `Veiculo`, `Servico`, `Usuario`), objetos de valor (`Documento`, `Placa`, `Dinheiro`), eventos de domínio, interfaces de repositório |
| `Oficina.Application` | Casos de uso (uma classe por operação, com `ExecutarAsync`), portas (`IUnitOfWork`, `INotificadorDeCliente`, `ITokenService`, `ISenhaHasher`) |
| `Oficina.Infrastructure` | EF Core + PostgreSQL, migrations, repositórios, seed, envio de e-mail, JWT, hash de senha |
| `Oficina.Api` | Minimal APIs, presenters, autenticação/autorização, OpenAPI/Swagger, ProblemDetails, rate limit, health check |

### Infraestrutura provisionada

```mermaid
flowchart TB
    USR[Usuário ou teste de carga] -->|localhost:8088| SVC
    subgraph KIND["Cluster kind (criado por Terraform)"]
        MS[metrics-server]
        subgraph NS["namespace oficina"]
            SVC[Service] --> POD[Deployment oficina-api<br/>2 a 5 pods]
            HPA[HPA<br/>CPU e memória] -->|ajusta réplicas| POD
            CFG[ConfigMap e Secret] -.-> POD
            POD --> DB[(PostgreSQL 17<br/>criado por Terraform)]
            POD -->|SMTP| MAIL[Mailpit<br/>caixa de e-mail de teste]
        end
        MS -->|métricas| HPA
    end
```

### Fluxo de deploy

```mermaid
flowchart LR
    A[Build] --> B[Testes]
    B --> C[Imagem<br/>Docker]
    C --> D{main?}
    D -- não, PR --> F[Fim]
    D -- sim --> H[Terraform<br/>cluster]
    H --> I[Terraform<br/>banco]
    I --> K[Manifestos<br/>Kubernetes]
    K --> L[Confere a<br/>API no ar]
```

O pipeline está em [`ci.yml`](.github/workflows/ci.yml), e as execuções ficam na [aba Actions](https://github.com/danielcruzdev/oficina-mecanica-soat/actions/workflows/ci.yml). O cluster é criado dentro da própria execução e descartado no fim, porque o GitHub não alcança um cluster local.

### Documentação de arquitetura

- [Diagramas C4 (contexto, contêiner, componente)](docs/arquitetura/c4.md)
- [Máquina de estados da OS](docs/arquitetura/maquina-de-estados.md)
- [Requisitos funcionais e não funcionais](docs/arquitetura/requisitos.md)
- ADRs: [001 Monólito em camadas](docs/arquitetura/adr/ADR-001-monolito-em-camadas.md) · [002 PostgreSQL](docs/arquitetura/adr/ADR-002-postgresql.md) · [003 JWT](docs/arquitetura/adr/ADR-003-autenticacao-jwt.md) · [004 Transições de status](docs/arquitetura/adr/ADR-004-transicoes-de-status.md) · [005 Estoque e transações](docs/arquitetura/adr/ADR-005-baixa-de-estoque-e-transacoes.md)

## Tecnologias

- C# 14 / **.NET 10**, ASP.NET Core 10 (Minimal APIs)
- **EF Core 10** + Npgsql, **PostgreSQL 17**
- JWT Bearer, PBKDF2 (`PasswordHasher`), rate limiting nativo
- OpenAPI 3.1 nativo + **Swagger UI**
- **xUnit**, NSubstitute, WebApplicationFactory, **Testcontainers**, coverlet + ReportGenerator
- **Docker** + Docker Compose, **Kubernetes** (kind), **Terraform**, GitHub Actions, k6

## Banco de dados: PostgreSQL

Escolhido porque o ponto crítico do sistema é a **aprovação do orçamento com baixa de estoque atômica**, mesmo com duas OS disputando a mesma peça:

- transações ACID e constraints fortes (unicidade de CPF/CNPJ, placa, SKU e número da OS; `CHECK (saldo >= 0)`);
- concorrência otimista com a coluna de sistema `xmin`, suportada diretamente pelo Npgsql;
- `SEQUENCE` nativa para a numeração `OS-2026-000123`;
- open source, imagem Docker leve, oferta gerenciada nas principais nuvens.

SQL Server (imagem pesada, licença) e MongoDB (estoque compartilhado pede relações e transações entre agregados) foram descartados. Detalhes no [ADR-002](docs/arquitetura/adr/ADR-002-postgresql.md).

## Pré-requisitos

- [Docker](https://www.docker.com/) com Docker Compose (para rodar a aplicação e os testes de integração)
- [.NET SDK 10](https://dotnet.microsoft.com/download) (só para rodar os testes ou executar sem Docker)
- Para o Kubernetes: [Terraform](https://developer.hashicorp.com/terraform/install) 1.10 ou mais novo, [kubectl](https://kubernetes.io/docs/tasks/tools/) e [kind](https://kind.sigs.k8s.io/docs/user/quick-start/#installation) **0.33** (versões antigas não carregam a imagem no cluster)

## Execução local (Docker Compose)

```bash
git clone https://github.com/danielcruzdev/oficina-mecanica-soat.git
cd oficina-mecanica-soat
cp .env.example .env        # ajuste a senha do banco, a chave JWT e o token de integração
docker compose up -d --build
```

A API sobe em `http://localhost:8080`. As migrations e o seed de demonstração são aplicados automaticamente no start.

- Health check: `http://localhost:8080/health`
- E-mails enviados aos clientes: `http://localhost:8025` (Mailpit, caixa de teste local; nada sai para a internet)
- Para parar: `docker compose down` (use `-v` para apagar também os dados)

<details>
<summary>Executar sem Docker (API local + banco e e-mail no Docker)</summary>

```bash
docker compose up -d db mailpit
export ConnectionStrings__Oficina="Host=localhost;Port=5432;Database=oficina;Username=oficina;Password=<POSTGRES_PASSWORD do .env>"
export Jwt__Key="<JWT_KEY do .env>"
export Integracao__Token="<INTEGRACAO_TOKEN do .env>"
dotnet run --project src/Oficina.Api
```

A API sobe em `http://localhost:5166`.
</details>

## Infraestrutura com Terraform

Todos os comandos partem da raiz do repositório. O cluster é local e não gera custo.

| Pasta | Recursos criados |
|---|---|
| [`infra/cluster`](infra/cluster) | Cluster **kind** `oficina` (Kubernetes 1.37, 1 nó), com a API exposta em `localhost:8088` |
| [`infra/banco`](infra/banco) | Namespace `oficina`; **PostgreSQL 17** (StatefulSet com volume de 1 GiB, Service e Secret com a senha); **metrics-server**, que fornece as métricas ao HPA |

**1. Cluster**

```bash
terraform -chdir=infra/cluster init
terraform -chdir=infra/cluster apply
```

**2. Variáveis da sessão:** a credencial do cluster, gravada pelo passo anterior, e a senha do banco (letras, números, `-` e `_`, com no mínimo 8 caracteres).

```bash
# Bash
export KUBECONFIG="$PWD/infra/cluster/oficina-config"
export TF_VAR_postgres_password="escolha-uma-senha"
```

```powershell
# PowerShell
$env:KUBECONFIG = "$PWD\infra\cluster\oficina-config"
$env:TF_VAR_postgres_password = "escolha-uma-senha"
```

**3. Banco de dados e metrics-server**

```bash
terraform -chdir=infra/banco init
terraform -chdir=infra/banco apply
```

O state do Terraform guarda a senha do banco e, por isso, fica fora do Git.

**Para remover tudo:** `terraform -chdir=infra/cluster destroy` apaga o cluster com o que houver dentro. Apague também `infra/banco/terraform.tfstate`, que passa a descrever recursos que não existem mais.

## Deploy no Kubernetes

Com o cluster e o banco criados, e na mesma sessão:

```bash
cp k8s/secret.yaml.example k8s/secret.yaml    # troque os dois valores
docker build -t oficina-api:local .
kind load docker-image oficina-api:local --name oficina
kubectl apply -f k8s/
kubectl rollout status deploy/oficina-api -n oficina
```

- Swagger: `http://localhost:8088/swagger`
- E-mails: `kubectl port-forward -n oficina svc/mailpit 8026:8025` e abra `http://localhost:8026`
- Nova versão da API: repita o `docker build` e o `kind load`, depois `kubectl rollout restart deploy/oficina-api -n oficina`

| Manifesto | Conteúdo |
|---|---|
| [`deployment.yaml`](k8s/deployment.yaml) | API, com limites de CPU e memória e verificação de prontidão em `/health` |
| [`service.yaml`](k8s/service.yaml) | Expõe a API na porta 30080 do nó, mapeada para `localhost:8088` |
| [`hpa.yaml`](k8s/hpa.yaml) | De 2 a 5 réplicas, com alvo de 60% de CPU e 80% de memória |
| [`configmap.yaml`](k8s/configmap.yaml) | Configurações não sensíveis: JWT (emissor e audiência) e SMTP |
| [`secret.yaml.example`](k8s/secret.yaml.example) | Modelo do Secret: chave JWT e token de integração |
| [`mailpit.yaml`](k8s/mailpit.yaml) | Caixa de e-mail de teste |

### Escalabilidade automática

Em um terminal, acompanhe as réplicas:

```bash
kubectl get hpa -n oficina -w
```

Em outro, gere a carga (30 usuários simultâneos por 2min30):

```bash
docker run --rm --network kind -v "${PWD}/tests/carga:/carga" grafana/k6:2.4.0 run /carga/carga.js
```

Em cerca de 1 minuto, o HPA leva a API de 2 para 5 réplicas. A redução acontece uns 5 minutos depois do fim da carga.

## Collection das APIs (Swagger)

- **Online:** [abrir a collection no Swagger UI](https://petstore.swagger.io/?url=https://raw.githubusercontent.com/danielcruzdev/oficina-mecanica-soat/main/docs/api/openapi.json), só para leitura
- **Arquivo:** [`docs/api/openapi.json`](docs/api/openapi.json) (OpenAPI 3.1), que também pode ser importado no Postman ou no Insomnia
- **Para executar as chamadas:** `http://localhost:8080/swagger` (Docker Compose) ou `http://localhost:8088/swagger` (Kubernetes)

| API da Fase 2 | Endpoint |
|---|---|
| Abertura da OS com cliente, veículo, serviços e peças | `POST /api/v1/ordens-servico` |
| Consulta de status da OS | `GET /api/v1/ordens-servico/{id}/status` |
| Aprovação ou recusa do orçamento por sistema externo | `POST /api/v1/integracoes/orcamentos/decisao` |
| Listagem priorizada, sem finalizadas e entregues | `GET /api/v1/ordens-servico` |
| Atualização de status por e-mail | Automática, na abertura e a cada mudança |

Para autenticar no Swagger:

1. Faça login em `POST /api/v1/auth/login` (funcionário) ou `POST /api/v1/auth/clientes/login` (cliente).
2. Copie o `accessToken` da resposta.
3. Clique em **Authorize** e cole o token.

`POST /api/v1/integracoes/orcamentos/decisao` é para sistemas externos: em **Authorize**, preencha `Integracao` com o token definido no `.env` (Docker Compose) ou no `k8s/secret.yaml` (Kubernetes).

## Usuários de demonstração

> Criados pelo **seed local** só para avaliação e demonstração. **Não são credenciais reais.**

| Papel | Login | Senha | Pode |
|---|---|---|---|
| Administrador | `admin@oficina.local` | `Admin@123` | Tudo, inclusive cadastro de serviços/peças, estoque e relatórios |
| Atendente | `atendente@oficina.local` | `Atendente@123` | Clientes, veículos, abrir OS, enviar orçamento, registrar entrega |
| Mecânico | `mecanico@oficina.local` | `Mecanico@123` | Diagnóstico, incluir serviços/peças, finalizar execução |
| Cliente | CPF `529.982.247-25` | `Cliente@123` | Consultar as próprias OS e aprovar/recusar o orçamento |

O seed também cria 4 serviços, 3 peças/insumos e o veículo `ABC1D23` do cliente de demonstração. Novos clientes recebem acesso à API quando cadastrados com o campo `senha`.

## Testes

Pré-requisito: Docker em execução (os testes de integração sobem um PostgreSQL e um Mailpit com Testcontainers).

```bash
dotnet test
```

Cobertura (medida em `Oficina.Domain` + `Oficina.Application`, os domínios críticos):

```bash
dotnet tool restore
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults
dotnet reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:TestResults/relatorio \
  -reporttypes:"Html;MarkdownSummaryGithub" -assemblyfilters:"+Oficina.Domain;+Oficina.Application"
```

Resultado atual: **98,9% de linhas** e **96,7% de branches**, com 140 testes unitários e 43 de integração. Evidência em [`docs/testes/cobertura.md`](docs/testes/cobertura.md).

## Segurança

- JWT HS256 com chave via variável de ambiente, expiração de 60 min e validação de issuer, audience e lifetime
- Autorização por papel em todos os grupos de rotas; rotas do cliente sempre filtradas pelo `cliente_id` do token (OS de outro cliente → 404)
- Senhas com PBKDF2; rate limit de 5 tentativas de login por minuto por IP
- Erros em ProblemDetails (RFC 9457) com `traceId` e sem stack trace
- Decisão externa do orçamento autenticada por token próprio, comparado em tempo constante
- Contêiner da API roda como usuário não-root; segredos fora do repositório (`.env`, `k8s/secret.yaml` e state do Terraform no `.gitignore`)
- Relatório de análise de vulnerabilidades: [`docs/seguranca/relatorio-vulnerabilidades.md`](docs/seguranca/relatorio-vulnerabilidades.md)

## Estrutura de diretórios

```
oficina-mecanica-soat/
├─ .github/workflows/ci.yml        # build, testes, imagem Docker e deploy no Kubernetes
├─ docs/
│  ├─ api/                         # collection das APIs (OpenAPI)
│  ├─ arquitetura/                 # C4, ADRs, máquina de estados, requisitos
│  ├─ ddd/                         # linguagem ubíqua, modelo, matriz doc ↔ código, Event Storming
│  ├─ seguranca/                   # relatório de vulnerabilidades
│  └─ testes/                      # evidência de cobertura
├─ infra/
│  ├─ cluster/                     # Terraform: cluster kind
│  └─ banco/                       # Terraform: PostgreSQL e metrics-server
├─ k8s/                            # manifestos: Deployment, Service, HPA, ConfigMap, Secret e Mailpit
├─ src/
│  ├─ Oficina.Domain/              # Comum, Clientes, Veiculos, Catalogo, Estoque, OrdensDeServico, Identidade
│  ├─ Oficina.Application/         # casos de uso por contexto
│  ├─ Oficina.Infrastructure/      # Persistencia (DbContext, Configuracoes, Migrations, Repositorios), Notificacoes, Seguranca
│  └─ Oficina.Api/                 # Endpoints, Presenters, Configuracao, Program.cs
├─ tests/
│  ├─ Oficina.UnitTests/           # Domain + Application
│  ├─ Oficina.IntegrationTests/    # API + PostgreSQL + Mailpit (Testcontainers)
│  └─ carga/                       # teste de carga (k6)
├─ Dockerfile
├─ docker-compose.yml
└─ .env.example
```

## Documentação DDD

- Event Storming (Miro): [https://miro.com/app/board/uXjVEbecZK4=/?share_link_id=246853268170](https://miro.com/app/board/uXjVEbecZK4=/?share_link_id=246853268170)
- Exportações do board: [`event-storming.pdf`](docs/ddd/event-storming.pdf) (fluxos de criação e acompanhamento da OS e gestão de peças e insumos) · [`diagramas.pdf`](docs/ddd/diagramas.pdf) (máquina de estados, mapa de contextos, agregados e linguagem ubíqua)
- Exportação e modelo de domínio: [`docs/ddd/`](docs/ddd/), incluindo [linguagem ubíqua, bounded contexts, agregados, eventos e matriz documentação ↔ código](docs/ddd/linguagem-ubiqua.md)

## Vídeos

- **Fase 2:** em produção
- Fase 1: [https://www.youtube.com/watch?v=zyQWVv1uUpM](https://www.youtube.com/watch?v=zyQWVv1uUpM)
