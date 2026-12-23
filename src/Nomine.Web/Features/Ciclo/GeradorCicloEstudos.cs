using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Ciclo;

public sealed record MateriaParaCiclo(
    int Id,
    int Peso,
    int Ordem);

public sealed record BlocoGerado(
    int MateriaId,
    int DuracaoMinutos,
    int Ordem);

public static class GeradorCicloEstudos
{
    public const int DuracaoMinimaMinutos = 30;
    public const int DuracaoMaximaMinutos = 90;
    public const int IncrementoMinutos = 15;
    public const int DuracaoPadraoNovaMateriaMinutos = 60;

    public static readonly int[] DuracoesPermitidas = [30, 45, 60, 75, 90];

    public static bool EhDuracaoValida(int duracaoMinutos) =>
        duracaoMinutos >= DuracaoMinimaMinutos
        && duracaoMinutos <= DuracaoMaximaMinutos
        && duracaoMinutos % IncrementoMinutos == 0;

    public static decimal CalcularHorasSemanaisEfetivas(PreferenciaEstudo? preferencia)
    {
        if (preferencia is null)
        {
            return 0m;
        }

        if (preferencia.ModoDisponibilidade == ModoDisponibilidadeSemanal.PorDiaSemana)
        {
            return Math.Round(
                preferencia.HorasSegunda
                + preferencia.HorasTerca
                + preferencia.HorasQuarta
                + preferencia.HorasQuinta
                + preferencia.HorasSexta
                + preferencia.HorasSabado
                + preferencia.HorasDomingo,
                2);
        }

        return Math.Round(preferencia.HorasSemanaisTotais, 2);
    }

    public static IReadOnlyList<BlocoGerado> GerarFila(
        IReadOnlyList<MateriaParaCiclo> materiasAtivas,
        decimal horasSemanais)
    {
        if (materiasAtivas.Count == 0 || horasSemanais <= 0m)
        {
            return [];
        }

        var materiasOrdenadas = materiasAtivas
            .OrderByDescending(m => Math.Clamp(m.Peso, 1, 5))
            .ThenBy(m => m.Ordem)
            .ThenBy(m => m.Id)
            .ToList();

        var totalMinutosSemana = (double)(horasSemanais * 60m);
        var somaPesos = materiasOrdenadas.Sum(m => Math.Clamp(m.Peso, 1, 5));

        if (somaPesos <= 0)
        {
            return [];
        }

        var filasPorMateria = new List<(MateriaParaCiclo Materia, Queue<int> Duracoes)>(materiasOrdenadas.Count);

        foreach (var materia in materiasOrdenadas)
        {
            var peso = Math.Clamp(materia.Peso, 1, 5);
            var minutosProporcionais = totalMinutosSemana * peso / somaPesos;
            var minutosArredondados = ArredondarParaMultiploDe15(minutosProporcionais);
            var minutosMateria = Math.Max(DuracaoMinimaMinutos, minutosArredondados);

            var blocosMateria = DividirEmBlocos(minutosMateria);
            filasPorMateria.Add((materia, new Queue<int>(blocosMateria)));
        }

        var resultado = new List<BlocoGerado>();
        int? ultimaMateriaId = null;
        var ordemAtual = 1;

        while (true)
        {
            var candidato = filasPorMateria
                .Where(f => f.Duracoes.Count > 0 && f.Materia.Id != ultimaMateriaId)
                .OrderByDescending(f => f.Duracoes.Count)
                .ThenByDescending(f => Math.Clamp(f.Materia.Peso, 1, 5))
                .ThenBy(f => f.Materia.Ordem)
                .ThenBy(f => f.Materia.Id)
                .FirstOrDefault();

            if (candidato.Materia is null)
            {
                candidato = filasPorMateria
                    .Where(f => f.Duracoes.Count > 0)
                    .OrderByDescending(f => f.Duracoes.Count)
                    .ThenByDescending(f => Math.Clamp(f.Materia.Peso, 1, 5))
                    .ThenBy(f => f.Materia.Ordem)
                    .ThenBy(f => f.Materia.Id)
                    .FirstOrDefault();
            }

            if (candidato.Materia is null)
            {
                break;
            }

            var duracao = candidato.Duracoes.Dequeue();
            resultado.Add(new BlocoGerado(candidato.Materia.Id, duracao, ordemAtual++));
            ultimaMateriaId = candidato.Materia.Id;
        }

        return resultado;
    }

    public static int CalcularDuracaoInicialNovaMateria(
        int pesoMateria,
        IReadOnlyList<MateriaParaCiclo> materiasAtivas,
        decimal horasSemanais)
    {
        if (horasSemanais <= 0m || materiasAtivas.Count == 0)
        {
            return DuracaoPadraoNovaMateriaMinutos;
        }

        var somaPesos = materiasAtivas.Sum(m => Math.Clamp(m.Peso, 1, 5));
        if (somaPesos <= 0)
        {
            return DuracaoPadraoNovaMateriaMinutos;
        }

        var totalMinutosSemana = (double)(horasSemanais * 60m);
        var minutosProporcionais = totalMinutosSemana * Math.Clamp(pesoMateria, 1, 5) / somaPesos;
        var arredondado = ArredondarParaMultiploDe15(minutosProporcionais);

        return Math.Clamp(arredondado, DuracaoMinimaMinutos, DuracaoMaximaMinutos);
    }

    private static int ArredondarParaMultiploDe15(double minutos) =>
        (int)Math.Round(minutos / IncrementoMinutos, MidpointRounding.AwayFromZero) * IncrementoMinutos;

    private static List<int> DividirEmBlocos(int minutosTotais)
    {
        if (minutosTotais <= DuracaoMaximaMinutos)
        {
            return [Math.Max(DuracaoMinimaMinutos, minutosTotais)];
        }

        var quantidadeBlocos = (int)Math.Ceiling((double)minutosTotais / DuracaoMaximaMinutos);
        var totalSlots = minutosTotais / IncrementoMinutos;
        var slotsBase = totalSlots / quantidadeBlocos;
        var slotsResto = totalSlots % quantidadeBlocos;

        var blocos = new List<int>(quantidadeBlocos);
        for (var i = 0; i < quantidadeBlocos; i++)
        {
            var slotsBloco = slotsBase + (i < slotsResto ? 1 : 0);
            blocos.Add(slotsBloco * IncrementoMinutos);
        }

        return blocos;
    }
}
