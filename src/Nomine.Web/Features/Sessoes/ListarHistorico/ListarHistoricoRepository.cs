using Microsoft.EntityFrameworkCore;
using Nomine.Web.Data;

namespace Nomine.Web.Features.Sessoes.ListarHistorico;

public sealed class ListarHistoricoRepository(IDbContextFactory<ApplicationDbContext> contextFactory)
    : IListarHistoricoRepository
{
    private const string CollationSemAcento = "Latin1_General_CI_AI";

    public async Task<DadosHistoricoBrutos?> ObterHistoricoAsync(
        string usuarioId,
        FiltroHistoricoConsulta filtro,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var concurso = await context.Concursos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && c.Ativo)
            .Select(c => new { c.Id, c.Nome, c.CargoOrgao })
            .FirstOrDefaultAsync(cancellationToken);

        if (concurso is null)
        {
            return null;
        }

        var materiasFiltro = await context.Materias
            .AsNoTracking()
            .Where(m => m.ConcursoId == concurso.Id)
            .OrderBy(m => m.Ordem)
            .ThenBy(m => m.Id)
            .Select(m => new MateriaFiltroHistoricoResponse(m.Id, m.Sigla, m.Nome))
            .ToListAsync(cancellationToken);

        var totalNoConcurso = await context.SessoesEstudo
            .AsNoTracking()
            .CountAsync(s => s.ConcursoId == concurso.Id, cancellationToken);

        if (totalNoConcurso == 0)
        {
            return new DadosHistoricoBrutos(
                concurso.Id,
                concurso.Nome,
                concurso.CargoOrgao,
                TotalSessoesNoConcurso: 0,
                TotalRegistrosFiltrados: 0,
                TempoTotalMinutosFiltrados: 0,
                QuestoesFeitasFiltradas: 0,
                QuestoesAcertadasFiltradas: 0,
                PaginaAtual: 1,
                TamanhoPagina: filtro.TamanhoPagina,
                TotalPaginas: 1,
                Itens: [],
                MateriasFiltro: materiasFiltro);
        }

        var query = context.SessoesEstudo
            .AsNoTracking()
            .Where(s => s.ConcursoId == concurso.Id);

        if (filtro.MateriaId.HasValue)
        {
            var materiaId = filtro.MateriaId.Value;
            query = query.Where(s => s.Topico.MateriaId == materiaId);
        }

        if (filtro.TipoAtividade.HasValue)
        {
            var tipo = filtro.TipoAtividade.Value;
            query = query.Where(s => s.TipoAtividade == tipo);
        }

        if (filtro.DataInicial.HasValue)
        {
            var inicio = filtro.DataInicial.Value;
            query = query.Where(s => s.DataSessao >= inicio);
        }

        if (filtro.DataFinal.HasValue)
        {
            var fim = filtro.DataFinal.Value;
            query = query.Where(s => s.DataSessao <= fim);
        }

        if (!string.IsNullOrWhiteSpace(filtro.TermoBusca))
        {
            var padrao = $"%{EscaparLike(filtro.TermoBusca)}%";
            query = query.Where(s =>
                EF.Functions.Like(EF.Functions.Collate(s.Topico.Titulo, CollationSemAcento), padrao, "\\")
                || (s.Topico.TopicoPai != null
                    && EF.Functions.Like(EF.Functions.Collate(s.Topico.TopicoPai.Titulo, CollationSemAcento), padrao, "\\"))
                || (s.MaterialEstudo != null
                    && EF.Functions.Like(EF.Functions.Collate(s.MaterialEstudo.Nome, CollationSemAcento), padrao, "\\")));
        }

        var resumo = await query
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalRegistros = g.Count(),
                TempoTotalMinutos = g.Sum(s => s.DuracaoMinutos),
                QuestoesFeitas = g.Sum(s => s.QuestoesFeitas ?? 0),
                QuestoesAcertadas = g.Sum(s => s.QuestoesAcertadas ?? 0)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var totalFiltrados = resumo?.TotalRegistros ?? 0;
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(totalFiltrados / (double)filtro.TamanhoPagina));
        var paginaEfetiva = Math.Clamp(filtro.Pagina, 1, totalPaginas);

        if (totalFiltrados == 0)
        {
            return new DadosHistoricoBrutos(
                concurso.Id,
                concurso.Nome,
                concurso.CargoOrgao,
                totalNoConcurso,
                TotalRegistrosFiltrados: 0,
                TempoTotalMinutosFiltrados: 0,
                QuestoesFeitasFiltradas: 0,
                QuestoesAcertadasFiltradas: 0,
                PaginaAtual: 1,
                TamanhoPagina: filtro.TamanhoPagina,
                TotalPaginas: 1,
                Itens: [],
                MateriasFiltro: materiasFiltro);
        }

        var queryOrdenada = filtro.Ordenacao switch
        {
            OrdenacaoHistorico.DataMaisAntiga => query
                .OrderBy(s => s.DataSessao)
                .ThenBy(s => s.Id),
            OrdenacaoHistorico.MaiorTempo => query
                .OrderByDescending(s => s.DuracaoMinutos)
                .ThenByDescending(s => s.DataSessao)
                .ThenByDescending(s => s.Id),
            OrdenacaoHistorico.MenorTempo => query
                .OrderBy(s => s.DuracaoMinutos)
                .ThenByDescending(s => s.DataSessao)
                .ThenByDescending(s => s.Id),
            _ => query
                .OrderByDescending(s => s.DataSessao)
                .ThenByDescending(s => s.Id)
        };

        var itens = await queryOrdenada
            .Skip((paginaEfetiva - 1) * filtro.TamanhoPagina)
            .Take(filtro.TamanhoPagina)
            .Select(s => new ItemHistoricoBruto(
                s.Id,
                s.DataSessao,
                s.Topico.MateriaId,
                s.Topico.Materia.Sigla,
                s.Topico.Materia.Nome,
                s.TopicoId,
                s.Topico.TopicoPai != null ? s.Topico.TopicoPai.Titulo : null,
                s.Topico.Titulo,
                s.MaterialEstudoId,
                s.MaterialEstudo != null ? s.MaterialEstudo.Nome : null,
                s.MaterialEstudo != null ? s.MaterialEstudo.Tipo : null,
                s.TipoAtividade,
                s.DuracaoMinutos,
                s.PaginaInicial,
                s.PaginaFinal,
                s.QuestoesFeitas,
                s.QuestoesAcertadas))
            .ToListAsync(cancellationToken);

        return new DadosHistoricoBrutos(
            concurso.Id,
            concurso.Nome,
            concurso.CargoOrgao,
            totalNoConcurso,
            totalFiltrados,
            resumo!.TempoTotalMinutos,
            resumo.QuestoesFeitas,
            resumo.QuestoesAcertadas,
            paginaEfetiva,
            filtro.TamanhoPagina,
            totalPaginas,
            itens,
            materiasFiltro);
    }

    public async Task<ContextoEdicaoSessao> ObterContextoEdicaoAsync(
        string usuarioId,
        int sessaoId,
        int topicoId,
        int? materialEstudoId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var concursoAtivoId = await context.Concursos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId && c.Ativo)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!concursoAtivoId.HasValue)
        {
            return new ContextoEdicaoSessao(null, false, false, false, null);
        }

        var sessaoEncontrada = await context.SessoesEstudo
            .AsNoTracking()
            .AnyAsync(
                s => s.Id == sessaoId
                    && s.ConcursoId == concursoAtivoId.Value
                    && s.Concurso.UsuarioId == usuarioId,
                cancellationToken);

        if (!sessaoEncontrada)
        {
            return new ContextoEdicaoSessao(concursoAtivoId.Value, false, false, false, null);
        }

        var topico = await context.Topicos
            .AsNoTracking()
            .Where(t => t.Id == topicoId
                && t.Materia.ConcursoId == concursoAtivoId.Value
                && t.Materia.Concurso.UsuarioId == usuarioId)
            .Select(t => new
            {
                t.Id,
                PossuiSubtopicos = t.Subtopicos.Any()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (topico is null)
        {
            return new ContextoEdicaoSessao(concursoAtivoId.Value, true, false, false, null);
        }

        MaterialProgressoBruto? material = null;
        if (materialEstudoId.HasValue)
        {
            material = await context.MateriaisEstudo
                .AsNoTracking()
                .Where(m => m.Id == materialEstudoId.Value
                    && m.TopicoId == topicoId
                    && m.Topico.Materia.ConcursoId == concursoAtivoId.Value
                    && m.Topico.Materia.Concurso.UsuarioId == usuarioId)
                .Select(m => new MaterialProgressoBruto(
                    m.Id,
                    m.TopicoId,
                    m.Tipo,
                    m.Nome,
                    m.TotalUnidades,
                    m.UrlExterna,
                    m.Ordem))
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new ContextoEdicaoSessao(
            concursoAtivoId.Value,
            SessaoEncontrada: true,
            TopicoEncontrado: true,
            TopicoPossuiSubtopicos: topico.PossuiSubtopicos,
            Material: material);
    }

    public async Task<bool> AtualizarSessaoAsync(
        string usuarioId,
        int sessaoId,
        int topicoId,
        int? materialEstudoId,
        DadosSessaoValidados dados,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var sessao = await context.SessoesEstudo
            .FirstOrDefaultAsync(
                s => s.Id == sessaoId
                    && s.Concurso.UsuarioId == usuarioId
                    && s.Concurso.Ativo,
                cancellationToken);

        if (sessao is null)
        {
            return false;
        }

        sessao.TopicoId = topicoId;
        sessao.MaterialEstudoId = materialEstudoId;
        sessao.TipoAtividade = dados.TipoAtividade;
        sessao.DataSessao = dados.DataSessao;
        sessao.DuracaoMinutos = dados.DuracaoMinutos;
        sessao.PaginaInicial = dados.PaginaInicial;
        sessao.PaginaFinal = dados.PaginaFinal;
        sessao.QuestoesFeitas = dados.QuestoesFeitas;
        sessao.QuestoesAcertadas = dados.QuestoesAcertadas;
        sessao.AtualizadoEmUtc = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ExcluirSessaoAsync(
        string usuarioId,
        int sessaoId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var removidas = await context.SessoesEstudo
            .Where(s => s.Id == sessaoId
                && s.Concurso.UsuarioId == usuarioId
                && s.Concurso.Ativo)
            .ExecuteDeleteAsync(cancellationToken);

        return removidas > 0;
    }

    private static string EscaparLike(string termo) =>
        termo
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_")
            .Replace("[", "\\[");
}
