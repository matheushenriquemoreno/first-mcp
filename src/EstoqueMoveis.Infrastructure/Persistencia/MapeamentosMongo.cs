using EstoqueMoveis.Domain.Entidades;
using EstoqueMoveis.Domain.Enums;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;

namespace EstoqueMoveis.Infrastructure.Persistencia;

/// <summary>
/// Centraliza os mapeamentos BSON do domínio, mantendo as entidades do Domain
/// livres de qualquer dependência do MongoDB.
/// </summary>
public static class MapeamentosMongo
{
    private const string NomeConvencaoEnums = "EstoqueMoveis.EnumsComoTexto";
    private static readonly object Cadeado = new();
    private static bool _registrado;

    /// <summary>Registra convenções e mapas de classe. A chamada é idempotente.</summary>
    public static void Registrar()
    {
        lock (Cadeado)
        {
            if (_registrado)
            {
                return;
            }

            // As convenções precisam existir antes do AutoMap para serem aplicadas.
            var convencaoEnums = new EnumRepresentationConvention(BsonType.String);
            var pacote = new ConventionPack();
            pacote.AddMemberMapConvention(
                NomeConvencaoEnums,
                membro =>
                {
                    if (membro.MemberType == typeof(CategoriaMovel) || membro.MemberType == typeof(MaterialMovel))
                    {
                        convencaoEnums.Apply(membro);
                    }
                });

            ConventionRegistry.Register(NomeConvencaoEnums, pacote, _ => true);

            BsonClassMap.RegisterClassMap<Movel>(cm =>
            {
                cm.AutoMap();
                cm.SetIgnoreExtraElements(true);
                cm.MapIdMember(m => m.Id)
                    .SetSerializer(new StringSerializer(BsonType.ObjectId));
            });

            _registrado = true;
        }
    }
}
