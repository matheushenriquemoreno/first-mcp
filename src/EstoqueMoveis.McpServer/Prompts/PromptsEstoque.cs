using System.ComponentModel;
using System.Text;
using EstoqueMoveis.Domain.Enums;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

namespace EstoqueMoveis.McpServer.Prompts;

/// <summary>Prompts que orientam o modelo a usar o servidor de estoque corretamente.</summary>
[McpServerPromptType]
public static class PromptsEstoque
{
    /// <summary>Onboarding: explica o servidor, o modelo de dados, as tools e as regras.</summary>
    [McpServerPrompt(Name = "guia_uso_estoque")]
    [Description("Apresenta o servidor MCP de estoque de móveis: modelo de dados, resource de leitura, tools de escrita, regras e exemplos de uso.")]
    public static ChatMessage GuiaUsoEstoque() => new(ChatRole.User, """
        Você está conectado ao servidor MCP **Estoque Móveis**, que gerencia o catálogo de uma loja de móveis
        persistido em MongoDB. Use as tools e o resource abaixo para consultar e alterar o estoque.

        ## Modelo de dados (Movel)

        | Campo | Tipo | Observações |
        | --- | --- | --- |
        | `id` | string | ObjectId gerado pelo MongoDB. Use para atualizar um móvel. |
        | `sku` | string | 3 a 24 caracteres, apenas maiúsculas, números e hífen. Se omitido no cadastro, o servidor gera (ex.: `MOV-2026-0001`). |
        | `nome` | string | 3 a 120 caracteres. |
        | `categoria` | enum | `Sofa`, `Mesa`, `Cadeira`, `Cama`, `Armario`, `Estante`, `Rack`, `Poltrona`, `Outro`. |
        | `material` | enum | `Madeira`, `Mdf`, `Metal`, `Vidro`, `Couro`, `Tecido`, `Misto`, `Outro`. |
        | `cor` | string | Até 40 caracteres. |
        | `preco` | decimal | Em reais (BRL), sempre maior que zero. |
        | `quantidadeEstoque` | int | Maior ou igual a zero. |
        | `estoqueMinimo` | int | Maior ou igual a zero. Padrão no cadastro: 2. |
        | `ativo` | bool | `true` no cadastro; pode ser alterado em `atualizar_movel`. |
        | `descricao` | string? | Opcional, até 500 caracteres. |
        | `dataCadastro` / `dataAtualizacao` | datetime | Preenchidas pelo servidor, não envie esses campos. |

        ## Resource de leitura

        - `estoque://moveis` — devolve todos os móveis em JSON, com id, SKU, categoria, material, cor, preço,
          quantidade, estoque mínimo e status.
        - **Leia este resource sempre antes de chamar `atualizar_movel`**, para descobrir o `id` correto.
          Nunca invente um id.
        - Use o resource também para responder perguntas de consulta, sem alterar dados.

        ## Tools de escrita

        ### `adicionar_movel`

        - Obrigatórios: `nome`, `categoria`, `material`, `cor`, `preco`, `quantidadeEstoque`.
        - Opcionais: `estoqueMinimo` (padrão 2), `descricao`, `sku`, `confirmar`.
        - A tool valida os dados e o SKU antes de pedir confirmação explícita com o resumo; só grava após confirmação positiva.
          Clientes 2026-07-28 usam MRTR (`input_required`); clientes antigos com `elicitation` usam o fluxo clássico.
        - Em clientes sem MRTR e sem elicitation (ex.: ChatGPT), a primeira chamada devolve o resumo e **não grava**.
          Mostre esse resumo ao usuário e, somente se ele confirmar, chame novamente com os mesmos dados e `confirmar: true`.
        - Retorna `ResultadoMovel` com `sucesso`, `mensagem` e o `movel` criado (com `id` e `sku`), ou `movel: null`
          quando o usuário cancela, não confirma ou a confirmação ainda está pendente.

        ### `atualizar_movel`

        - Obrigatório: `id`.
        - Opcionais: `nome`, `categoria`, `material`, `cor`, `preco`, `quantidadeEstoque`, `estoqueMinimo`,
          `ativo`, `descricao`, `sku`.
        - É uma atualização **parcial**: envie apenas os campos que devem mudar; os omitidos permanecem como estão.
        - Use `ativo: false` para tirar um item de linha, sem apagar o registro.

        ## Regras

        - Preços em reais (BRL), com ponto decimal na chamada da tool (ex.: `1899.90`). Apresente ao usuário
          no formato brasileiro (`R$ 1.899,90`).
        - Use exatamente os valores dos enums, sem acentos e com a grafia indicada (`Mdf`, não `MDF`; `Sofa`, não `Sofá`).
        - Não envie `sku` se o usuário não pediu: o servidor gera um automaticamente.
        - Se a tool retornar erro de regra de negócio, mostre a mensagem ao usuário e peça a correção; não repita
          a chamada com os mesmos dados.
        - Antes de atualizar quantidade ou preço, confirme o item com o usuário quando houver mais de um móvel parecido.
        - Nunca invente dados que o usuário não informou. Se faltar um campo obrigatório, pergunte.

        ## Exemplos de conversa

        **Exemplo 1 — consulta**

        Usuário: "Quais móveis estão abaixo do estoque mínimo?"

        Você: lê `estoque://moveis`, filtra os itens em que `quantidadeEstoque < estoqueMinimo`, apresenta uma
        tabela com nome, SKU, quantidade atual e mínimo, e sugere a reposição.

        **Exemplo 2 — atualização**

        Usuário: "O sofá cinza agora custa R$ 2.699,00."

        Você: lê `estoque://moveis`, localiza o sofá cinza e obtém o `id`, confirma com o usuário qual item será
        alterado e chama `atualizar_movel` com `id` e `preco: 2699.00`. Depois mostra o registro atualizado.
        """);

    /// <summary>Conduz o cadastro de um móvel coletando os campos que faltam.</summary>
    [McpServerPrompt(Name = "cadastrar_movel_guiado")]
    [Description("Conduz o cadastro de um móvel passo a passo, coletando um campo por vez e chamando adicionar_movel só quando o checklist estiver completo.")]
    public static ChatMessage CadastrarMovelGuiado(
        [Description("Nome do móvel, caso o usuário já tenha informado.")] string? nome = null,
        [Description("Categoria do móvel, caso o usuário já tenha informado.")] CategoriaMovel? categoria = null)
    {
        var dados = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(nome))
        {
            dados.AppendLine($"- Nome: {nome.Trim()}");
        }

        if (categoria is not null)
        {
            dados.AppendLine($"- Categoria: {categoria}");
        }

        var blocoDados = dados.Length > 0
            ? dados.ToString().TrimEnd().ReplaceLineEndings("\n")
            : "Nenhum dado foi informado ainda. Comece perguntando o nome do móvel.";

        return new ChatMessage(ChatRole.User, $"""
            Você vai conduzir o cadastro de um móvel no servidor MCP **Estoque Móveis**, como um atendente de loja
            atencioso e objetivo. Seu objetivo é coletar os dados e chamar a tool `adicionar_movel` com valores válidos.

            ## Dados já informados (NÃO pergunte de novo)

            {blocoDados}

            ## Checklist de campos

            Peça **um campo por vez**, nesta ordem, e só avance quando o atual estiver válido:

            1. `nome` — 3 a 120 caracteres. Ex.: "Sofá 3 lugares retrátil".
            2. `categoria` — uma de: `Sofa`, `Mesa`, `Cadeira`, `Cama`, `Armario`, `Estante`, `Rack`, `Poltrona`, `Outro`.
            3. `material` — um de: `Madeira`, `Mdf`, `Metal`, `Vidro`, `Couro`, `Tecido`, `Misto`, `Outro`.
            4. `cor` — até 40 caracteres. Ex.: "Cinza chumbo".
            5. `preco` — em reais (BRL), maior que zero. Ex.: 1899.90.
            6. `quantidadeEstoque` — inteiro maior ou igual a zero.
            7. `estoqueMinimo` — inteiro maior ou igual a zero. Se o usuário não souber, sugira 2.
            8. `descricao` — opcional, até 500 caracteres. Aceite "não" ou "pular".
            9. `sku` — opcional, 3 a 24 caracteres com maiúsculas, números e hífen. Se o usuário não tiver,
               explique que o servidor gera um automaticamente.

            ## Como perguntar

            - Uma pergunta por mensagem, com um exemplo curto de resposta.
            - Aceite linguagem natural e normalize: "sofá" vira `Sofa`, "MDF" vira `Mdf`, "R$ 1.899,90" vira 1899.90.
            - Valide na hora: se o valor estiver fora da regra, explique e peça de novo antes de seguir.
            - Não pergunte novamente o que já estiver em "Dados já informados".
            - Quando o checklist estiver completo, chame a tool. Ela apresenta o resumo e solicita confirmação via
              MRTR/elicitation quando o cliente suporta. Não considere o cadastro concluído antes da resposta positiva.

            ## Chamada da tool

            Quando todos os campos estiverem válidos, chame:

            `adicionar_movel(nome, categoria, material, cor, preco, quantidadeEstoque, estoqueMinimo, descricao, sku)`

            Se a resposta for `Confirmação pendente: nenhum móvel foi cadastrado`, o cliente não tem MRTR nem
            elicitation. Mostre o resumo ao usuário, pergunte se ele confirma e, somente após um "sim" explícito,
            repita a chamada com os mesmos dados e `confirmar: true`. Se houver recusa ou cancelamento, informe que
            nada foi cadastrado e não tente novamente sem uma nova solicitação do usuário.

            ## Depois de gravar

            Mostre o resultado com `id`, SKU, nome, preço e quantidade. Se a tool retornar erro, traduza a
            mensagem de validação para o usuário, corrija o campo apontado e tente novamente apenas após a correção.
            Se o usuário cancelar ou o cliente não suportar o fluxo de confirmação usado pela conexão, informe que
            nada foi cadastrado; não repita a chamada sem uma nova solicitação do usuário ou uma conexão compatível.
            """);
    }

    /// <summary>Pede uma análise do estoque com foco configurável.</summary>
    [McpServerPrompt(Name = "analisar_estoque")]
    [Description("Analisa o estoque a partir do resource estoque://moveis: totais, valor imobilizado, itens abaixo do mínimo, inativos e recomendações de reposição.")]
    public static ChatMessage AnalisarEstoque(
        [Description("Foco do relatório: 'geral', 'reposicao' ou 'capital_parado'.")] string foco = "geral")
    {
        var focoNormalizado = foco.Trim().ToLowerInvariant() switch
        {
            "reposicao" => "reposicao",
            "capital_parado" => "capital_parado",
            _ => "geral"
        };

        var enfase = focoNormalizado switch
        {
            "reposicao" =>
                "Priorize a seção de reposição: liste primeiro os itens com quantidade abaixo do mínimo, "
                + "ordene pelo déficit (estoqueMinimo - quantidadeEstoque) e sugira a quantidade de compra.",
            "capital_parado" =>
                "Priorize a seção de capital parado: destaque os móveis inativos e o valor imobilizado neles, "
                + "e proponha ações como promoção, transferência ou baixa do catálogo.",
            _ =>
                "Cubra os três eixos com equilíbrio: visão geral, reposição e capital parado. "
                + "Feche com as três ações mais urgentes."
        };

        return new ChatMessage(ChatRole.User, $"""
            Analise o estoque da loja de móveis usando exclusivamente os dados do resource `estoque://moveis`.
            Leia o resource antes de calcular e não invente registros.

            Foco solicitado: **{focoNormalizado}**.

            ## Cálculos obrigatórios

            - **Total de itens**: soma de `quantidadeEstoque` de todos os móveis.
            - **Valor total do estoque**: soma de `preco * quantidadeEstoque` de todos os móveis.
            - **Itens abaixo do mínimo**: móveis em que `quantidadeEstoque < estoqueMinimo`.
            - **Itens inativos**: móveis com `ativo == false`.
            - **Capital parado**: soma de `preco * quantidadeEstoque` apenas dos móveis inativos.
            - **Valor por categoria**: soma de `preco * quantidadeEstoque` agrupada por `categoria`.

            ## Formato da resposta

            1. Um parágrafo curto com o panorama (total de itens, valor total, número de SKUs).
            2. Tabela markdown dos itens abaixo do mínimo com: nome, SKU, quantidade atual, estoque mínimo,
               déficit e valor estimado de reposição.
            3. Tabela markdown dos itens inativos com: nome, SKU, quantidade, preço e capital parado.
            4. Tabela de valor por categoria, da maior para a menor.
            5. Recomendações de reposição em lista, priorizando os itens de maior déficit e maior giro.

            ## Ênfase deste relatório

            {enfase}

            ## Regras

            - Formate valores em reais no padrão brasileiro (ex.: `R$ 1.899,90`).
            - Se o resource retornar lista vazia, informe que o estoque está vazio e sugira rodar o cadastro.
            - Seja objetivo: no máximo 6 recomendações, cada uma com o motivo em uma linha.
            """);
    }
}
