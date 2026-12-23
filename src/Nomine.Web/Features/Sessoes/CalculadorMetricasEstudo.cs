using Nomine.Web.Data.Entities;
using Nomine.Web.Features.Sessoes.GerenciarMateriais;

namespace Nomine.Web.Features.Sessoes;

public sealed record ResumoSessoesMaterialBruto(
    int MaterialEstudoId,
    int TempoEstudadoMinutos,
    int? MaiorPaginaFinal,
    int QuestoesFeitas,
    int QuestoesAcertadas);

public sealed record ResumoSessoesTopicoBruto(
    int TopicoId,
    int? MaterialEstudoId,
    int TempoEstudadoMinutos,
    int? MaiorPaginaFinal,
    int QuestoesFeitas,
    int QuestoesAcertadas);

public sealed record MaterialProgressoBruto(
    int Id,
    int TopicoId,
    TipoMaterialEstudo Tipo,
    string Nome,
    int TotalUnidades,
    string? UrlExterna,
    int Ordem);

public sealed record MetricasConsolidadas(
    int TempoEstudadoMinutos,
    int QuestoesFeitas,
    int QuestoesAcertadas,
    decimal TaxaAcertoPercentual,
    decimal ConclusaoMateriaisPercentual,
    int TotalMateriais,
    decimal SomaPercentuaisMateriais)
{
    public static MetricasConsolidadas Zerada => new(0, 0, 0, 0m, 0m, 0, 0m);
}

public static class CalculadorMetricasEstudo
{
    public static MaterialEstudoResponse CalcularMaterial(
        MaterialProgressoBruto material,
        ResumoSessoesMaterialBruto? resumoSessoes)
    {
        if (material.Tipo == TipoMaterialEstudo.Teoria)
        {
            var paginaAtual = Math.Max(0, resumoSessoes?.MaiorPaginaFinal ?? 0);
            var percentual = CalcularPercentualLimitado(paginaAtual, material.TotalUnidades);

            return new MaterialEstudoResponse(
                material.Id,
                material.TopicoId,
                material.Tipo,
                material.Nome,
                material.TotalUnidades,
                UrlExterna: null,
                material.Ordem,
                UnidadesConcluidas: paginaAtual,
                QuestoesAcertadas: 0,
                TaxaAcertoPercentual: 0m,
                PercentualConclusao: percentual,
                Concluido: percentual >= 100m);
        }

        var feitas = Math.Max(0, resumoSessoes?.QuestoesFeitas ?? 0);
        var acertadas = Math.Max(0, resumoSessoes?.QuestoesAcertadas ?? 0);
        var taxaAcerto = CalcularTaxaAcerto(feitas, acertadas);
        var conclusaoCaderno = CalcularPercentualLimitado(feitas, material.TotalUnidades);

        return new MaterialEstudoResponse(
            material.Id,
            material.TopicoId,
            material.Tipo,
            material.Nome,
            material.TotalUnidades,
            material.UrlExterna,
            material.Ordem,
            UnidadesConcluidas: feitas,
            QuestoesAcertadas: acertadas,
            TaxaAcertoPercentual: taxaAcerto,
            PercentualConclusao: conclusaoCaderno,
            Concluido: conclusaoCaderno >= 100m);
    }

    public static MetricasConsolidadas CalcularNoFolha(
        IEnumerable<ResumoSessoesTopicoBruto> sessoesDoTopico,
        IReadOnlyList<MaterialEstudoResponse> materiaisDoTopico)
    {
        var tempo = 0;
        var feitas = 0;
        var acertadas = 0;

        foreach (var sessao in sessoesDoTopico)
        {
            tempo += Math.Max(0, sessao.TempoEstudadoMinutos);
            feitas += Math.Max(0, sessao.QuestoesFeitas);
            acertadas += Math.Max(0, sessao.QuestoesAcertadas);
        }

        var totalMateriais = materiaisDoTopico.Count;
        var somaPercentuais = 0m;
        foreach (var material in materiaisDoTopico)
        {
            somaPercentuais += material.PercentualConclusao;
        }

        var conclusao = totalMateriais > 0
            ? Math.Round(somaPercentuais / totalMateriais, 1, MidpointRounding.AwayFromZero)
            : 0m;

        return new MetricasConsolidadas(
            tempo,
            feitas,
            acertadas,
            CalcularTaxaAcerto(feitas, acertadas),
            conclusao,
            totalMateriais,
            somaPercentuais);
    }

    public static MetricasConsolidadas Agregar(IEnumerable<MetricasConsolidadas> filhos)
    {
        var tempo = 0;
        var feitas = 0;
        var acertadas = 0;
        var totalMateriais = 0;
        var somaPercentuais = 0m;

        foreach (var filho in filhos)
        {
            tempo += filho.TempoEstudadoMinutos;
            feitas += filho.QuestoesFeitas;
            acertadas += filho.QuestoesAcertadas;
            totalMateriais += filho.TotalMateriais;
            somaPercentuais += filho.SomaPercentuaisMateriais;
        }

        var conclusao = totalMateriais > 0
            ? Math.Round(somaPercentuais / totalMateriais, 1, MidpointRounding.AwayFromZero)
            : 0m;

        return new MetricasConsolidadas(
            tempo,
            feitas,
            acertadas,
            CalcularTaxaAcerto(feitas, acertadas),
            conclusao,
            totalMateriais,
            somaPercentuais);
    }

    public static decimal CalcularTaxaAcerto(int questoesFeitas, int questoesAcertadas)
    {
        if (questoesFeitas <= 0)
        {
            return 0m;
        }

        var acertadasLimitadas = Math.Clamp(questoesAcertadas, 0, questoesFeitas);
        return Math.Round(acertadasLimitadas * 100m / questoesFeitas, 1, MidpointRounding.AwayFromZero);
    }

    public static decimal CalcularPercentualLimitado(int concluido, int total)
    {
        if (total <= 0 || concluido <= 0)
        {
            return 0m;
        }

        var percentual = Math.Round(concluido * 100m / total, 1, MidpointRounding.AwayFromZero);
        return Math.Min(100m, percentual);
    }
}
