using EstoqueMoveis.Domain.Enums;
using EstoqueMoveis.Application.Contratos;

namespace EstoqueMoveis.Infrastructure.Semente;

/// <summary>Catálogo inicial usado exclusivamente pela semente automática.</summary>
internal static class CatalogoInicial
{
    public static IReadOnlyList<NovoMovelRequest> ObterItens()
        =>
        [
            new("Sofá 3 lugares retrátil", CategoriaMovel.Sofa, MaterialMovel.Tecido, "Cinza",
                2499.90m, 8, 3, "Sofá retrátil e reclinável com assentos de espuma D33.", null),
            new("Mesa de jantar 6 lugares", CategoriaMovel.Mesa, MaterialMovel.Madeira, "Marrom",
                1890.00m, 5, 2, "Tampo em madeira maciça com acabamento acetinado.", null),
            new("Cadeira de jantar estofada", CategoriaMovel.Cadeira, MaterialMovel.Madeira, "Bege",
                349.90m, 24, 10, null, null),
            new("Cama box casal", CategoriaMovel.Cama, MaterialMovel.Tecido, "Branco",
                2199.00m, 4, 2, "Conjunto cama box com colchão de molas ensacadas.", null),
            new("Guarda-roupa 6 portas", CategoriaMovel.Armario, MaterialMovel.Mdf, "Branco",
                2799.00m, 2, 3, "Guarda-roupa com espelho, gavetas e cabideiro interno.", null),
            new("Estante 5 prateleiras", CategoriaMovel.Estante, MaterialMovel.Mdf, "Preto",
                899.00m, 6, 2, null, null),
            new("Rack de TV 180 cm", CategoriaMovel.Rack, MaterialMovel.Madeira, "Nogueira",
                749.90m, 1, 4, "Rack suspenso com nichos para equipamentos.", null),
            new("Poltrona decorativa", CategoriaMovel.Poltrona, MaterialMovel.Couro, "Caramelo",
                1290.00m, 7, 2, "Poltrona com estrutura em madeira e revestimento em couro ecológico.", null),
            new("Mesa de escritório", CategoriaMovel.Mesa, MaterialMovel.Mdf, "Branco",
                1099.00m, 9, 3, "Mesa com passagem de cabos e gaveta central.", null),
            new("Criado-mudo 2 gavetas", CategoriaMovel.Armario, MaterialMovel.Mdf, "Branco",
                399.90m, 12, 5, null, null)
        ];
}
