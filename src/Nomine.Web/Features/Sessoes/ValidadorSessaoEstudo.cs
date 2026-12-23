using Nomine.Web.Data.Entities;
using Nomine.Web.Exceptions;

namespace Nomine.Web.Features.Sessoes;

public sealed record DadosSessaoValidados(
    TipoAtividadeEstudo TipoAtividade,
    DateOnly DataSessao,
    int DuracaoMinutos,
    int? PaginaInicial,
    int? PaginaFinal,
    int? QuestoesFeitas,
    int? QuestoesAcertadas);

public static class ValidadorSessaoEstudo
{
    public static DadosSessaoValidados ValidarENormalizar(
        DateOnly dataSessao,
        int duracaoMinutos,
        TipoAtividadeEstudo tipoAtividadeInformado,
        int? paginaInicialInformada,
        int? paginaFinalInformada,
        int? questoesFeitasInformadas,
        int? questoesAcertadasInformadas,
        MaterialProgressoBruto? material)
    {
        if (duracaoMinutos <= 0 || duracaoMinutos > 1440)
        {
            throw new RegraNegocioException("Informe o tempo gasto em minutos (entre 1 e 1440).");
        }

        var hoje = DateOnly.FromDateTime(DateTime.Today);
        if (dataSessao > hoje)
        {
            throw new RegraNegocioException("A data da sessão não pode ser futura.");
        }

        TipoAtividadeEstudo tipoAtividade;
        int? paginaInicial = null;
        int? paginaFinal = null;
        int? questoesFeitas = null;
        int? questoesAcertadas = null;

        if (material is not null)
        {
            if (material.Tipo == TipoMaterialEstudo.Teoria)
            {
                tipoAtividade = TipoAtividadeEstudo.Teoria;
                var pagIni = paginaInicialInformada ?? 0;
                var pagFim = paginaFinalInformada ?? 0;

                if (pagIni < 0)
                {
                    throw new RegraNegocioException("A página/aula inicial não pode ser negativa.");
                }

                if (pagFim < 1)
                {
                    throw new RegraNegocioException("Informe uma página/aula final maior ou igual a 1.");
                }

                if (pagFim < pagIni)
                {
                    throw new RegraNegocioException(
                        "A página/aula final não pode ser menor que a página/aula inicial.");
                }

                if (pagFim > material.TotalUnidades)
                {
                    throw new RegraNegocioException(
                        $"A página/aula final ({pagFim}) não pode ultrapassar o total cadastrado no material ({material.TotalUnidades}). Atualize o total do material caso necessário.");
                }

                paginaInicial = pagIni;
                paginaFinal = pagFim;
            }
            else
            {
                tipoAtividade = TipoAtividadeEstudo.Questoes;
                ValidarQuestoes(questoesFeitasInformadas, questoesAcertadasInformadas, out var feitas, out var acertadas);
                questoesFeitas = feitas;
                questoesAcertadas = acertadas;
            }
        }
        else
        {
            if (!Enum.IsDefined(tipoAtividadeInformado))
            {
                throw new RegraNegocioException("Selecione um tipo de atividade válido.");
            }

            tipoAtividade = tipoAtividadeInformado;

            if (tipoAtividade == TipoAtividadeEstudo.Questoes)
            {
                ValidarQuestoes(questoesFeitasInformadas, questoesAcertadasInformadas, out var feitas, out var acertadas);
                questoesFeitas = feitas;
                questoesAcertadas = acertadas;
            }
        }

        return new DadosSessaoValidados(
            tipoAtividade,
            dataSessao,
            duracaoMinutos,
            paginaInicial,
            paginaFinal,
            questoesFeitas,
            questoesAcertadas);
    }

    private static void ValidarQuestoes(
        int? questoesFeitasInformadas,
        int? questoesAcertadasInformadas,
        out int feitas,
        out int acertadas)
    {
        feitas = questoesFeitasInformadas ?? 0;
        acertadas = questoesAcertadasInformadas ?? 0;

        if (feitas <= 0)
        {
            throw new RegraNegocioException("Informe a quantidade de questões feitas (maior que zero).");
        }

        if (acertadas < 0)
        {
            throw new RegraNegocioException("A quantidade de acertos não pode ser negativa.");
        }

        if (acertadas > feitas)
        {
            throw new RegraNegocioException(
                "A quantidade de acertos não pode ser maior que o total de questões feitas.");
        }
    }
}
