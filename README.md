# Oficina Mecânica — Sistema Integrado de Atendimento e Execução de Serviços

Back-end para uma oficina mecânica de médio porte gerenciar **ordens de serviço**, **clientes e veículos**, **catálogo de serviços** e **peças/insumos com estoque**, permitindo que o **cliente acompanhe e aprove o orçamento pela API**. Nesta fase, a aplicação passa a rodar em **Kubernetes**, com escala automática, infraestrutura em **Terraform** e deploy por **CI/CD**.

Tech Challenge — Fase 2 · FIAP PosTech Software Architecture (SOAT) · Grupo 68

## Objetivos da Fase 2

Evoluir a aplicação da Fase 1 para ganhar qualidade, resiliência e escalabilidade. Para avaliar a entrega, siga a [validação passo a passo](#validação-da-fase-2-passo-a-passo).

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

| Ferramenta | Para quê | Conferir com |
|---|---|---|
| [Docker](https://www.docker.com/) com Docker Compose | Tudo: aplicação, cluster e testes de integração | `docker info` |
| [.NET SDK 10](https://dotnet.microsoft.com/download) | Gerar as senhas e rodar os testes | `dotnet --version` |
| [Terraform](https://developer.hashicorp.com/terraform/install) 1.10 ou mais novo | Criar o cluster e o banco | `terraform version` |
| [kubectl](https://kubernetes.io/docs/tasks/tools/) | Publicar no Kubernetes | `kubectl version --client` |
| [kind](https://kind.sigs.k8s.io/docs/user/quick-start/#installation) **0.33** | Carregar a imagem no cluster (versões antigas falham) | `kind version` |

Para a execução local com Docker Compose, bastam o Docker e o .NET SDK.

```bash
git clone https://github.com/danielcruzdev/oficina-mecanica-soat.git
cd oficina-mecanica-soat
```

Todos os comandos deste README partem dessa pasta. Onde Bash e PowerShell diferem, há as duas versões.

## Senhas e chaves

Nenhuma senha vem pronta no repositório: os arquivos de exemplo trazem textos como `troque-por-...`, que precisam ser substituídos. Para gerar cada valor, informe o tamanho desejado:

```bash
dotnet run scripts/gerar-senha.cs 48
```

A saída é uma senha aleatória só com letras e números, pronta para copiar. **Rode uma vez para cada campo**, para não repetir valores.

| Ambiente | Onde | Campo | Tamanho |
|---|---|---|---|
| Docker Compose | `.env` | `POSTGRES_PASSWORD` | mínimo 8 (sugerido 24) |
| Docker Compose | `.env` | `JWT_KEY` | mínimo **32** (sugerido 48) |
| Docker Compose | `.env` | `INTEGRACAO_TOKEN` | mínimo **32** (sugerido 48) |
| Kubernetes | variável `TF_VAR_postgres_password` | senha do banco | mínimo 8 (sugerido 24) |
| Kubernetes | `k8s/secret.yaml` | `Jwt__Key` | mínimo **32** (sugerido 48) |
| Kubernetes | `k8s/secret.yaml` | `Integracao__Token` | mínimo **32** (sugerido 48) |

- **`JWT_KEY` / `Jwt__Key`** assina os tokens de login. O mínimo de 32 caracteres (256 bits) é exigência do algoritmo HS256.
- **`INTEGRACAO_TOKEN` / `Integracao__Token`** é a credencial do sistema externo que aprova ou recusa orçamentos.
- Com menos de 32 caracteres nesses dois campos, a API não inicia e informa qual está errado.
- **Sem o .NET SDK:** use `openssl rand -hex 32` ou um gerador on-line, como o do [LastPass](https://www.lastpass.com/pt/features/password-generator), com o tamanho da tabela e marcando **só letras e números**. Símbolos como `;`, `#`, `$` e `:` têm significado próprio nesses arquivos e podem quebrar a configuração.

Os arquivos preenchidos (`.env` e `k8s/secret.yaml`) estão no `.gitignore` e nunca devem ir para o repositório.

## Execução local (Docker Compose)

A forma mais rápida de ver a API funcionando, sem Kubernetes.

```bash
cp .env.example .env
```

Abra o `.env`, troque os três valores da tabela acima e suba o ambiente:

```bash
docker compose up -d --build
```

| O quê | Endereço |
|---|---|
| Swagger | `http://localhost:8080/swagger` |
| Verificação de saúde (deve responder `Healthy`) | `http://localhost:8080/health` |
| E-mails enviados aos clientes (Mailpit; nada sai para a internet) | `http://localhost:8025` |

As migrations e os dados de demonstração são aplicados automaticamente. Para parar, `docker compose down` (com `-v`, apaga também os dados).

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

## Validação da Fase 2, passo a passo

O roteiro cria o ambiente completo do zero e valida cada requisito do Tech Challenge. Leva cerca de 20 minutos, roda só na sua máquina e não gera custo.

| Requisito | Onde é validado |
|---|---|
| Provisionamento do cluster e do banco com Terraform | [Passos 1 e 2](#1-criar-o-cluster-terraform) |
| Deployment, Service, ConfigMap, Secret e HPA | [Passo 3](#3-publicar-a-api-kubernetes) |
| APIs de abertura, status, decisão externa e listagem; e-mail de status | [Passo 4](#4-validar-as-apis-e-os-e-mails) |
| Escalabilidade automática | [Passo 5](#5-validar-a-escala-automática) |
| CI/CD | [Passo 6](#6-validar-o-cicd) |
| Testes automatizados | [Testes](#testes) |

### 1. Criar o cluster (Terraform)

```bash
terraform -chdir=infra/cluster init
terraform -chdir=infra/cluster apply
```

Confirme com `yes`, a palavra inteira e em minúsculas. O Terraform grava a credencial de acesso em `infra/cluster/oficina-config`. Aponte o `kubectl` para ela e confira o nó:

```bash
# Bash
export KUBECONFIG="$PWD/infra/cluster/oficina-config"
kubectl get nodes
```

```powershell
# PowerShell
$env:KUBECONFIG = "$PWD\infra\cluster\oficina-config"
kubectl get nodes
```

**Esperado:** `oficina-control-plane` com status `Ready`.

> A variável `KUBECONFIG` vale só para o terminal atual. Repita essa linha em cada terminal novo que for usar `kubectl`.

### 2. Criar o banco de dados (Terraform)

Gere a senha do banco direto na variável que o Terraform lê:

```bash
# Bash
export TF_VAR_postgres_password="$(dotnet run scripts/gerar-senha.cs 24)"
```

```powershell
# PowerShell
$env:TF_VAR_postgres_password = dotnet run scripts/gerar-senha.cs 24
```

```bash
terraform -chdir=infra/banco init
terraform -chdir=infra/banco apply
```

**Esperado:** `Apply complete! Resources: 5 added`.

Você não precisa anotar essa senha: ela fica no Secret `postgres` do cluster, de onde a API a lê.

| Pasta | Recursos criados |
|---|---|
| [`infra/cluster`](infra/cluster) | Cluster **kind** `oficina` (Kubernetes 1.37, 1 nó), com a API exposta em `localhost:8088` |
| [`infra/banco`](infra/banco) | Namespace `oficina`; **PostgreSQL 17** (StatefulSet com volume de 1 GiB, Service e Secret com a senha); **metrics-server**, que fornece as métricas ao HPA |

O state do Terraform guarda a senha do banco e, por isso, fica fora do Git.

### 3. Publicar a API (Kubernetes)

Crie o arquivo de segredos e troque os dois valores por senhas de 48 caracteres, geradas como em [Senhas e chaves](#senhas-e-chaves):

```bash
cp k8s/secret.yaml.example k8s/secret.yaml
```

O resultado deve ficar assim, sem aspas:

```yaml
stringData:
  Jwt__Key: SUA_PRIMEIRA_SENHA_DE_48_CARACTERES
  Integracao__Token: SUA_SEGUNDA_SENHA_DE_48_CARACTERES
```

Gere a imagem, carregue no cluster e publique:

```bash
docker build -t oficina-api:local .
kind load docker-image oficina-api:local --name oficina
kubectl apply -f k8s/
kubectl rollout status deploy/oficina-api -n oficina
```

Espere 1 minuto, que é o tempo da primeira medição de consumo, e confira:

```bash
kubectl get pods,svc,hpa,configmap,secret -n oficina
```

**Esperado:** 2 pods `oficina-api`, o `mailpit` e o `postgres-0` em `Running`, e o HPA com percentuais de CPU e memória. O Swagger abre em `http://localhost:8088/swagger`.

| Manifesto | Conteúdo |
|---|---|
| [`deployment.yaml`](k8s/deployment.yaml) | API, com limites de CPU e memória e verificação de prontidão em `/health` |
| [`service.yaml`](k8s/service.yaml) | Expõe a API na porta 30080 do nó, mapeada para `localhost:8088` |
| [`hpa.yaml`](k8s/hpa.yaml) | De 2 a 5 réplicas, com alvo de 60% de CPU e 80% de memória |
| [`configmap.yaml`](k8s/configmap.yaml) | Configurações não sensíveis: JWT (emissor e audiência) e SMTP |
| [`secret.yaml.example`](k8s/secret.yaml.example) | Modelo do Secret: chave JWT e token de integração |
| [`mailpit.yaml`](k8s/mailpit.yaml) | Caixa de e-mail de teste |

Para publicar uma nova versão da API, repita o `docker build` e o `kind load` e rode `kubectl rollout restart deploy/oficina-api -n oficina`.

### 4. Validar as APIs e os e-mails

**Abra a caixa de e-mail** em outro terminal (com o `KUBECONFIG` definido) e deixe o comando rodando. Os e-mails aparecem em `http://localhost:8026`:

```bash
kubectl port-forward -n oficina svc/mailpit 8026:8025
```

**Autentique-se no Swagger**, em `http://localhost:8088/swagger`:

1. Em `POST /api/v1/auth/login`, envie `{ "login": "admin@oficina.local", "senha": "Admin@123" }` e copie o `accessToken` da resposta.
2. Clique em **Authorize**, cole o token em `Bearer` e, em `Integracao`, o valor de `Integracao__Token` do `k8s/secret.yaml`.

**Siga o fluxo de uma OS**, na ordem (todas as rotas começam com `/api/v1`):

| # | Chamada | Esperado | E-mail |
|---|---|---|---|
| 1 | `GET /servicos` e `GET /pecas` | Listas do catálogo; copie o `id` de um serviço e o de uma peça | — |
| 2 | `POST /ordens-servico` com o corpo abaixo | **201**, com `id` e `numero`, status `Recebida` | Recebida |
| 3 | `GET /ordens-servico/{id}/status` | **200**: `{ "numero": "OS-...", "status": "Recebida" }` | — |
| 4 | `POST /ordens-servico/{id}/diagnostico` | `EmDiagnostico` | Em diagnóstico |
| 5 | `POST /ordens-servico/{id}/orcamento/envio` | `AguardandoAprovacao` | Aguardando aprovação, com o valor |
| 6 | `GET /ordens-servico` | A OS na lista, ordenada por prioridade de status | — |
| 7 | `POST /integracoes/orcamentos/decisao` com `{ "numeroOS": "OS-...", "decisao": "Aprovado" }` | **200**, `EmExecucao` | Em execução |
| 8 | A mesma chamada do item 7, de novo | **409**: a decisão não é aplicada duas vezes | — |
| 9 | `POST /ordens-servico/{id}/execucao/finalizacao` | `Finalizada` | Finalizada |
| 10 | `POST /ordens-servico/{id}/entrega` | `Entregue` | Entregue |
| 11 | `GET /ordens-servico` | A OS **não aparece mais**: finalizadas e entregues saem da lista | — |

Corpo do item 2 (cliente e veículo novos são cadastrados na hora):

```json
{
  "documentoCliente": "123.456.789-09",
  "cliente": { "nome": "Joao Pereira", "email": "joao@email.com", "telefone": "11988887777" },
  "veiculo": { "placa": "JOA1B23", "marca": "Fiat", "modelo": "Argo", "ano": 2022 },
  "descricaoProblema": "Barulho ao frear",
  "servicos": [{ "servicoId": "ID_DO_SERVICO" }],
  "pecas": [{ "pecaId": "ID_DA_PECA", "quantidade": 2 }]
}
```

No fim, a caixa de e-mail tem **6 mensagens** para `joao@email.com`, uma por status. Para testar a recusa, abra outra OS e envie `{ "numeroOS": "OS-...", "decisao": "Recusado", "motivo": "Caro" }` no item 7: a OS vai direto para `Finalizada`.

<details>
<summary>O mesmo fluxo pelo terminal (PowerShell no Windows)</summary>

```powershell
$api = "http://localhost:8088/api/v1"
$json = "Content-Type: application/json"

$login = '{ "login": "admin@oficina.local", "senha": "Admin@123" }' |
  curl.exe -s -X POST "$api/auth/login" -H $json --data-binary "@-" | ConvertFrom-Json
$auth = "Authorization: Bearer $($login.accessToken)"
$token = (Select-String "Integracao__Token:" k8s/secret.yaml).Line -replace '.*Integracao__Token:|["\s]', ''

$servico = (curl.exe -s "$api/servicos" -H $auth | ConvertFrom-Json)[0].id
$peca = (curl.exe -s "$api/pecas" -H $auth | ConvertFrom-Json)[0].id

$os = @"
{
  "documentoCliente": "123.456.789-09",
  "cliente": { "nome": "Joao Pereira", "email": "joao@email.com", "telefone": "11988887777" },
  "veiculo": { "placa": "JOA1B23", "marca": "Fiat", "modelo": "Argo", "ano": 2022 },
  "descricaoProblema": "Barulho ao frear",
  "servicos": [{ "servicoId": "$servico" }],
  "pecas": [{ "pecaId": "$peca", "quantidade": 1 }]
}
"@ | curl.exe -s -X POST "$api/ordens-servico" -H $auth -H $json --data-binary "@-" | ConvertFrom-Json
$rota = "$api/ordens-servico/$($os.id)"
$decisao = "{ ""numeroOS"": ""$($os.numero)"", ""decisao"": ""Aprovado"" }"

curl.exe -s "$rota/status" -H $auth
curl.exe -s -o NUL -w "`ndiagnostico: %{http_code}`n" -X POST "$rota/diagnostico" -H $auth
curl.exe -s -o NUL -w "envio do orcamento: %{http_code}`n" -X POST "$rota/orcamento/envio" -H $auth
$decisao | curl.exe -s -o NUL -w "decisao externa: %{http_code}`n" -X POST "$api/integracoes/orcamentos/decisao" -H "X-Integracao-Token: $token" -H $json --data-binary "@-"
$decisao | curl.exe -s -o NUL -w "decisao repetida: %{http_code}`n" -X POST "$api/integracoes/orcamentos/decisao" -H "X-Integracao-Token: $token" -H $json --data-binary "@-"
curl.exe -s -o NUL -w "finalizacao: %{http_code}`n" -X POST "$rota/execucao/finalizacao" -H $auth
curl.exe -s -o NUL -w "entrega: %{http_code}`n" -X POST "$rota/entrega" -H $auth
curl.exe -s "$rota/status" -H $auth
```
</details>

<details>
<summary>O mesmo fluxo pelo terminal (Bash)</summary>

```bash
api="http://localhost:8088/api/v1"
json="Content-Type: application/json"
campo() { grep -o "\"$1\":\"[^\"]*\"" | head -1 | cut -d'"' -f4; }

auth="Authorization: Bearer $(curl -s -X POST "$api/auth/login" -H "$json" \
  -d '{ "login": "admin@oficina.local", "senha": "Admin@123" }' | campo accessToken)"
token="$(sed -n 's/^ *Integracao__Token: *//p' k8s/secret.yaml | tr -d '"\r')"

servico="$(curl -s "$api/servicos" -H "$auth" | campo id)"
peca="$(curl -s "$api/pecas" -H "$auth" | campo id)"

os="$(curl -s -X POST "$api/ordens-servico" -H "$auth" -H "$json" -d '{
  "documentoCliente": "123.456.789-09",
  "cliente": { "nome": "Joao Pereira", "email": "joao@email.com", "telefone": "11988887777" },
  "veiculo": { "placa": "JOA1B23", "marca": "Fiat", "modelo": "Argo", "ano": 2022 },
  "descricaoProblema": "Barulho ao frear",
  "servicos": [{ "servicoId": "'"$servico"'" }],
  "pecas": [{ "pecaId": "'"$peca"'", "quantidade": 1 }]
}')"
rota="$api/ordens-servico/$(echo "$os" | campo id)"
decisao="{ \"numeroOS\": \"$(echo "$os" | campo numero)\", \"decisao\": \"Aprovado\" }"

curl -s "$rota/status" -H "$auth"
curl -s -o /dev/null -w "\ndiagnostico: %{http_code}\n" -X POST "$rota/diagnostico" -H "$auth"
curl -s -o /dev/null -w "envio do orcamento: %{http_code}\n" -X POST "$rota/orcamento/envio" -H "$auth"
curl -s -o /dev/null -w "decisao externa: %{http_code}\n" -X POST "$api/integracoes/orcamentos/decisao" -H "X-Integracao-Token: $token" -H "$json" -d "$decisao"
curl -s -o /dev/null -w "decisao repetida: %{http_code}\n" -X POST "$api/integracoes/orcamentos/decisao" -H "X-Integracao-Token: $token" -H "$json" -d "$decisao"
curl -s -o /dev/null -w "finalizacao: %{http_code}\n" -X POST "$rota/execucao/finalizacao" -H "$auth"
curl -s -o /dev/null -w "entrega: %{http_code}\n" -X POST "$rota/entrega" -H "$auth"
curl -s "$rota/status" -H "$auth"
```
</details>

Pelo terminal, o esperado é `200` em todas as linhas, exceto `decisao repetida: 409`, com o status indo de `Recebida` para `Entregue`.

### 5. Validar a escala automática

Em um terminal (com o `KUBECONFIG` definido), acompanhe as réplicas:

```bash
kubectl get hpa -n oficina -w
```

Em outro, gere a carga com o [k6](tests/carga/carga.js): 30 usuários simultâneos por 2min30, consultando e abrindo OS.

```bash
docker run --rm --network kind -v "${PWD}/tests/carga:/carga" grafana/k6:2.4.0 run /carga/carga.js
```

**Esperado:** a CPU passa de 60%, e a coluna `REPLICAS` sobe de 2 até 5 em cerca de 1 minuto. No fim, o k6 mostra `http_req_failed` abaixo de 1%. A volta para 2 réplicas acontece uns 5 minutos depois.

<details>
<summary>Resultado de referência</summary>

| Medida | Resultado |
|---|---|
| Requisições | 20.027, sem nenhuma falha |
| Tempo de resposta (p95) | 51,6 ms |
| Réplicas | de 2 para 5 |
| CPU por pod, sobre o valor reservado | de 221% para cerca de 54% |
</details>

A carga abre cerca de 2 mil OS no banco. Para voltar ao estado inicial, refaça os passos 2 e 3 depois de `kubectl delete -f k8s/` e `terraform -chdir=infra/banco destroy`.

### 6. Validar o CI/CD

As execuções ficam na [aba Actions](https://github.com/danielcruzdev/oficina-mecanica-soat/actions/workflows/ci.yml). Abra a mais recente da branch `main`:

- **Build, testes e imagem:** compila, roda os testes e gera a imagem Docker. Também roda em todo pull request.
- **Deploy no Kubernetes:** cria um cluster temporário com Terraform, cria o banco, aplica os manifestos e termina com `Healthy` no passo "Confere a API no ar".

As senhas do pipeline são sorteadas a cada execução, então não há nada para configurar no GitHub.

### 7. Limpar o ambiente

```bash
kubectl delete -f k8s/
terraform -chdir=infra/banco destroy
terraform -chdir=infra/cluster destroy
```

O `infra/banco` pede a variável `TF_VAR_postgres_password` também no `destroy`; qualquer valor válido serve.

### Problemas comuns

| Sintoma | Causa e solução |
|---|---|
| `Apply cancelled` | A confirmação do Terraform é `yes`, por extenso e em minúsculas |
| Erro citando `docker info` no `apply` do cluster | O Docker está parado. Abra o Docker Desktop e repita |
| `failed to detect containerd snapshotter` no `kind load` | `kind` antigo. Confira com `kind version` se é o 0.33 e se não há outro instalado (`where.exe kind` no Windows, `which -a kind` no Linux e no Mac) |
| Pods em `ErrImagePull` ou `ImagePullBackOff` | A imagem não foi carregada. Repita o `kind load` e rode `kubectl rollout restart deploy/oficina-api -n oficina` |
| Pods da API em `CrashLoopBackOff` | Veja o motivo com `kubectl logs -n oficina deploy/oficina-api`. O mais comum é uma senha com menos de 32 caracteres no `k8s/secret.yaml` |
| HPA com `<unknown>` | Normal no primeiro minuto. Se continuar, confira o `metrics-server` com `kubectl get pods -n kube-system` |
| `kubectl` não encontra o cluster | Falta definir o `KUBECONFIG` neste terminal (passo 1) |
| A API deixou de conectar ao banco depois de trocar a senha | A senha vale desde a criação do banco. Recrie-o: `docker compose down -v`, ou `destroy` e `apply` em `infra/banco` |
| `Já existe` ou nome de cliente diferente ao abrir a OS | O CPF já estava cadastrado, e a API mantém o cadastro atual. Use outro CPF e outra placa |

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
├─ scripts/gerar-senha.cs          # gera as senhas dos arquivos de configuração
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
