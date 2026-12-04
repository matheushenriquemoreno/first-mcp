# AGENTS.md

Guia operacional para agentes de IA que trabalham neste repositório. O `README.md` é para humanos (instalação, uso, exemplos); este arquivo é sobre **como mexer no código sem quebrar o servidor**.

## O que é o projeto

Servidor **MCP (Model Context Protocol)** de estudo, em **.NET 10**, que simula o estoque de uma loja de móveis. Expõe 3 tools (`listar_moveis`, `adicionar_movel`, `atualizar_movel`), 1 resource (`estoque://moveis`) e 3 prompts. Persiste em **MongoDB 8 em Docker** ou em **memória** quando nenhuma connection string é configurada. Fala **stdio** (padrão) e **HTTP** (`--http`) a partir do mesmo executável, e tem `Dockerfile` para hospedagem.

## Mapa do repositório

```text
Directory.Build.props            net10.0, nullable, implicit usings, LangVersion latest
EstoqueMoveis.slnx
docker-compose.yml               mongo:8.0 + mongo-express + serviço mcp (perfil "app")
Dockerfile / .dockerignore       imagem de produção (HTTP, usuário non-root)
.env / .env.example              credenciais locais (.env NÃO é versionado)
opencode.json                    registro do servidor remoto no OpenCode
.vscode/mcp.json                 registro do servidor remoto no VS Code
scripts/inspector-local.ps1      workaround de DNS IPv6 para o Inspector
scripts/node-dns-ipv6.cjs        shim de resolução DNS carregado via NODE_OPTIONS
README.md

src/EstoqueMoveis.Domain/        entidades, invariantes e contratos — ZERO dependência de MongoDB
  Entidades/Movel.cs
  Excecoes/ExcecaoDominio.cs
  Enums/CategoriaMovel.cs, MaterialMovel.cs
  Contratos/IMovelRepositorio.cs

src/EstoqueMoveis.Application/  casos de uso, contratos e regras de negócio
  Features/CadastroMovel/        preparação e cadastro
  Features/AtualizacaoMovel/     atualização parcial
  Features/ConsultaMoveis/       consulta de leitura
  Servicos/MovelService.cs       fachada de compatibilidade das features

src/EstoqueMoveis.Application/Contratos/
                                NovoMovelRequest, AtualizarMovelRequest, ResultadoMovel

src/EstoqueMoveis.Infrastructure/ persistência, configuração e composição
  Servicos/InicializadorEstoque.cs carga inicial de 10 móveis (só quando a coleção está vazia)
  Semente/CatalogoInicial.cs     dados do catálogo inicial
  Persistencia/MovelRepositorioMongo.cs
  Persistencia/MovelRepositorioMemoria.cs   fallback efêmero (sem Mongo)
  Persistencia/MapeamentosMongo.cs   mapeamento BSON (idempotente)
  Configuracao/PoliticaArmazenamento.cs     escolhe Mongo x memória
  InjecaoDependencia/ExtensoesInjecaoDependencia.cs   AddEstoqueMoveis()

src/EstoqueMoveis.McpServer/     camada MCP (fina, sem regra de negócio)
  Ferramentas/FerramentasConsulta.cs  tool listar_moveis (fallback de Resource)
  Ferramentas/FerramentasMoveis.cs   tools + fluxo de confirmação
  MapeadorRespostasMcp.cs         DTOs MCP; entidades não atravessam a borda
  TradutorExcecoesMcp.cs          tradução centralizada para McpException
  Recursos/RecursosEstoque.cs        resource estoque://moveis
  Prompts/PromptsEstoque.cs          3 prompts
  RegistroMcp.cs                     AddEstoqueMcp() (assembly scanning)
  NormalizadorEsquemasMcp.cs         normaliza nullable para anyOf nos schemas das tools
  ExecucaoServidorMcp.cs             stdio / http
  Program.cs                         despacho por flags
  appsettings.json
```

## Comandos

```powershell
# build (deve sair 0 erros / 0 warnings)
dotnet build EstoqueMoveis.slnx

# banco
docker compose up -d
docker compose ps
docker compose logs mongo

# servidor HTTP (use --no-build se o .exe estiver travado)
dotnet run --project src/EstoqueMoveis.McpServer -- --http

# health check HTTP sem cliente MCP
curl.exe http://localhost:6278/health

# imagem de produção (ver "Publicação no Docker Hub")
docker build --platform linux/amd64 -t matheushenrique35/estoque-moveis-mcp:0.1.5 -t matheushenrique35/estoque-moveis-mcp:latest .
docker run --rm -p 8080:8080 matheushenrique35/estoque-moveis-mcp:0.1.5
docker push matheushenrique35/estoque-moveis-mcp:0.1.5
docker push matheushenrique35/estoque-moveis-mcp:latest

# stack completa com o container do servidor (perfil "app")
docker compose --profile app up -d --build

# teste rápido do protocolo no HTTP
npx @modelcontextprotocol/inspector --cli http://localhost:6278 --transport http --method tools/list

# teste rápido via stdio
npx @modelcontextprotocol/inspector --cli dotnet run --project src/EstoqueMoveis.McpServer --no-build --method tools/list

# OpenCode
opencode mcp list
```

Nunca rode o modo stdio esperando saída no terminal: ele fica aguardando um cliente e parece "travado". Para validar o armazenamento sem um cliente MCP, use o modo HTTP e `GET /health`; valide as tools com o MCP Inspector.

## Publicação no Docker Hub

**Regra obrigatória:** toda mudança que altere o comportamento do servidor publicado (código, configuração padrão, tools, resource, prompts, transporte ou dependências) deve gerar uma **nova tag de imagem** e ser publicada no Docker Hub antes de a tarefa ser considerada concluída.

- Repositório: `docker.io/matheushenrique35/estoque-moveis-mcp`
- Última versão publicada: `0.1.5` (digest `sha256:240c7c970e47d1c4079f1a65738bb29af461a4093b1c93371ce92f3792dcbfe8`, linux/amd64)
- **Nunca sobrescreva tags de versão existentes.** Incremente o patch (`0.1.5`, `0.1.6`…) e publique também `latest` apontando para a mesma imagem validada.
- Build sempre para `linux/amd64`, a plataforma usada na hospedagem.
- Antes do push, valide a imagem localmente: `GET /health`, `tools/list` (3 tools) e `tools/call` de `listar_moveis`.
- Depois do push, confirme o digest com `docker buildx imagetools inspect` e atualize as referências de tag no `README.md` (seção 11) e no deploy.

```powershell
$tag = "0.1.6" # próximo patch
$imagem = "matheushenrique35/estoque-moveis-mcp"

docker login
docker build --platform linux/amd64 -t "${imagem}:${tag}" -t "${imagem}:latest" .

# validação obrigatória antes de publicar
docker run -d --rm --name estoque-moveis-mcp-validacao -p 8080:8080 "${imagem}:${tag}"
curl.exe http://localhost:8080/health
# tools/list e tools/call de listar_moveis via POST JSON-RPC em http://localhost:8080/
docker stop estoque-moveis-mcp-validacao

docker push "${imagem}:${tag}"
docker push "${imagem}:latest"
docker buildx imagetools inspect "${imagem}:${tag}"
```

> A imagem sobe por padrão em modo HTTP e, sem `Estoque__Mongo__ConnectionString`, usa o repositório em memória. Ela não contém segredos nem o `.env`.

## Regras de camada

- **Domain não referencia MongoDB.** Não adicione `[BsonElement]`, `ObjectId` ou pacotes do driver em `src/EstoqueMoveis.Domain`.
- **Mapeamento BSON fica em `Infrastructure/Persistencia/MapeamentosMongo.cs`.** Ao criar campo novo na entidade, `AutoMap()` já resolve; só mexa no mapa se precisar de nome/serializer especial. Mantenha `Registrar()` idempotente.
- **Regra de negócio fica em `MovelService`**, não nas tools. A tool valida formato MCP e traduz exceções.
- **A camada MCP não acessa o repositório**; só `IMovelService`.

## Convenções

- Português (Brasil) em nomes de tipos, membros, arquivos, comentários e mensagens.
- File-scoped namespaces, `sealed` por padrão, primary constructors quando natural.
- `async`/`Task` + `CancellationToken` de ponta a ponta.
- `decimal` para dinheiro; datas em **UTC** (`DateTime.UtcNow`).
- SKU sempre maiúsculo (`^[A-Z0-9-]{3,24}$`), gerado como `MOV-{ano}-{sequencial:D4}` quando não informado.
- Erros de negócio: `RegraNegocioException` em Application → `McpException` na borda MCP (a mensagem é propagada ao modelo).
- Arquivos em **UTF-8** (sem BOM). Já houve corrupção de acentuação ao salvar `.gitignore`.

## Contrato MCP — não quebrar

Clientes dependem destes nomes. Mudá-los é breaking change:

| Tipo | Nome |
| --- | --- |
| Tool | `listar_moveis` |
| Tool | `adicionar_movel` |
| Tool | `atualizar_movel` |
| Resource | `estoque://moveis` |
| Prompt | `guia_uso_estoque` |
| Prompt | `cadastrar_movel_guiado` |
| Prompt | `analisar_estoque` |

Enums (`CategoriaMovel`, `MaterialMovel`) serializam como **string** automaticamente no schema e no JSON.

`listar_moveis` é uma tool de leitura que espelha o resource `estoque://moveis`. Ela existe porque conectores como o ChatGPT expõem apenas Tools e não têm `resources/list`/`resources/read`. Se o formato do catálogo mudar, mantenha os dois caminhos coerentes.

### Schemas portáveis (nullable)

Parâmetros `string?`, `decimal?`, `int?`, `bool?` e enums anuláveis geram, por padrão, `type: ["string", "null"]` (ou equivalente). É JSON Schema válido, mas alguns clientes MCP e dialetos de function calling recusam união no campo `type`. `NormalizadorEsquemasMcp.Normalizar` roda em `PostConfigure<McpServerOptions>` e reescreve para:

```json
{ "anyOf": [ { "type": "string" }, { "type": "null" } ] }
```

A transformação é idempotente, preserva `description`, `default` e `enum` (o `null` sai do enum e vira o ramo `{ "type": "null" }`) e cobre entrada e saída. Não remova o `PostConfigure` nem volte a publicar `type` como array: o MCP Inspector acusa o schema como pouco portátil.

### Fluxo de confirmação do `adicionar_movel` (MRTR + fallback)

O cadastro **nunca** grava antes da confirmação do usuário. Sequência em `FerramentasMoveis.AdicionarMovel`:

1. `servico.ValidarNovoMovelAsync(...)` valida tudo e devolve o `NovoMovelRequest` normalizado (inclusive o SKU que será gerado).
2. Se `InputResponses["confirmacao_cadastro"]` existir, o código exige `Action == "accept"` e `content.confirmar == true`. Esse caminho atende tanto MRTR nativo (2026-07-28) quanto o bridge legado do SDK, que faz `elicitation/create` e repete a chamada.
3. Senão, se o argumento `confirmar == true`, considera confirmado. É o fallback não interativo para clientes sem MRTR e sem elicitation (ex.: ChatGPT).
4. Senão, se `PodeSolicitarConfirmacao(servidor)` → lança `InputRequiredException` com `InputRequests["confirmacao_cadastro"]` (elicitation com `BooleanSchema confirmar`) e `requestState = "aguardando_confirmacao_cadastro"`.
5. Senão, devolve `ResultadoMovel(false, ...)` com o resumo e a instrução para repetir com `confirmar=true`; nada é gravado.
6. Só depois de uma confirmação positiva chama `servico.AdicionarAsync(...)`. Sem confirmação → `ResultadoMovel(false, "Cadastro cancelado ou não confirmado; nenhum móvel foi criado.", null)`.

`PodeSolicitarConfirmacao` só retorna `true` quando `IsMrtrSupported` é verdadeiro **e**:

- a versão negociada é `2026-07-28` ou superior (MRTR nativo), ou
- o cliente declarou a capability `elicitation` (sessão stateful de versão anterior, resolvida pelo bridge do SDK).

Consequências ao mexer aqui:

- O `requestState` é só um marcador; os dados vêm dos argumentos reenviados. Se um dia precisar carregar estado, não confie nele sem validar.
- O fallback por argumento é obrigatório para clientes como o ChatGPT, que não falam MRTR nem elicitation. Não remova `confirmar` sem substituir por outro caminho não interativo.
- A descrição da tool é lida pelo modelo: mantenha em português, citando que há confirmação, que cancelamento não grava e que `confirmar=true` só deve ser usado após o usuário confirmar.
- **Não fixe `McpServerOptions.ProtocolVersion` em `2026-07-28`.** O padrão (`null`) prefere 2026-07-28 via `server/discover` e ainda aceita `initialize`; fixar a versão faz o servidor rejeitar o handshake usado por clientes antigos.
- No HTTP, o modo padrão é `StatefulForInitializeClients`: 2026-07-28 continua stateless com MRTR, enquanto clientes `initialize` ganham sessão e podem usar o bridge legado. `Mcp:HttpSessionMode` permite forçar `Stateless` ou `Stateful`; não volte a usar `Stateless` fixo sem entender que isso desliga elicitation/sampling/roots legados.

## Persistência

- `PoliticaArmazenamento.Resolver` decide o repositório: `Auto` (padrão) usa Mongo quando há connection string e memória quando não há; `Memoria` força memória; `Mongo` exige connection string e falha cedo se faltar.
- A connection string pode vir de `Estoque:Mongo:ConnectionString` (`Estoque__Mongo__ConnectionString`), `MONGO_CONNECTION_STRING` ou `MONGODB_URI`.
- `MovelRepositorioMemoria` é singleton, usa `ConcurrentDictionary` + cadeado e clona o `Movel` na entrada/saída para não vazar estado mutável. Os dados somem no restart (esperado).
- `Movel.Id` é `string` que representa um `ObjectId`; os dois repositórios geram o id com `ObjectId.GenerateNewId().ToString()` quando vazio.
- Enums são gravados como texto (`EnumRepresentationConvention`).
- **Mongo grava PascalCase** (`Nome`, `Sku`), o JSON do MCP sai **camelCase** (`nome`, `sku`) — não "uniformize" isso sem migrar os dados.
- O inicializador roda em `InicializarAsync` só quando o armazenamento está vazio; não apague/reinsira em todo start. No modo memória, roda a cada processo por definição.
- `TempoLimiteSelecaoSegundos` (5s) existe para falhar rápido quando o Mongo está fora. Não remova.
- Serviços são registrados como **singleton** de propósito: as tools são resolvidas a partir do provider raiz e um registro scoped quebraria a resolução. Só mantenha singleton se o serviço continuar sem estado.

## Transporte e host

- **stdio:** `stdout` é exclusivo do JSON-RPC. Qualquer `Console.WriteLine` corrompe o protocolo. Logue via `ILogger` (configurado para stderr) ou `Console.Error`.
- **HTTP:** `--http`, porta de `Mcp:HttpUrl` (fallback `http://localhost:6278`). Se a env `PORT` existir, escuta em `0.0.0.0:$PORT` (usado na hospedagem).
- **Sessões HTTP:** `Mcp:HttpSessionMode` aceita `Stateless`, `Stateful` ou `StatefulForInitializeClients` (padrão). O modo híbrido serve 2026-07-28 stateless (MRTR) e dá sessão aos clientes que usam `initialize`; é o que mantém o ChatGPT e clientes antigos funcionando. `Stateful` recusa 2026-07-28; `Stateless` desliga o bridge legado de elicitation.
- `GET /health` (fora do protocolo MCP) responde `{"status":"ok","armazenamento":"mongodb|memoria"}`.
- **CORS do modo HTTP** libera apenas origens loopback — é o que faz o MCP Inspector (UI web em `127.0.0.1:6274`) funcionar. Sem isso o navegador mostra "Failed to fetch". Não abra para `*`.
- `ContentRootPath = AppContext.BaseDirectory`: o `appsettings.json` precisa de `CopyToOutputDirectory` no `.csproj` (já configurado).
- Falha do inicializador/Mongo **não** derruba o servidor; ele sobe e as tools respondem com erro amigável.

## Configuração

| Chave | Padrão |
| --- | --- |
| `Estoque:Persistencia:Modo` | `Auto` |
| `Estoque:Mongo:ConnectionString` | *(vazio — usa memória)* |
| `Estoque:Mongo:Database` | `estoque_moveis` |
| `Estoque:Mongo:Collection` | `moveis` |
| `Estoque:Mongo:TempoLimiteSelecaoSegundos` | `5` |
| `Estoque:SementeAutomatica` | `true` |
| `Mcp:HttpUrl` | `http://localhost:6278` |
| `Mcp:HttpSessionMode` | `StatefulForInitializeClients` |

Override por variável de ambiente com `__`: `Estoque__Mongo__ConnectionString`. O modo HTTP também respeita `PORT`.

## Como verificar antes de concluir

1. `dotnet build EstoqueMoveis.slnx` → **0 erros, 0 warnings**.
2. `dotnet test EstoqueMoveis.slnx` → todos os testes aprovados.
3. Sem Mongo: `dotnet run ... -- --http`, `GET /health` → `{"status":"ok","armazenamento":"memoria"}`; `tools/call` de `listar_moveis` deve devolver os 10 móveis iniciais.
4. Com Mongo: `docker compose up -d`, `docker compose ps` → `mongo` **healthy**; `GET /health` deve informar `mongodb` e o Inspector deve listar as tools.
5. `--method tools/list` via Inspector CLI → 3 tools (`listar_moveis`, `adicionar_movel`, `atualizar_movel`); `prompts/list` → 3; `resources/list` e `resources/read` de `estoque://moveis` → JSON.
6. `tools/call` de `listar_moveis` devolve o mesmo JSON do resource.
7. Se mexeu no cadastro: teste os três caminhos — (a) 2026-07-28 com `MCP-Protocol-Version: 2026-07-28` devolve `input_required` e cria no retry; (b) cliente `initialize` 2025-11-25 com handler de elicitation cria pelo bridge; (c) cliente sem MRTR/elicitation recebe o resumo e só cria com `confirmar=true` — e remova os dados de teste no fim.
8. HTTP: `GET /health` → 200; `tools/list`, `resources/read` e `tools/call` retornam 200.
9. `opencode mcp list` → `✓ estoque-moveis connected`.
10. Docker: build + `docker run` com `-p 8080:8080` e `GET /health` → `{"status":"ok",...}`.

Limpeza de dados de teste (campos em PascalCase):

```powershell
docker exec estoque-moveis-mongo mongosh "mongodb://admin:admin123@localhost:27017/estoque_moveis?authSource=admin" --quiet --eval "db.moveis.deleteMany({Nome:'Nome do teste'}).deletedCount"
```

## Armadilhas conhecidas

- **`dotnet build` falha com MSB3021/MSB3027 em `EstoqueMoveis.McpServer.dll`** quando alguma conexão MCP está ativa (o `opencode.json` aponta para `bin/Debug/net10.0`, e o processo `dotnet ...EstoqueMoveis.McpServer.dll` mantém o arquivo aberto). Encerre a conexão (feche a sessão do OpenCode, desconecte o Inspector/VS Code) antes de reconstruir. Para só validar a compilação sem parar nada:
  `dotnet build EstoqueMoveis.slnx --artifacts-path "$env:TEMP\build-verify"`.
- **Porta 27017 ocupada:** existe um container antigo chamado `mongodb` (credenciais `teste/123456`) que **não pertence a este projeto**. Não altere nem remova; use `docker compose` (containers `estoque-moveis-*`).
- **Inspector "Failed to fetch":** é CORS no modo HTTP, não o protocolo. Verifique o preflight `OPTIONS` com `Origin: http://127.0.0.1:6274`.
- **Inspector `fetch failed` / `getaddrinfo ENOTFOUND`:** DNS local devolvendo só AAAA; o Node não resolve. Use `scripts\inspector-local.ps1` (carrega `scripts/node-dns-ipv6.cjs` via `NODE_OPTIONS`) ou corrija o DNS/hosts.
- **Os testes unitários ficam em `tests/EstoqueMoveis.Domain.Tests` e `tests/EstoqueMoveis.Application.Tests`.** Validações de integração MCP continuam sendo feitas com Inspector e Docker.
- **Dados somem no restart:** é o modo em memória (connection string ausente), não um bug. Configure `Estoque__Mongo__ConnectionString` para persistir.
- **Cliente sem MRTR (ex.: ChatGPT):** o cadastro não falha; a primeira chamada devolve o resumo e a instrução, e o modelo precisa repetir com `confirmar=true` após o usuário confirmar. Se o cliente antigo declarar `elicitation`, o bridge do SDK cuida da confirmação sem esse argumento.
- **Fixar a versão do protocolo:** definir `McpServerOptions.ProtocolVersion = "2026-07-28"` faz o servidor rejeitar `initialize` e quebra clientes antigos. Deixe `null` (padrão) para negociar 2026-07-28 quando possível e cair para versões anteriores quando necessário.
- **Container em produção sem auth:** o endpoint HTTP é aberto. Não use dados reais na hospedagem de teste.
- **Enums no schema:** se um valor novo for adicionado em `CategoriaMovel`/`MaterialMovel`, ele aparece automaticamente no enum do JSON Schema da tool — não precisa mexer em `[Description]` além do texto explicativo.

## Estilo de contribuição

- Mudança pequena e verificável por vez; sem refatorações amplas de carona.
- Comentários explicam **por quê**, não o óbvio (o código já está em português).
- Não versione `.env` nem credenciais; mantenha `.env.example` atualizado.
- Atualize o `README.md` quando o comportamento visível mudar (tools, flags, configuração).
- Mudou o servidor publicado? Publique uma nova tag no Docker Hub seguindo a seção **Publicação no Docker Hub** antes de concluir.
