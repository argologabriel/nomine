using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Conta.PreferenciasEstudo;

public sealed record PreferenciasEstudoResponse(
    decimal MetaTaxaAcerto,
    ModoDisponibilidadeSemanal ModoDisponibilidade,
    decimal HorasSemanaisTotais,
    decimal HorasSegunda,
    decimal HorasTerca,
    decimal HorasQuarta,
    decimal HorasQuinta,
    decimal HorasSexta,
    decimal HorasSabado,
    decimal HorasDomingo,
    DateTime AtualizadoEmUtc);
