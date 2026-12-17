# DevFlow

Quadro kanban simples para acompanhar tarefas de desenvolvimento.
App desktop em **.NET MAUI Blazor Hybrid**, com **SQLite local**, um único usuário e funcionamento **100% offline**.

---

## Sumário

1. [Requisitos](#1-requisitos)
2. [Rodar em debug](#2-rodar-em-debug)
3. [Testes](#3-testes)
4. [Publicar e criar o atalho](#4-publicar-e-criar-o-atalho-na-área-de-trabalho)
5. [Atualizar o app depois](#5-atualizar-o-app-depois)
6. [Onde fica o banco](#6-onde-fica-o-banco)
7. [Backup](#7-backup)
8. [Como o projeto está organizado](#8-como-o-projeto-está-organizado)
9. [Regras do quadro](#9-regras-do-quadro)
10. [Migrations (mudar o banco)](#10-migrations-mudar-o-banco)
11. [Roteiro: nuvem e multiusuário](#11-roteiro-nuvem-e-multiusuário)

---

## 1. Requisitos

- Windows 10 (1809+) ou Windows 11.
- **.NET 10 SDK** (LTS). Confira com:

  ```bash
  dotnet --list-sdks
  ```

- Workload do MAUI para Windows:

  ```bash
  dotnet workload install maui-windows
  ```

  Com o Visual Studio 2026, marque a carga de trabalho **“Desenvolvimento para .NET Multi-platform App UI”**.

> **Erro `NU1301` / `401 (Unauthorized)` citando um feed da empresa (ex.: `*.pkgs.visualstudio.com`)?**
> A máquina tem um feed NuGet privado configurado. O repositório já traz um `nuget.config` que usa
> só o nuget.org, então o build e o `publish-windows.ps1` funcionam sem login. Para instalar o workload,
> abra o PowerShell **como administrador**, entre na pasta do projeto e indique o nuget.org:
>
> ```powershell
> cd C:\Projetos\DevFlow
> dotnet workload install maui-windows --source https://api.nuget.org/v3/index.json
> ```

> **Usar outra versão do .NET (ex.: .NET 11):** troque `net10.0` em `Directory.Build.props`
> e as versões dos pacotes em `Directory.Packages.props` (EF Core, Extensions, MAUI e CommunityToolkit.Maui
> precisam ser da mesma geração do .NET). Nada mais precisa mudar.

## 2. Rodar em debug

**Visual Studio:** abra `DevFlow.sln`, defina **DevFlow.App** como projeto de inicialização,
escolha **Windows Machine** e aperte **F5**.

**Linha de comando:**

```bash
dotnet build src/DevFlow.App/DevFlow.App.csproj -t:Run -f net10.0-windows10.0.19041.0
```

Na primeira abertura o app cria o banco, aplica as migrations e grava os dados iniciais
(usuário local Admin e a lista de módulos).

## 3. Testes

```bash
dotnet test DevFlow.Core.slnf
```

`DevFlow.Core.slnf` é a solução **sem** o app MAUI. Ela compila e testa em qualquer máquina,
inclusive sem o workload MAUI (Linux, CI etc.). No Windows, `dotnet test` também funciona com a solução inteira.

Os testes (xUnit) cobrem:

| Área | Arquivo |
|---|---|
| Mover para Finalizados e voltar (FinishedAt e histórico interno) | `tests/DevFlow.Tests/Domain/CardRegrasTests.cs` |
| Dias na etapa, tempo por etapa, tempo total (com relógio falso) | `tests/DevFlow.Tests/Domain/TempoCalculatorTests.cs` |
| Intervalos de dia, semana (segunda a domingo) e mês | `tests/DevFlow.Tests/Domain/PeriodoTests.cs` |
| Texto do relatório mensal (comparado linha a linha) | `tests/DevFlow.Tests/Application/RelatorioBuilderTests.cs` |
| Números das análises (finalizados, em andamento, por tipo, últimos 6 meses) | `tests/DevFlow.Tests/Application/AnaliseCalculatorTests.cs` |
| Busca e lista de meses | `tests/DevFlow.Tests/Application/BuscaEMesesTests.cs` |
| Serviços + EF Core + SQLite (origem, card atual/pausado, filtro de finalizados por mês, soft delete, filtro por dono…) | `tests/DevFlow.Tests/Infrastructure/CardServiceTests.cs` |
| Backup exportar/importar (inclusive backups da versão 1) e serviços com banco | `tests/DevFlow.Tests/Infrastructure/BackupEServicosTests.cs` |
| Banco da versão 1 atualizado sem perder dados (módulos → projetos, chamado → origem) | `tests/DevFlow.Tests/Infrastructure/MigracaoTests.cs` |

## 4. Publicar e criar o atalho na Área de Trabalho

No PowerShell, na pasta do projeto:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1
```

O script:

1. fecha o DevFlow, se estiver aberto;
2. faz uma **cópia de segurança do `devflow.db`** em `%LOCALAPPDATA%\DevFlow\backups-banco` (guarda as 20 mais recentes);
3. publica em Release, *self-contained* e sem MSIX (`WindowsPackageType=None`), numa pasta temporária;
4. só se a publicação der certo, copia o app para **`%LOCALAPPDATA%\DevFlow\app`** (nunca mexe em arquivos `.db`);
5. cria o atalho **DevFlow** na Área de Trabalho e no Menu Iniciar, com o ícone do app.

Opções: `-Runtime win-arm64` (computadores ARM), `-Destino <pasta>`, `-SemAtalho`.

O app publicado não precisa de internet nem de .NET instalado: tudo vai junto na pasta.

## 5. Atualizar o app depois

1. Atualize o código (por exemplo, `git pull`).
2. Rode o mesmo script:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1
   ```

Seus dados ficam onde estão: o banco mora numa pasta separada do app (veja abaixo), o script
faz uma cópia dele antes de qualquer coisa e as migrations novas são aplicadas sozinhas na próxima abertura.

> **Da primeira versão para esta:** a migration `ProjetosOrigemAtual` renomeia Módulos para **Projetos**
> (mesmos ids, nada se perde), converte os cards com chamado para **Origem = Chamado** e acrescenta os
> projetos **Agendador Service** e **Novo Agendador**. Backups `.json` da versão antiga continuam podendo ser importados.

## 6. Onde fica o banco

O arquivo `devflow.db` fica em `FileSystem.AppDataDirectory`. No Windows (app sem MSIX), isso é:

```
%LOCALAPPDATA%\DevFlow\com.devflow.app\Data\devflow.db
```

O caminho exato aparece no app, na tela **Sobre/Backup**, com o botão **Abrir pasta dos dados**.
O nome da pasta vem de `Platforms/Windows/Package.appxmanifest` (`PublisherDisplayName` e `Identity Name`);
não mude esses valores, ou o app passa a procurar o banco em outro lugar.

| Pasta | O que tem |
|---|---|
| `%LOCALAPPDATA%\DevFlow\app` | o programa (trocado a cada atualização) |
| `%LOCALAPPDATA%\DevFlow\com.devflow.app\Data` | o banco `devflow.db` e a pasta `backups` |
| `%LOCALAPPDATA%\DevFlow\backups-banco` | cópias do `.db` feitas pelo script de publicação |

## 7. Backup

Na tela **Sobre/Backup**:

- **Exportar backup (.json)**: salva um arquivo com todas as tabelas (cards, projetos, PRs, histórico,
  empresas, usuários, inclusive os registros excluídos). Guarde onde quiser (OneDrive, pendrive…).
- **Importar backup (.json)**: pede confirmação e **substitui** todos os dados atuais pelos do arquivo.
  Antes de importar, o app grava sozinho uma cópia dos dados atuais em `Data\backups\antes-de-importar-*.json`.
- **Abrir pasta dos dados**: abre o Explorer na pasta do banco.

Outra opção é copiar o próprio `devflow.db` com o app fechado.

O formato do backup não depende do banco: o mesmo `.json` serve para levar os dados para o PostgreSQL ou o SQL Server no futuro.

## 8. Como o projeto está organizado

```
DevFlow.sln                     (DevFlow.Core.slnf = tudo menos o app)
├─ src/DevFlow.Domain           entidades, enums e regras puras (etapas, histórico, dias, períodos)
├─ src/DevFlow.Application      serviços (casos de uso), DTOs, interfaces, busca, análises e relatório
├─ src/DevFlow.Infrastructure   DbContext, EF Core + SQLite, migrations, repositórios, seed, backup JSON
├─ src/DevFlow.App              MAUI Blazor Hybrid: telas Razor, CSS, fonte Inter, ícone
└─ tests/DevFlow.Tests          xUnit
```

- A UI só conversa com **interfaces de serviço** (`ICardService`, `IAnaliseService`, `IRelatorioService`,
  `ICatalogoService`, `IBackupService`). Ela nunca vê o `DbContext`.
- Tudo que depende do sistema (abrir link, área de transferência, salvar/abrir arquivo) passa por
  `IPlataformaService` (`src/DevFlow.App/Services`), implementado com `Launcher`, `Clipboard`,
  `FileSaver` (CommunityToolkit.Maui) e `FilePicker`.
- Datas: o banco guarda **UTC**; telas e filtros usam o **fuso local** (`IClock.Fuso`).
- Nada vem da internet: a fonte Inter (`wwwroot/fonts`, licença OFL), os ícones (SVG desenhados em
  `Icone.razor`) e o CSS estão dentro do app.
- Versões de pacotes ficam todas em `Directory.Packages.props`.

### Telas

| Tela | O que faz |
|---|---|
| **Quadro** | 4 colunas com contador e uma **bolinha colorida por etapa** (cinza, azul, roxo, verde) no título da coluna e em cada card. O card mostra tudo: tipo, título, descrição, observação, origem, todos os projetos, PRs (com o título, quando houver; clicar abre no navegador) e os dias na etapa. Em Desenvolvimento, o chip **Atual / Pausado** troca a situação com um clique. Arrastar e soltar ou setas ◀ ▶; busca (título, descrição, observação, chamado, solicitante, empresa, projeto ou PR); Finalizados com escolha de mês; **+ Novo card**. Teclado: Tab até o card, **Enter** abre, **Esc** fecha. |
| **Card** | Título, etapa e tipo; **Atual / Pausado** (quando está em Desenvolvimento); descrição e observação; **Origem**: Nenhuma, **Email** (empresa + email do solicitante), **Teams** (nome do solicitante) ou **Chamado** (número + empresa). A empresa tem busca, e digitar um nome novo cria a empresa. **Projetos** com checkboxes e chips; PRs com título opcional (links `https://` abrem no navegador); tempo em cada etapa; Salvar (**Ctrl+Enter**), Cancelar, Excluir com confirmação. |
| **Análises** | Mês escolhido num dropdown. Números grandes: **finalizados no mês** (novos x correções) e **em andamento agora** (espera, desenvolvimento, homologação). Um gráfico de **novos desenvolvimentos** e outro de **correções** por situação, e as colunas dos **últimos 6 meses** (com tabela). |
| **Relatório** | Escolha o mês e clique em **Gerar relatório**. Mostra quantos foram finalizados no mês e quantos estão em desenvolvimento, em homologação e em espera, e abaixo os nomes dos cards de cada situação (o atual leva “(atual)”). **Copiar** e **Salvar .txt** (`devflow-relatorio-{aaaa-mm}.txt`). |
| **Sobre/Backup** | Caminho do banco, abrir pasta, exportar e importar backup. |

## 9. Regras do quadro

- Etapas, nesta ordem: **Em Espera → Em Desenvolvimento → Em Homologação → Finalizados**.
- Toda mudança de etapa grava uma linha no histórico (a criação grava a etapa inicial). O histórico não aparece na tela, mas é dele que saem os dias na etapa e o tempo por etapa.
- **Atual / Pausado**: só em Em Desenvolvimento, e **só um card é o atual** por vez (marcar um pausa os outros). Quem chega em Desenvolvimento vira o atual se não houver outro; senão chega pausado. Ao sair de Desenvolvimento, deixa de ser o atual.
- Ao entrar em Finalizados, `FinishedAt = agora`; ao sair, `FinishedAt = null`.
- **Dias na etapa**: dias de calendário (no fuso local) desde a última entrada no histórico: “chegou hoje”, “1 dia aqui”, “N dias aqui”.
- **Destaque laranja**: 7 dias ou mais na mesma etapa (exceto Finalizados).
- **Tempo por etapa**: soma dos intervalos do histórico em cada etapa.
- **Tempo total**: de `CreatedAt` até `FinishedAt` (ou até agora).
- Nas análises e no relatório, os **finalizados** são os do mês escolhido; **em espera, em desenvolvimento e em homologação** mostram como está agora.
- **Excluir** é *soft delete*: o card some das telas, mas continua no banco com `IsDeleted = 1`.

## 10. Migrations (mudar o banco)

As migrations ficam em `src/DevFlow.Infrastructure/Persistence/Migrations` e são aplicadas sozinhas ao abrir o app.
Para criar uma nova depois de mudar uma entidade:

```bash
dotnet tool restore
```

```bash
dotnet ef migrations add NomeDaMudanca -p src/DevFlow.Infrastructure -s src/DevFlow.Infrastructure -o Persistence/Migrations
```

## 11. Roteiro: nuvem e multiusuário

### O que já está pronto

| Preparação | Onde |
|---|---|
| Ids `Guid` gerados no cliente (`ValueGeneratedNever`) | `EntityBase`, `DevFlowDbContext` |
| `CreatedAt`, `UpdatedAt` (UTC), `CreatedByUserId`, `UpdatedByUserId` preenchidos sozinhos | `DevFlowDbContext.AplicarAuditoria` |
| `IsDeleted` (soft delete) com filtro global | `HasQueryFilter` em todas as entidades |
| `RowVersion` (token de concorrência, troca a cada gravação) | `EntityBase`, `IsConcurrencyToken()` |
| `Card.OwnerUserId` + filtro por usuário atual | filtro global de `Card` usa `ICurrentUserService` |
| Entidade `User` (`Name`, `Email`, `Role = Admin \| Member`, `IsActive`) e seed do Admin local | `User`, `SeedData` |
| `ICurrentUserService` fixo no usuário local | `LocalCurrentUserService` |
| Provedor por configuração (`Database:Provider`) | `appsettings.json`, `DependencyInjection.ConfigurarProvedor` |
| UI separada dos dados por interfaces | `DevFlow.Application/Services`, `Abstractions` |
| Projetos e empresas como tabelas (prontas para um admin gerenciar) | `Projeto`, `Empresa` |
| `IClock` para testes de datas | `DevFlow.Application/Abstractions/IClock.cs` |

### O que falta, por etapa

**1. Banco em nuvem (PostgreSQL ou SQL Server)**
- Adicionar o pacote do provedor (`Npgsql.EntityFrameworkCore.PostgreSQL` ou `Microsoft.EntityFrameworkCore.SqlServer`).
- Preencher o `case` comentado em `ConfigurarProvedor` (`src/DevFlow.Infrastructure/DependencyInjection.cs`).
- Gerar migrations próprias do provedor (um projeto de migrations por provedor, com `MigrationsAssembly`).
- Levar os dados atuais: exportar o backup `.json` aqui e importar lá (o formato não depende do banco).
- Opcional: no SQL Server, trocar o `RowVersion` por `rowversion` nativo; no PostgreSQL, por `xmin`.

**2. API**
- Criar `DevFlow.Api` (ASP.NET Core) reaproveitando `Application` + `Infrastructure` (os serviços já existem).
- No app, criar implementações HTTP de `ICardRepository` e `ICatalogoRepository` (ou dos serviços)
  e trocar o registro no `MauiProgram`. As telas não mudam.
- Tratar conflitos de edição: a API devolve 409 quando o `RowVersion` não bate (`DbUpdateConcurrencyException`).

**3. Login e vários usuários**
- Escolher o provedor de identidade (Microsoft Entra ID, Auth0, ASP.NET Identity…).
- Criar a tela de login e trocar `LocalCurrentUserService` por uma implementação que lê o usuário do token.
- O filtro por `OwnerUserId` e a auditoria já passam a funcionar por usuário, sem mudar os repositórios.
- Decidir se cards podem ser compartilhados (hoje cada card tem um único dono) e se empresas são globais ou por usuário.

**4. Conta admin**
- Telas de cadastro de usuários, módulos e empresas, visíveis só quando `ICurrentUserService.IsAdmin`.
- A API precisa validar o papel no servidor (nunca confiar só na tela).

**5. Funcionar offline e sincronizar (se for desejado)**
- Manter o SQLite local como cache e criar um endpoint “mudanças desde X” usando `UpdatedAt`.
- Enviar exclusões como `IsDeleted = true` (já é assim) e resolver conflitos pelo `RowVersion`.
