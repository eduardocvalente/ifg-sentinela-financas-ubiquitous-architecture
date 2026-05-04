# Sentinela Finance

> **Trabalho Final — Arquitetura de Software & Software Ubíquo**
> Bacharelado em Engenharia de Software · IFG 
> Eduardo Costa Valente · Maio/2026

Sistema de monitoramento financeiro corporativo em tempo real. Analisa saldo, pagamentos e entradas de cada empresa a cada **15 minutos** e entrega alertas coloridos num painel WPF e como **push notification no celular do gestor** — sem que ele precise abrir nenhum sistema bancário.

---

## Sumário

1. [Visão Geral](#1-visão-geral)
2. [Por que é Ubíquo?](#2-por-que-é-ubíquo)
3. [Arquitetura Hexagonal](#3-arquitetura-hexagonal)
4. [Componentes do Sistema](#4-componentes-do-sistema)
5. [Fluxo Principal](#5-fluxo-principal)
6. [Fluxo de Configuração (Primeiro Uso)](#6-fluxo-de-configuração-primeiro-uso)
7. [Fluxo de Dados entre Camadas](#7-fluxo-de-dados-entre-camadas)
8. [Modelo de Dados](#8-modelo-de-dados)
9. [Padrões e Boas Práticas](#9-padrões-e-boas-práticas)
10. [Como Rodar Localmente](#10-como-rodar-localmente)
11. [Estrutura do Repositório](#11-estrutura-do-repositório)
12. [Tecnologias](#12-tecnologias)
13. [Débitos e Próximos Passos](#13-débitos-e-próximos-passos)

---

## 1. Visão Geral

O **Sentinela Finance** resolve um problema comum em pequenas e médias empresas: a falta de visibilidade proativa sobre a saúde financeira.

| Problema | Solução |
|---|---|
| Gestor não sabe que tem pagamento vencendo amanhã | Alerta **Laranja** enviado com 2 dias de antecedência |
| Saldo insuficiente só descoberto ao tentar pagar | Alerta **Vermelho** gerado automaticamente a cada ciclo |
| Gestor precisa acessar o banco manualmente | Push notification chega ao celular sem nenhuma ação |
| Dados financeiros em silos | Painel unificado para múltiplos CNPJs |

### Painel em operação

![Painel WPF em operação](readmeimagens/foto_painel_exemplo.png)

O painel muda de cor conforme o nível de criticidade:

| Cor | Nível | Quando dispara |
|---|---|---|
| 🟢 Verde | Normal | Nenhuma regra aplicável — caixa estável |
| 🔵 Azul | Info | Entrada ≥ R$ 5.000 nas últimas 24 h |
| 🟠 Laranja | Alerta | Existe pagamento vencendo em até 2 dias |
| 🔴 Vermelho | Crítico | Saldo insuficiente para cobrir compromissos do dia |

---

## 2. Por que é Ubíquo?

O projeto foi avaliado pelo *Checklist de Avaliação de Proposta de Sistema Ubíquo* da disciplina, obtendo **82/100** — faixa *"Proposta fortemente aderente à computação ubíqua"*.

| Critério Ubíquo | Como o sistema atende |
|---|---|
| Integração com o ambiente físico | Monitora contas bancárias, saldos e vencimentos reais de PMEs |
| Dispositivos distribuídos | Worker (servidor) + PostgreSQL + Mosquitto (MQTT) + Painel WPF (desktop) + Smartphone (FCM) |
| Comunicação em rede | MQTT QoS 1 entre Worker ↔ Mosquitto ↔ Painel; HTTPS/Firebase para push ao celular |
| Sensibilidade ao contexto | Coleta saldo, pagamentos do dia/7 dias, entradas 24 h e lista de vencimentos por CNPJ |
| Interpretação de contexto | `MotorRegraContexto` classifica a situação em Crítico / Alerta / Info / Normal |
| Adaptação automática | Ciclo de 15 min dispara sem interação humana; painel muda de cor automaticamente |
| Pró-atividade | Alerta com até 2 dias de antecedência; push notification sem o gestor consultar o banco |
| Baixa intrusão | Notificações chegam silenciosamente ao painel e ao celular |
| Mobilidade | Firebase Cloud Messaging entrega alertas ao celular independente de localização |
| Transparência operacional | Gestor vê cores e mensagens sem precisar entender MQTT, Docker ou PostgreSQL |

---

## 3. Arquitetura Hexagonal

O sistema adota a **Arquitetura Hexagonal** (*Ports & Adapters*, Alistair Cockburn), combinada com princípios de *Domain-Driven Design*.

```
┌──────────────────────────────────────────────────────────┐
│                        DOMÍNIO                           │
│   Entidades · Regras de Negócio · Ports (Interfaces)     │
│          Sem nenhuma dependência externa                  │
├───────────────────────┬──────────────────────────────────┤
│      APLICAÇÃO        │         INFRAESTRUTURA           │
│  MonitorFinanceiro    │  EF Core · MQTTnet · Firebase    │
│  UseCase              │  OFXImporter · PostgreSQL        │
│  MotorRegraContexto   │                                  │
├───────────────────────┴──────────────────────────────────┤
│  APRESENTAÇÃO: Worker Service (15 min) · Painel WPF      │
└──────────────────────────────────────────────────────────┘
```

> **Princípio central:** o domínio não conhece nada do mundo externo. Toda comunicação com banco, MQTT ou Firebase ocorre via interfaces (*Ports*) definidas no domínio e implementadas na infraestrutura (*Adapters*).

### Diagrama de Componentes

![Diagrama de componentes e arquitetura em camadas](readmeimagens/arquitetura_componentes.png)

---

## 4. Componentes do Sistema

| Módulo | Responsabilidade |
|---|---|
| `domain` | Núcleo de negócio: entidades, ports (interfaces), enums, Result pattern. **Sem dependências externas.** |
| `application` | Casos de uso e motor de regras. Orquestra o fluxo via interfaces do domínio. |
| `infra` | Adapters: EF Core (PostgreSQL), MQTTnet, Firebase Admin SDK, parser OFX. |
| `worker` | Windows Service (.NET 8) com dois background workers: ciclo de 15 min e publicador de outbox (10 s). |
| `painel` | App WPF (.NET 10): exibe alertas em tempo real via MQTT com código de cores. |
| `setup` | Instalador WPF: extrai binários, registra o Windows Service e cria atalhos. |
| `domain.tests` | Testes unitários de entidades e regras (xUnit + FluentAssertions). |
| `application.tests` | Testes unitários dos casos de uso com mocks (Moq). |

### Ports do Domínio

```csharp
// Ports Driven (saída — implementados pela infra)
IFinanceiroRepository   // busca dados do banco
IAlertaPublisher        // publica no MQTT
IPushNotificationService // envia push via Firebase

// Ports Driving (entrada — implementados pela application)
IMonitorFinanceiroUseCase
```

---

## 5. Fluxo Principal

O `MonitorFinanceiroWorker` executa este ciclo a cada **15 minutos** para cada CNPJ configurado:

![Fluxo principal de monitoramento](readmeimagens/fluxo_principal.png)

### Passo a passo

```
1. Worker acorda → itera sobre lista de CNPJs do appsettings.json

2. Coleta dados → IFinanceiroRepository.ObterDadosAsync(cnpj)
   Retorna DadosFinanceiros:
     ├── SaldoConta
     ├── TotalPagamentosHoje
     ├── TotalPagamentos7Dias
     ├── EntradaUltimas24h
     └── List<Pagamento> (pendentes)

3. Avalia regras → MotorRegraContexto.Avaliar(dados)
   Ordem de prioridade:
     a) RegraSaldoInsuficiente  → Saldo < PagamentosHoje          → CRÍTICO
     b) RegraPagamentoVencendo  → Vencimento em ≤ 2 dias          → ALERTA
     c) RegraEntradaRelevante   → Entrada ≥ R$ 5.000 em 24 h      → INFO
     d) nenhuma aplicável                                          → NORMAL
   Retorna SituacaoFinanceira (nível + mensagem + CNPJ + momento)

4. Persiste (transação única):
     ├── INSERT em historico_situacoes
     └── INSERT em outbox_mensagens  ← garante entrega mesmo se MQTT cair

5. OutboxPublisherWorker (a cada 10 s):
     └── Publica no tópico MQTT  financeiro/alerta/{CNPJ}
         e marca publicado_em = NOW()

6. Painel WPF recebe payload JSON via MQTT e exibe com cor por nível
```

### Diagrama de Sequência

![Diagrama de sequência completo](readmeimagens/diagrama_sequencia.png)

### Payload MQTT

```json
{
  "Cnpj": "12345678000195",
  "Nivel": "Critico",
  "Mensagem": "Saldo R$ 500,00 insuficiente para pagamentos de R$ 1.200,00",
  "Momento": "2026-05-04T09:00:00.0000000Z"
}
```

Tópico: `financeiro/alerta/{CNPJ}` — o painel subscreve `financeiro/alerta/#`.

---

## 6. Fluxo de Configuração (Primeiro Uso)

Quando `Configurado = false` no `appsettings.json`, o painel abre um wizard de configuração:

![Fluxo de configuração inicial](readmeimagens/fluxo_autenticacao.png)

![Tela de configuração do painel](readmeimagens/foto_painel_configuracao.png)

### Etapas do Wizard

1. Informar host, porta, database, usuário e senha do PostgreSQL
2. Clicar "Testar Conexão DB" — timeout de 6 s
3. Informar host e porta do broker MQTT
4. Clicar "Testar MQTT" — tenta conectar ao broker
5. Adicionar CNPJs das empresas (validação de 14 dígitos)
6. Salvar → `appsettings.json` recebe `Configurado = true`
7. Painel conecta ao MQTT e exibe histórico via `DISTINCT ON (cnpj)`

---

## 7. Fluxo de Dados entre Camadas

![Fluxo de dados entre camadas](readmeimagens/fluxo_dados.png)

O diagrama mostra o caminho de uma requisição:

```
Worker → UseCase → MotorRegraContexto → Regras
                ↕
         IFinanceiroRepository
                ↕
         FinanceiroRepository (EF Core)
                ↕
           PostgreSQL
                ↓
         outbox_mensagens
                ↓
      OutboxPublisherWorker → MqttAlertaPublisher → Mosquitto → Painel WPF
                                                              → Firebase → Celular
```

---

## 8. Modelo de Dados

### Diagrama ER

![Diagrama Entidade-Relacionamento](readmeimagens/diagrama_er.png)

### Tabelas

#### `empresas`
| Coluna | Tipo | Descrição |
|---|---|---|
| `id` | SERIAL PK | Identificador interno |
| `cnpj` | CHAR(14) UNIQUE | CNPJ sem formatação |
| `razao_social` | VARCHAR(200) | Nome da empresa |
| `saldo_conta` | NUMERIC(18,2) | Saldo atual em conta |
| `saldo_comprometido` | NUMERIC(18,2) | Valor já comprometido |
| `device_token_fcm` | VARCHAR(500) | Token Firebase para push |

#### `pagamentos`
| Coluna | Tipo | Descrição |
|---|---|---|
| `id` | SERIAL PK | Identificador |
| `descricao` | VARCHAR(200) | Descrição do compromisso |
| `valor` | NUMERIC(18,2) CHECK > 0 | Valor em R$ |
| `vencimento` | DATE | Data de vencimento |
| `cnpj` | CHAR(14) FK → empresas | CNPJ da empresa |
| `status` | VARCHAR(20) | `Pendente` · `Pago` · `Vencido` · `Cancelado` |

#### `historico_situacoes`
| Coluna | Tipo | Descrição |
|---|---|---|
| `id` | SERIAL PK | Identificador |
| `cnpj` | VARCHAR(14) | CNPJ da empresa |
| `nivel` | VARCHAR(20) | `Normal` · `Info` · `Alerta` · `Critico` |
| `mensagem` | VARCHAR(500) | Descrição do alerta |
| `registrado_em` | TIMESTAMPTZ | Momento do registro |

#### `outbox_mensagens` (Outbox Pattern)
| Coluna | Tipo | Descrição |
|---|---|---|
| `id` | UUID PK | Identificador único |
| `topico` | VARCHAR(200) | Tópico MQTT de destino |
| `payload` | TEXT | JSON a ser publicado |
| `criado_em` | TIMESTAMPTZ | Quando foi criado |
| `publicado_em` | TIMESTAMPTZ NULL | `NULL` = pendente; preenchido após publicar |

> A tabela `outbox_mensagens` tem índice parcial `WHERE publicado_em IS NULL` — garante que o `OutboxPublisherWorker` varra apenas os registros pendentes a cada 10 s.

### Entidades de Domínio

```csharp
// Pagamento — criado APENAS via factory method (invariantes garantidas)
var result = Pagamento.Criar(id, descricao, valor, vencimento, cnpj, statusRaw);
// result.IsSuccess == false se cnpj != 14 dígitos, valor <= 0 ou descricao vazia

// SituacaoFinanceira — factory methods semânticos
SituacaoFinanceira.Critica(cnpj, "Saldo R$ 500 insuficiente para R$ 1.200");
SituacaoFinanceira.Alerta(cnpj, "2 pagamentos vencendo em 2 dias");
SituacaoFinanceira.Informativa(cnpj, "Entrada de R$ 8.000 nas últimas 24 h");
SituacaoFinanceira.Normal(cnpj);
```

---

## 9. Padrões e Boas Práticas

| Padrão | Onde é aplicado |
|---|---|
| **Hexagonal / Ports & Adapters** | Domínio isolado; infraestrutura substituível via interfaces |
| **Strategy** | `IRegraContexto` + `MotorRegraContexto` — novas regras sem alterar o motor |
| **Result / Railway Oriented** | `Result<T>` elimina exceções para controle de fluxo |
| **Repository** | `IFinanceiroRepository` abstrai EF Core e SQL do domínio |
| **Outbox Pattern** | Persistência atômica; garante entrega MQTT mesmo com broker indisponível |
| **Factory Method** | `SituacaoFinanceira.Critica()`, `Pagamento.Criar()` — criação com semântica de negócio |
| **Data Mapper** | `PagamentoMapper` separa entidades de domínio das entidades EF Core |
| **Dependency Injection** | Toda composição via `IServiceCollection` no startup |

### SOLID na prática

- **S** — `MqttAlertaPublisher` só publica; `FinanceiroRepository` só persiste
- **O** — novas regras de alerta adicionadas sem modificar `MotorRegraContexto`
- **L** — qualquer `IAlertaPublisher` pode substituir `MqttAlertaPublisher`
- **I** — ports separados: `IFinanceiroRepository` vs `IAlertaPublisher` vs `IPushNotificationService`
- **D** — application depende de interfaces (domínio), não de implementações concretas

---

## 10. Como Rodar Localmente

### Pré-requisitos

- Docker Desktop
- .NET 8 SDK
- .NET 10 SDK (para o Painel WPF)

### 1. Subir a infraestrutura

```bash
docker compose up -d
```

Isso inicia:
- **PostgreSQL 16** na porta `5433`
- **Eclipse Mosquitto 2** nas portas `1883` (TCP) e `9001` (WebSocket)

### 2. Popular o banco com dados de exemplo

```bash
docker exec -i sentinela-postgres psql -U postgres -d sentinela_finance_dev < infra/sql/seed.sql
```

O seed cria 3 empresas de exemplo com situações diferentes:
- `Alpha Ltda` — Alerta (pagamento vencendo amanhã)
- `Beta Comercio` — Crítico (saldo insuficiente)
- `Gamma Servicos` — Normal (situação estável)

### 3. Rodar o Worker

```bash
cd src/sentinela-finance.worker
dotnet run
```

O Worker executa o ciclo de monitoramento a cada 15 min e o publisher de outbox a cada 10 s.

### 4. Rodar o Painel

```bash
cd src/sentinela-finance.painel
dotnet run
```

Na primeira execução, o wizard de configuração abre. Configure:
- **DB**: `localhost:5433` / db `sentinela_finance_dev` / user `postgres` / senha `postgres`
- **MQTT**: `localhost:1883`
- **CNPJs**: `12345678000195`, `98765432000100`, `11222333000181`

### Configuração do appsettings.json (Worker)

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5433;Database=sentinela_finance_dev;Username=postgres;Password=postgres"
  },
  "Mqtt": {
    "Host": "localhost",
    "Port": 1883
  },
  "Monitoramento": {
    "CnpjList": ["12345678000195", "98765432000100", "11222333000181"],
    "IntervaloMinutos": 15
  }
}
```

---

## 11. Estrutura do Repositório

```
sentinela-finance/
├── src/
│   ├── sentinela-finance.domain/          # Núcleo — zero dependências externas
│   │   ├── Entities/                      # Pagamento, DadosFinanceiros, SituacaoFinanceira
│   │   ├── Ports/                         # Interfaces Driven e Driving
│   │   ├── Enums/                         # NivelAlerta, StatusPagamento
│   │   ├── Errors/                        # DomainError e subtipos
│   │   └── Results/                       # Result<T>
│   │
│   ├── sentinela-finance.application/     # Casos de uso e motor de regras
│   │   ├── UseCases/                      # MonitorFinanceiroUseCase
│   │   └── Services/                      # MotorRegraContexto + Regras
│   │
│   ├── sentinela-finance.infra/           # Adapters (EF Core, MQTT, Firebase, OFX)
│   │   ├── Persistence/                   # DbContext, Repository, Migrations
│   │   ├── Messaging/                     # MqttAlertaPublisher
│   │   ├── Notifications/                 # FirebasePushService
│   │   └── Importers/                     # OFXImporter
│   │
│   ├── sentinela-finance.worker/          # Windows Service (.NET 8)
│   │   ├── Workers/                       # MonitorFinanceiroWorker + OutboxPublisherWorker
│   │   └── appsettings.json
│   │
│   ├── sentinela-finance.painel/          # WPF (.NET 10) — painel de alertas
│   ├── sentinela-finance.setup/           # Instalador WPF
│   ├── sentinela-finance.domain.tests/    # Testes unitários — domínio
│   └── sentinela-finance.application.tests/ # Testes unitários — application
│
├── infra/
│   ├── sql/seed.sql                       # Dados de exemplo
│   └── mosquitto/mosquitto.conf           # Configuração do broker MQTT
│
├── docs/
│   └── images/                            # Diagramas e capturas de tela
│
├── docker-compose.yml                     # PostgreSQL + Mosquitto
└── sentinela-finance.slnx                 # Solution .NET
```

---

## 12. Tecnologias

| Tecnologia | Versão | Papel |
|---|---|---|
| .NET Worker Service | 8.0 | Runtime do serviço de monitoramento em background |
| .NET WPF | 10.0 | Runtime do Painel e Instalador |
| C# | 12 | Linguagem principal (`nullable enable`, file-scoped namespaces) |
| Entity Framework Core | 8.0.10 | ORM para PostgreSQL |
| Npgsql EF Core | 8.0.10 | Driver PostgreSQL |
| PostgreSQL | 16-alpine | Banco de dados relacional |
| MQTTnet | 4.3.7.1207 | Cliente MQTT |
| Eclipse Mosquitto | 2 | Message broker MQTT |
| Firebase Admin SDK | 2.5.0 | Push notifications |
| xUnit + FluentAssertions | — | Testes unitários |
| Moq | — | Mocking nos testes |
| Docker Compose | — | Orquestração local |

---

## 13. Débitos e Próximos Passos

### Riscos conhecidos

| Risco | Mitigação recomendada |
|---|---|
| MQTT sem autenticação (`allow_anonymous true`) | Ativar user/senha + TLS no Mosquitto |
| Credenciais em `appsettings.json` em texto claro | Windows DPAPI ou Azure Key Vault |
| Firebase `serviceAccountKey.json` fora do repo | Documentar processo de backup das credenciais |
| Validação de CNPJ só por comprimento (14 dígitos) | Implementar validação módulo 11 |

### Débitos técnicos

| Item | Impacto | Esforço |
|---|---|---|
| `FirebasePushService` implementado mas não conectado ao use case | Médio | Baixo |
| Ausência de testes de integração (Testcontainers) | Alto | Médio |
| `OFXImporter` sem testes unitários | Médio | Baixo |
| Worker sem healthcheck endpoint HTTP | Médio | Baixo |

### Próximos passos (ordem de prioridade)

1. Autenticação TLS no broker MQTT
2. Criptografia de credenciais com Windows DPAPI
3. Conectar `FirebasePushService` ao `MonitorFinanceiroUseCase`
4. Testes de integração com Testcontainers (banco real)
5. Validação completa de CNPJ com dígitos verificadores
6. Healthcheck endpoint HTTP no Worker Service

---

*Documento gerado em Maio de 2026 — Eduardo Costa Valente · IFG Câmpus Inhumas.*
