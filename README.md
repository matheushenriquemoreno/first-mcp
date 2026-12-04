# Estoque Móveis — cliente MCP remoto

Este repositório foi criado visando de estudos sobre o **Model Context Protocol
(MCP)**. A ideia é aprender, de forma prática, como construir um servidor MCP
em .NET e acompanhar todo o caminho entre a primeira configuração local e uma
publicação em um ambiente acessível pela internet.

Durante o projeto, exploramos a criação de **tools, resources e prompts**, a
integração com clientes como OpenCode e VS Code, o uso de MongoDB ou memória
para persistência, os transportes stdio e HTTP, testes com o MCP Inspector,
empacotamento com Docker e publicação da imagem em produção.

O servidor atualmente publicado pode ser acessado em
<https://mcp.devmoreno.com.br>. A implementação local continua no repositório
para quem quiser estudar, executar os exemplos, modificar o código e repetir
o processo completo em seu próprio ambiente.
.

## Arquitetura

![Arquitetura do projeto](docs/arquitetura-estoque-moveis.png)

[Abrir o diagrama editável no Excalidraw](docs/arquitetura-estoque-moveis.excalidraw)

O **mongo-express** roda junto do MongoDB e fica em <http://localhost:8081>.

Sem a connection string do MongoDB, o `IMovelRepositorio` é resolvido para um repositório **em memória**: o servidor sobe sem banco, mas os dados são perdidos ao reiniciar. É o modo pensado para a primeira hospedagem de teste.

As dependências apontam sempre para dentro: `McpServer → Application → Domain`,
com `McpServer → Infrastructure → Application` para composição e persistência.
O `Domain` não conhece ninguém; a `Application` organiza os casos de uso em
features e mantém as regras de negócio; a `Infrastructure` mantém as
implementações de persistência e configuração; o `McpServer` adapta os
contratos MCP, sem expor entidades de domínio diretamente.

## Pré-requisitos

| Ferramenta | Para quê |
| --- | --- |
| [.NET SDK 10](https://dotnet.microsoft.com/download) | Compilar e executar o servidor (`dotnet --version` deve mostrar `10.x`) |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Subir o MongoDB e o mongo-express (opcional no modo em memória) |
| Node.js / `npx` (opcional) | Rodar o MCP Inspector |
| VS Code + GitHub Copilot (opcional) | Usar o servidor pelo chat em modo Agent |

## Estrutura de pastas

```
First-MCP/
├── docker-compose.yml            # MongoDB 8 + mongo-express
├── .env                          # Credenciais locais (não versionado)
├── .env.example                  # Modelo das variáveis de ambiente
├── .vscode/
│   └── mcp.json                  # Registro dos servidores MCP no VS Code
├── Directory.Build.props         # Configurações comuns (net10.0, nullable, etc.)
├── EstoqueMoveis.slnx            # Solução
├── opencode.json                 # Registro do servidor no OpenCode
├── AGENTS.md                     # Instruções para agentes de IA que mexem no código
├── src/
    ├── EstoqueMoveis.Domain/         # Aggregate Movel e invariantes
    ├── EstoqueMoveis.Application/    # Features, contratos e regras
    ├── EstoqueMoveis.Infrastructure/ # Persistência, configuração e DI
    └── EstoqueMoveis.McpServer/      # Tools, resource, prompts e host MCP
└── tests/
    ├── EstoqueMoveis.Domain.Tests/   # Testes das invariantes do domínio
    └── EstoqueMoveis.Application.Tests/ # Testes dos casos de uso
```

## 1. Subir o MongoDB

Na raiz do repositório:

```bash
docker compose up -d
```

Confira se os containers estão de pé (o `mongo` precisa aparecer como `healthy`):

```bash
docker compose ps
```

Abra o **mongo-express** em <http://localhost:8081> para navegar no banco `estoque_moveis` sem instalar nada. As credenciais padrão são `admin` / `admin123` (definidas no `.env`).

Para derrubar os containers sem apagar os dados:

```bash
docker compose down
```

> O `docker compose` lê o `.env` automaticamente. O servidor .NET **não** lê esse arquivo: ele usa o `appsettings.json` e variáveis de ambiente (veja [Configuração](#configuração)).

## 2. Rodar o servidor

### Modo stdio (padrão)

```bash
dotnet run --project src/EstoqueMoveis.McpServer
```

O processo sobe e fica **aguardando um cliente MCP** conversar com ele via stdin/stdout. Não é para digitar comandos nesse terminal: se você rodar direto, ele parece “travado”. Para encerrar, use `Ctrl+C`.

Esse é o modo usado pelo VS Code e pelo MCP Inspector.

### Modo HTTP

```bash
dotnet run --project src/EstoqueMoveis.McpServer -- --http
```

O servidor escuta em <http://localhost:6278>. Deixe o terminal aberto e conecte o cliente nessa URL. O endpoint MCP fica na raiz do endereço.

O transporte HTTP usa o modo híbrido `StatefulForInitializeClients`: clientes que negociam **2026-07-28** são atendidos sem sessão e confirmam o cadastro via **MRTR** (`input_required`); clientes antigos que usam o handshake `initialize` recebem uma sessão e podem usar elicitation clássica. Clientes que não têm nenhum dos dois (como o ChatGPT) recebem um resumo e só gravam quando o modelo repete a chamada com `confirmar=true` — veja [Confirmação do cadastro](#confirmação-do-cadastro).

Esse comportamento é controlado por `Mcp:HttpSessionMode` (`StatefulForInitializeClients` por padrão, `Stateless` ou `Stateful`).

### Armazenamento em memória (sem MongoDB)

Se nenhuma connection string for informada, o servidor usa um repositório em memória — não é preciso subir o Docker. Para validar o armazenamento pelo endpoint HTTP:

```bash
dotnet run --project src/EstoqueMoveis.McpServer -- --http
curl.exe http://localhost:6278/health
```

O endpoint responde `{"status":"ok","armazenamento":"memoria"}`. Use o MCP Inspector para chamar `listar_moveis` e conferir a carga inicial de 10 móveis. Como o banco é efêmero, **todos os cadastros e alterações são perdidos quando o processo reinicia**. Para usar o MongoDB, basta definir `Estoque__Mongo__ConnectionString` (ou `MONGO_CONNECTION_STRING` / `MONGODB_URI`).

## 3. Registrar no VS Code

O arquivo `.vscode/mcp.json` já está pronto e declara o servidor remoto:

- `estoque-moveis` — conecta em `https://mcp.devmoreno.com.br`.

Passos:

1. Abra a pasta do projeto no VS Code (é importante que a raiz seja `First-MCP`, pois os caminhos em `mcp.json` são relativos).
2. Abra o chat do Copilot e mude para o modo **Agent**.
3. Clique no ícone de ferramentas (**Configure Tools**) e habilite as ferramentas do servidor `estoque-moveis`.
4. Se o servidor não aparecer, recarregue a janela (`Developer: Reload Window`). O painel **Output → MCP** mostra os erros de conexão.

## 4. Registrar no Codex desktop

O Codex desktop usa a configuração MCP global do usuário. Registre o endpoint remoto:

```powershell
codex mcp add estoque-moveis --url https://mcp.devmoreno.com.br
```

Confira o registro com `codex mcp get estoque-moveis` e `codex mcp list`.

Para remover o registro: `codex mcp remove estoque-moveis`.

## 5. Registrar no OpenCode

O `opencode.json` na raiz do projeto já declara o servidor remoto:

```json
{
  "$schema": "https://opencode.ai/config.json",
  "mcp": {
    "servers": {
      "estoque-moveis": {
        "type": "remote",
        "url": "https://mcp.devmoreno.com.br",
        "oauth": false
      }
    }
  }
}
```

Verificar a conexão (a partir da raiz do projeto):

```bash
opencode mcp list
```

```text
✓ estoque-moveis  connected
```

Para adicionar em outro lugar, use:

```bash
opencode mcp add estoque-moveis --url https://mcp.devmoreno.com.br
```

Adicione `--global` para registrar em todos os projetos. No chat, as ferramentas aparecem como `tools.estoque_moveis.listar_moveis`, `tools.estoque_moveis.adicionar_movel` e `tools.estoque_moveis.atualizar_movel`, os prompts viram comandos `/estoque-moveis:guia_uso_estoque`, `/estoque-moveis:cadastrar_movel_guiado` e `/estoque-moveis:analisar_estoque`, e o resource é lido por `estoque://moveis`.

## 6. Testar com o MCP Inspector

Interface web:

```bash
npx @modelcontextprotocol/inspector
```

No Inspector, escolha transporte **Streamable HTTP** e informe:

```text
https://mcp.devmoreno.com.br
```

Clique em **Connect** e use as abas *Tools*, *Resources* e *Prompts*.

Versão CLI (sem interface), listando as ferramentas:

```bash
npx @modelcontextprotocol/inspector --cli https://mcp.devmoreno.com.br --transport http --method tools/list
```

## 7. O que o servidor expõe

### Tools

| Ferramenta | Parâmetros | O que faz |
| --- | --- | --- |
| `listar_moveis` | Nenhum. | Lista todos os móveis cadastrados (id, SKU, nome, categoria, material, cor, preço, quantidades e status). É a alternativa às interfaces de Resource para conectores que expõem apenas Tools. |
| `adicionar_movel` | Obrigatórios: `nome`, `categoria`, `material`, `cor`, `preco`, `quantidadeEstoque`. Opcionais: `estoqueMinimo`, `descricao`, `sku`, `confirmar`. | Valida os dados antes de exibir o resumo e pedir confirmação via MRTR/elicitation. Em clientes sem esse suporte, a primeira chamada devolve o resumo e não grava; repita com `confirmar=true` depois da confirmação do usuário. Sem confirmação positiva, nada é cadastrado e `movel` retorna `null`. |
| `atualizar_movel` | Obrigatório: `id`. Opcionais: `nome`, `categoria`, `material`, `cor`, `preco`, `quantidadeEstoque`, `estoqueMinimo`, `ativo`, `descricao`, `sku`. | Atualização parcial: altera apenas os campos enviados e devolve o registro atualizado. |

> A lista exata de parâmetros e os tipos são definidos pelo schema da ferramenta. Use `tools/list` no Inspector para conferir a versão em execução.
>
> Parâmetros anuláveis (`descricao`, `sku`, `preco` em `atualizar_movel` etc.) são publicados como `anyOf: [{ "type": "..." }, { "type": "null" }]` em vez de `type: ["...", "null"]`. O contrato é o mesmo, mas o formato é aceito por mais clientes MCP e dialetos de function calling.

### Resource

| URI | Conteúdo |
| --- | --- |
| `estoque://moveis` | JSON com todos os móveis cadastrados (somente leitura). |

O resource aparece em `resources/list` e pode ser lido com `resources/read`. Alguns conectores — como o conector do ChatGPT — expõem apenas a interface de Tools e não oferecem `resources/list`/`resources/read`. Para esses casos, use a tool `listar_moveis`, que devolve os mesmos registros em JSON.

### Prompts

| Prompt | Para que serve |
| --- | --- |
| `guia_uso_estoque` | Explica o que o servidor faz e como usar as ferramentas. |
| `cadastrar_movel_guiado` | Conduz o cadastro de um móvel passo a passo, coletando os dados que faltam. |
| `analisar_estoque` | Pede uma análise do estoque atual (quantidades, valores, itens em falta). |

## 8. Exemplos de prompts no chat

Com as tools habilitadas, fale em linguagem natural:

- **Cadastrar:** “Cadastre uma cadeira de escritório ergonômica, categoria Cadeira, material Tecido, cor Preta, por R$ 899,90, com 12 unidades em estoque.”
- **Atualizar preço:** “O sofá de 3 lugares agora custa R$ 2.499,00. Atualize no estoque.”
- **Atualizar quantidade:** “Chegaram 5 unidades da mesa de jantar. Deixe o estoque dela com 15 unidades.”
- **Consultar:** “Liste os móveis do estoque.” (usa `listar_moveis`)
- **Analisar:** “Analise meu estoque e sugira o que precisa de reposição.”

O agente escolhe a tool adequada; se faltar algum dado obrigatório, ele pergunta antes de chamar `adicionar_movel`. A própria tool solicita confirmação final e só grava após resposta positiva.

### Confirmação do cadastro

O `adicionar_movel` se adapta ao cliente:

| Cliente | Como confirma |
| --- | --- |
| 2026-07-28 (MRTR) | A tool devolve `input_required`; o cliente mostra a elicitation e repete a chamada com `inputResponses`. |
| Versão anterior com sessão e capability `elicitation` | O SDK converte a solicitação em `elicitation/create` legado e repete a chamada automaticamente. |
| Sem MRTR e sem elicitation (ex.: ChatGPT) | A primeira chamada devolve o resumo e a instrução; o modelo repete com `confirmar=true` somente depois que o usuário confirmar. |

Em todos os caminhos, cancelar ou não confirmar não cria registro.

## 9. Configuração

Chaves em `appsettings.json`:

| Chave | Padrão | Descrição |
| --- | --- | --- |
| `Estoque:Persistencia:Modo` | `Auto` | `Auto` usa MongoDB quando há connection string e memória quando não há. `Memoria` força o repositório efêmero; `Mongo` exige connection string. |
| `Estoque:Mongo:ConnectionString` | *(vazio)* | Conexão com o MongoDB. Vazia, o servidor usa o repositório em memória. Também aceita as variáveis de ambiente `MONGO_CONNECTION_STRING` e `MONGODB_URI`. |
| `Estoque:Mongo:Database` | `estoque_moveis` | Nome do banco. |
| `Estoque:Mongo:Collection` | `moveis` | Nome da coleção. |
| `Estoque:Mongo:TempoLimiteSelecaoSegundos` | `5` | Tempo máximo para o driver encontrar o servidor. Falha rápido quando o Mongo está fora, em vez de travar por 30 s. |
| `Estoque:SementeAutomatica` | `true` | Cria 10 móveis de exemplo quando o armazenamento está vazio. |
| `Mcp:HttpUrl` | `http://localhost:6278` | Endereço usado no modo `--http`. A variável `PORT` tem prioridade (escuta em `0.0.0.0`). |
| `Mcp:HttpSessionMode` | `StatefulForInitializeClients` | Modo de sessão do HTTP: `StatefulForInitializeClients` (híbrido: 2026-07-28 stateless + sessão para clientes `initialize`), `Stateless` ou `Stateful`. |

Qualquer chave pode ser sobrescrita por variável de ambiente, trocando `:` por `__`:

```powershell
$env:Estoque__Mongo__ConnectionString = "mongodb://admin:admin123@localhost:27017/?authSource=admin"
$env:Estoque__SementeAutomatica = "false"
dotnet run --project src/EstoqueMoveis.McpServer
```

```bash
# bash/zsh
export Estoque__Mongo__ConnectionString="mongodb://admin:admin123@localhost:27017/?authSource=admin"
dotnet run --project src/EstoqueMoveis.McpServer
```

Variáveis de ambiente têm prioridade sobre o `appsettings.json`. É assim que o `.vscode/mcp.json` injeta a connection string no servidor stdio.

Para forçar memória mesmo com uma connection string presente:

```powershell
$env:Estoque__Persistencia__Modo = "Memoria"
dotnet run --project src/EstoqueMoveis.McpServer -- --http
```

### Carga inicial automática

Quando `Estoque:SementeAutomatica` é `true` e o armazenamento está **vazio**, o inicializador insere 10 móveis de exemplo na inicialização. Se já houver qualquer registro, nada é inserido. No MongoDB, para recarregar a carga inicial, apague os documentos (pelo mongo-express ou via `mongosh`) e reinicie o servidor — ou recrie o volume com `docker compose down -v`. No modo em memória, o inicializador roda a cada início do processo.

## 10. Solução de problemas

**Porta 27017 já está em uso**

Outro MongoDB local (ou um container antigo) está ocupando a porta. Veja quem está usando:

```powershell
Get-NetTCPConnection -LocalPort 27017 -ErrorAction SilentlyContinue
```

Opções: pare o serviço local, ou mude `MONGO_PORT` no `.env` (por exemplo `27018`) e ajuste `MONGO_CONNECTION_STRING` para a nova porta. Depois rode `docker compose up -d` novamente.

**Falha de autenticação / credenciais inválidas**

Confira se `MONGO_USER`, `MONGO_PASSWORD` e `MONGO_CONNECTION_STRING` no `.env` usam os mesmos valores. O MongoDB só aplica as credenciais na **primeira** inicialização, quando o volume está vazio; se você mudou a senha depois, o usuário antigo continua valendo no volume.

**Volume antigo com dados errados**

Para apagar o banco e começar do zero (isso **apaga todos os dados**):

```bash
docker compose down -v
docker compose up -d
```

O próximo start do servidor recria a carga inicial.

**O servidor não aparece no VS Code**

- Rode `dotnet restore` e `dotnet build` na raiz.
- Confirme que a pasta aberta é a raiz do repositório (os caminhos do `mcp.json` são relativos).
- Abra **Output → MCP** para ver o erro real (projeto não encontrado, porta ocupada, exceção no Mongo).
- Se estiver usando o servidor HTTP, ele precisa estar rodando antes de conectar.

**O servidor não aparece no OpenCode**

- Rode `dotnet build` na raiz: o `opencode.json` aponta para a DLL em `bin/Debug/net10.0`.
- Confirme que o OpenCode foi aberto na pasta do projeto (o `opencode.json` é de projeto; use `--global` para todos).
- Rode `opencode mcp list` e veja se aparece `✓ estoque-moveis  connected`.
- Se aparecer `failed`, verifique o MongoDB (`docker compose ps`) e o log do servidor. No modo HTTP, confirme `GET /health` e `tools/list` pelo MCP Inspector.

**ChatGPT não conclui o cadastro (`adicionar_movel`)**

O ChatGPT ainda não fala MRTR (`input_required`) nem elicitation. Nesse caso a tool **não falha**: a primeira chamada devolve o resumo e a mensagem `Confirmação pendente...`. O modelo deve mostrar esse resumo ao usuário e, se ele confirmar, chamar `adicionar_movel` novamente com os mesmos dados e `confirmar=true`. Se o modelo não repetir a chamada, peça explicitamente: “confirme o cadastro com `confirmar=true`”.

Para clientes antigos que usam `initialize` e declaram `elicitation`, o modo híbrido do HTTP mantém a confirmação clássica. Não fixe a versão do protocolo no servidor: o padrão (`null`) atende 2026-07-28 e versões anteriores no mesmo endpoint.

**MCP Inspector: `Version negotiation probe failed: fetch failed`**

Esse erro acontece antes do protocolo MCP: o `fetch` do Node não consegue resolver o host do servidor. É comum quando o DNS da rede devolve **apenas AAAA** para o domínio e o `getaddrinfo` padrão do Node falha com `ENOTFOUND` (o `curl` pode funcionar por IPv6).

Confirme o problema:

```powershell
node -e "require('dns').lookup('mcp.devmoreno.com.br',{all:true},console.log)"
```

Se retornar `ENOTFOUND`, use o wrapper do repositório, que força a resolução IPv6:

```powershell
.\scripts\inspector-local.ps1
```

O wrapper sobe o Inspector normalmente em <http://127.0.0.1:6274>. Se essa porta já estiver em uso, encerre o Inspector antigo ou defina `CLIENT_PORT` (por exemplo `$env:CLIENT_PORT = "6290"`).

Solução definitiva: usar um DNS que responda registros A (por exemplo `1.1.1.1` e `8.8.8.8` no adaptador) ou adicionar o host ao arquivo `hosts` apontando para um IP IPv4 do Cloudflare (`104.21.69.188` ou `172.67.212.49`).

**Modo stdio “não responde”**

No modo stdio, **nada pode ser escrito em stdout** além das mensagens do protocolo. `Console.WriteLine` de debug quebra o JSON-RPC e o cliente desconecta. Use `Console.Error.WriteLine` ou o logger (que vai para stderr) para depuração.

**`docker compose ps` mostra o mongo como `starting` por muito tempo**

A primeira inicialização baixa a imagem e cria o volume. Aguarde o healthcheck (até ~20 s de `start_period`). Se continuar unhealthy, veja os logs:

```bash
docker compose logs mongo
```

**Os dados desaparecem quando o servidor reinicia**

Isso é esperado no modo em memória (nenhuma connection string configurada). Defina `Estoque__Mongo__ConnectionString` (ou `MONGO_CONNECTION_STRING` / `MONGODB_URI`) apontando para um MongoDB para persistir os dados.

## 11. Empacotar e publicar (Docker)

O `Dockerfile` cria uma imagem de produção (multi-stage, runtime ASP.NET 10, usuário não-root) que inicia o servidor em modo HTTP na porta definida por `PORT` (padrão `8080`).

### Build local

```bash
docker build --platform linux/amd64 \
  -t matheushenrique35/estoque-moveis-mcp:0.1.5 \
  -t matheushenrique35/estoque-moveis-mcp:latest .
```

### Rodar o container

Sem connection string, a imagem sobe com o repositório em memória:

```bash
docker run --rm -p 8080:8080 matheushenrique35/estoque-moveis-mcp:0.1.5
```

Com MongoDB (por exemplo, o container do `docker compose`):

```bash
docker run --rm -p 8080:8080 \
  -e Estoque__Mongo__ConnectionString="mongodb://admin:admin123@host.docker.internal:27017/?authSource=admin" \
  matheushenrique35/estoque-moveis-mcp:0.1.5
```

### Publicar no Docker Hub

```bash
docker login
docker push matheushenrique35/estoque-moveis-mcp:0.1.5
docker push matheushenrique35/estoque-moveis-mcp:latest
docker buildx imagetools inspect matheushenrique35/estoque-moveis-mcp:0.1.5
```

Imagem publicada: <https://hub.docker.com/r/matheushenrique35/estoque-moveis-mcp>.
A `0.1.5` e a `latest` apontam para o digest `sha256:240c7c970e47d1c4079f1a65738bb29af461a4093b1c93371ce92f3792dcbfe8` (linux/amd64).

### Health check e deploy

O modo HTTP expõe `GET /health`, que responde `200` com o armazenamento ativo:

```bash
curl http://localhost:8080/health
```

```json
{"status":"ok","armazenamento":"memoria"}
```

Em plataformas como Render, Railway, Fly.io ou Azure Container Apps, use a imagem publicada, exponha a porta do `PORT` injetado pela plataforma e configure o health check em `/health`. O endpoint MCP fica na raiz (`/`).

> **Atenção:** este servidor não tem autenticação. A hospedagem de teste é pública para quem tiver a URL — não cadastre dados reais. Como o modo em memória é efêmero, cada reinício recria a carga inicial.

