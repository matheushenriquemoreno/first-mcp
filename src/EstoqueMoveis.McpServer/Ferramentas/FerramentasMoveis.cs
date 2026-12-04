using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using EstoqueMoveis.Domain.Enums;
using EstoqueMoveis.Application.Contratos;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using McpServerInstance = ModelContextProtocol.Server.McpServer;
using EstoqueMoveis.McpServer.Configs;

namespace EstoqueMoveis.McpServer.Ferramentas;

/// <summary>Tools de cadastro e manutenção do estoque de móveis.</summary>
[McpServerToolType]
public sealed class FerramentasMoveis(IMovelService servico)
{
    private const string ChaveRespostaConfirmacao = "confirmacao_cadastro";
    private const string EstadoAguardandoConfirmacao = "aguardando_confirmacao_cadastro";

    // Primeira revisão com MRTR nativo (SEP-2322). As versões são datas, então a
    // comparação ordinal identifica 2026-07-28 e qualquer revisão posterior.
    private const string PrimeiraRevisaoComMrtr = "2026-07-28";

    /// <summary>Confirma com o usuário e cadastra um móvel, devolvendo o registro criado com id e SKU.</summary>
    [McpServerTool(Name = "adicionar_movel", OpenWorld = false)]
    [Description("Valida os dados do móvel antes de cadastrar e exige confirmação. Com MRTR (2026-07-28) ou sessão stateful com elicitation, pede a confirmação ao cliente. Sem esse suporte, não grava: devolve um resumo e a instrução para chamar novamente com confirmar=true depois que o usuário confirmar. Em caso de cancelamento, movel é nulo.")]
    public async Task<ResultadoMovelResposta> AdicionarMovel(
        McpServerInstance servidor,
        RequestContext<CallToolRequestParams> contexto,
        [Description("Nome comercial do móvel, com 3 a 120 caracteres. Ex.: 'Sofá 3 lugares retrátil'.")] string nome,
        [Description("Categoria do móvel: Sofa, Mesa, Cadeira, Cama, Armario, Estante, Rack, Poltrona ou Outro.")] CategoriaMovel categoria,
        [Description("Material principal: Madeira, Mdf, Metal, Vidro, Couro, Tecido, Misto ou Outro.")] MaterialMovel material,
        [Description("Cor predominante, até 40 caracteres. Ex.: 'Cinza chumbo'.")] string cor,
        [Description("Preço de venda em reais, maior que zero. Ex.: 1899.90.")] decimal preco,
        [Description("Quantidade inicial disponível em estoque, maior ou igual a zero.")] int quantidadeEstoque,
        [Description("Estoque mínimo para alerta de reposição. Padrão: 2.")] int estoqueMinimo = 2,
        [Description("Descrição livre opcional, até 500 caracteres.")] string? descricao = null,
        [Description("SKU opcional no formato letras maiúsculas, números e hífen (3 a 24 caracteres). Se omitido, o sistema gera um.")] string? sku = null,
        [Description("Use true somente depois que o usuário confirmar o resumo do cadastro. Necessário em clientes sem MRTR/elicitation; em clientes compatíveis, a confirmação acontece pelo fluxo do protocolo.")] bool confirmar = false,
        CancellationToken ct = default)
    {
        var requisicao = await ValidarNovoMovelAsync(new NovoMovelRequest(
            nome,
            categoria,
            material,
            cor,
            preco,
            quantidadeEstoque,
            estoqueMinimo,
            descricao,
            sku), ct);
        var resumo = CriarResumoCadastro(requisicao);
        var parametros = contexto.Params!;
        bool confirmado;

        if (parametros.InputResponses?.TryGetValue(ChaveRespostaConfirmacao, out var resposta) == true)
        {
            // Chegou a resposta de um round-trip (MRTR nativo ou o bridge legado do SDK).
            confirmado = resposta.Deserialize(InputResponse.ElicitResultJsonTypeInfo) is
                { Action: "accept", Content: not null } respostaElicitada
                && respostaElicitada.Content.TryGetValue("confirmar", out var valorConfirmacao)
                && valorConfirmacao.ValueKind == JsonValueKind.True;
        }
        else if (confirmar)
        {
            // Fallback não interativo: o modelo já apresentou o resumo e o usuário confirmou.
            confirmado = true;
        }
        else if (PodeSolicitarConfirmacao(servidor))
        {
            throw new InputRequiredException(
                new Dictionary<string, InputRequest>
                {
                    [ChaveRespostaConfirmacao] = InputRequest.ForElicitation(new ElicitRequestParams
                    {
                        Message = $"Confirme se deseja cadastrar este móvel.\n\n{resumo}",
                        RequestedSchema = new()
                        {
                            Properties = new Dictionary<string, ElicitRequestParams.PrimitiveSchemaDefinition>
                            {
                                ["confirmar"] = new ElicitRequestParams.BooleanSchema
                                {
                                    Description = "Marque para confirmar o cadastro deste móvel."
                                }
                            }
                        }
                    })
                },
                EstadoAguardandoConfirmacao);
        }
        else
        {
            // Cliente sem MRTR e sem elicitation (ex.: ChatGPT): o modelo media a confirmação.
            return new ResultadoMovelResposta(
                false,
                "Confirmação pendente: nenhum móvel foi cadastrado. "
                + "Mostre o resumo abaixo ao usuário e, somente se ele confirmar, "
                + "chame adicionar_movel novamente com os mesmos dados e confirmar=true.\n\n"
                + resumo,
                null);
        }

        if (!confirmado)
        {
            return new ResultadoMovelResposta(false, "Cadastro cancelado ou não confirmado; nenhum móvel foi criado.", null);
        }

        var resultadoCadastro = await TradutorExcecoesMcp.ExecutarAsync(
            () => servico.AdicionarAsync(requisicao, ct),
            traduzirRegraNegocio: true);
        return MapeadorRespostasMcp.Mapear(resultadoCadastro);
    }

    // MRTR nativo cobre 2026-07-28; em sessões stateful de versões anteriores o SDK
    // traduz o InputRequiredException em elicitation/create, mas só se o cliente
    // declarou a capability de elicitation. Sem isso, cai no fallback confirmar=true.
    private static bool PodeSolicitarConfirmacao(McpServerInstance servidor)
    {
        if (!servidor.IsMrtrSupported)
        {
            return false;
        }

        if (servidor.NegotiatedProtocolVersion is { } versao
            && string.CompareOrdinal(versao, PrimeiraRevisaoComMrtr) >= 0)
        {
            return true;
        }

        return servidor.ClientCapabilities?.Elicitation is not null;
    }

    private async Task<NovoMovelRequest> ValidarNovoMovelAsync(NovoMovelRequest requisicao, CancellationToken ct)
        => await TradutorExcecoesMcp.ExecutarAsync(
            () => servico.ValidarNovoMovelAsync(requisicao, ct),
            traduzirRegraNegocio: true);

    private static string CriarResumoCadastro(NovoMovelRequest requisicao)
    {
        var cultura = CultureInfo.GetCultureInfo("pt-BR");
        return $"Nome: {requisicao.Nome}\n"
            + $"Categoria: {requisicao.Categoria}\n"
            + $"Material: {requisicao.Material}\n"
            + $"Cor: {requisicao.Cor}\n"
            + $"Preço: {requisicao.Preco.ToString("C", cultura)}\n"
            + $"Quantidade em estoque: {requisicao.QuantidadeEstoque}\n"
            + $"Estoque mínimo: {requisicao.EstoqueMinimo}\n"
            + $"Descrição: {(string.IsNullOrWhiteSpace(requisicao.Descricao) ? "Não informada" : requisicao.Descricao)}\n"
            + $"SKU: {(string.IsNullOrWhiteSpace(requisicao.Sku) ? "Gerado automaticamente" : requisicao.Sku)}";
    }

    /// <summary>Atualiza parcialmente um móvel existente.</summary>
    [McpServerTool(Name = "atualizar_movel", Idempotent = true, OpenWorld = false)]
    [Description("Atualiza parcialmente um móvel existente. Informe apenas os campos que devem mudar; campos omitidos permanecem como estão.")]
    public async Task<ResultadoMovelResposta> AtualizarMovel(
        [Description("Id do móvel, obtido no resource estoque://moveis.")] string id,
        [Description("Novo nome, 3 a 120 caracteres.")] string? nome = null,
        [Description("Nova categoria.")] CategoriaMovel? categoria = null,
        [Description("Novo material.")] MaterialMovel? material = null,
        [Description("Nova cor.")] string? cor = null,
        [Description("Novo preço em reais, maior que zero.")] decimal? preco = null,
        [Description("Nova quantidade em estoque, maior ou igual a zero.")] int? quantidadeEstoque = null,
        [Description("Novo estoque mínimo, maior ou igual a zero.")] int? estoqueMinimo = null,
        [Description("Ativa (true) ou desativa (false) o móvel.")] bool? ativo = null,
        [Description("Nova descrição, até 500 caracteres.")] string? descricao = null,
        [Description("Novo SKU, se precisar corrigir.")] string? sku = null,
        CancellationToken ct = default)
    {
        if (nome is null
            && categoria is null
            && material is null
            && cor is null
            && preco is null
            && quantidadeEstoque is null
            && estoqueMinimo is null
            && ativo is null
            && descricao is null
            && sku is null)
        {
            throw new McpException("Informe pelo menos um campo para atualizar.");
        }

        var requisicao = new AtualizarMovelRequest(
            nome,
            categoria,
            material,
            cor,
            preco,
            quantidadeEstoque,
            estoqueMinimo,
            ativo,
            descricao,
            sku);

        var resultado = await TradutorExcecoesMcp.ExecutarAsync(
            () => servico.AtualizarAsync(id, requisicao, ct),
            traduzirRegraNegocio: true);
        return MapeadorRespostasMcp.Mapear(resultado);
    }
}
