using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;
using Nomine.Web.Infrastructure.Autenticacao;

namespace Nomine.Web.Features.Conta.PreferenciasEstudo;

public sealed class PreferenciasEstudoService(
    IPreferenciasEstudoRepository repository,
    IUsuarioAtualService usuarioAtualService) : IPreferenciasEstudoService
{
    public async Task<PreferenciasEstudoResponse> ObterAsync(CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();
        var entidade = await repository.ObterPorUsuarioIdAsync(usuarioId, cancellationToken)
            ?? PreferenciaEstudo.CriarPadrao();

        return MapearResponse(entidade);
    }

    public async Task<PreferenciasEstudoResponse> SalvarAsync(
        SalvarPreferenciasEstudoRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuarioId = await usuarioAtualService.ObterUsuarioIdObrigatorioAsync();

        if (request.MetaTaxaAcerto < 1m || request.MetaTaxaAcerto > 100m)
        {
            throw new RegraNegocioException("A meta padrão de taxa de acerto deve estar entre 1% e 100%.");
        }

        if (!Enum.IsDefined(request.ModoDisponibilidade))
        {
            throw new RegraNegocioException("O modo de disponibilidade semanal selecionado é inválido.");
        }

        var entidade = new PreferenciaEstudo
        {
            UsuarioId = usuarioId,
            MetaTaxaAcerto = Math.Round(request.MetaTaxaAcerto, 2),
            ModoDisponibilidade = request.ModoDisponibilidade,
            AtualizadoEmUtc = DateTime.UtcNow
        };

        if (request.ModoDisponibilidade == ModoDisponibilidadeSemanal.TotalSemanal)
        {
            if (request.HorasSemanaisTotais <= 0m)
            {
                throw new RegraNegocioException("O total semanal de horas deve ser maior que zero.");
            }

            if (request.HorasSemanaisTotais > 168m)
            {
                throw new RegraNegocioException("O total semanal não pode ultrapassar 168 horas.");
            }

            entidade.HorasSemanaisTotais = Math.Round(request.HorasSemanaisTotais, 2);
        }
        else
        {
            decimal[] dias =
            [
                request.HorasSegunda,
                request.HorasTerca,
                request.HorasQuarta,
                request.HorasQuinta,
                request.HorasSexta,
                request.HorasSabado,
                request.HorasDomingo
            ];

            if (dias.Any(h => h < 0m || h > 24m))
            {
                throw new RegraNegocioException("As horas informadas por dia da semana devem estar entre 0 e 24 horas.");
            }

            entidade.HorasSegunda = Math.Round(request.HorasSegunda, 2);
            entidade.HorasTerca = Math.Round(request.HorasTerca, 2);
            entidade.HorasQuarta = Math.Round(request.HorasQuarta, 2);
            entidade.HorasQuinta = Math.Round(request.HorasQuinta, 2);
            entidade.HorasSexta = Math.Round(request.HorasSexta, 2);
            entidade.HorasSabado = Math.Round(request.HorasSabado, 2);
            entidade.HorasDomingo = Math.Round(request.HorasDomingo, 2);

            var totalCalculado = Math.Round(
                entidade.HorasSegunda +
                entidade.HorasTerca +
                entidade.HorasQuarta +
                entidade.HorasQuinta +
                entidade.HorasSexta +
                entidade.HorasSabado +
                entidade.HorasDomingo,
                2);

            if (totalCalculado <= 0m)
            {
                throw new RegraNegocioException("Informe mais de 0 horas na soma semanal da disponibilidade.");
            }

            if (totalCalculado > 168m)
            {
                throw new RegraNegocioException("A soma das horas da semana não pode ultrapassar 168 horas.");
            }

            entidade.HorasSemanaisTotais = totalCalculado;
        }

        var salva = await repository.SalvarAsync(entidade, cancellationToken);
        return MapearResponse(salva);
    }

    private static PreferenciasEstudoResponse MapearResponse(PreferenciaEstudo entidade) => new(
        entidade.MetaTaxaAcerto,
        entidade.ModoDisponibilidade,
        entidade.HorasSemanaisTotais,
        entidade.HorasSegunda,
        entidade.HorasTerca,
        entidade.HorasQuarta,
        entidade.HorasQuinta,
        entidade.HorasSexta,
        entidade.HorasSabado,
        entidade.HorasDomingo,
        entidade.AtualizadoEmUtc);
}
