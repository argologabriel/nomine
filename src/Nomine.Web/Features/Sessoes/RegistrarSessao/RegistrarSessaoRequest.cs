using System.ComponentModel.DataAnnotations;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Sessoes.RegistrarSessao;

public sealed class RegistrarSessaoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma matéria válida.")]
    public int MateriaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um tópico folha válido.")]
    public int TopicoId { get; set; }

    public int? MaterialEstudoId { get; set; }

    [Required(ErrorMessage = "Selecione o tipo de atividade.")]
    public TipoAtividadeEstudo TipoAtividade { get; set; } = TipoAtividadeEstudo.Teoria;

    [Required(ErrorMessage = "Informe a data da sessão.")]
    public DateOnly DataSessao { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Range(1, 1440, ErrorMessage = "Informe o tempo gasto em minutos (entre 1 e 1440).")]
    public int DuracaoMinutos { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "A página/aula inicial não pode ser negativa.")]
    public int? PaginaInicial { get; set; }

    [Range(1, 100000, ErrorMessage = "A página/aula final deve ser maior que zero.")]
    public int? PaginaFinal { get; set; }

    [Range(1, 100000, ErrorMessage = "Informe a quantidade de questões feitas (maior que zero).")]
    public int? QuestoesFeitas { get; set; }

    [Range(0, 100000, ErrorMessage = "A quantidade de acertos não pode ser negativa.")]
    public int? QuestoesAcertadas { get; set; }

    public int? BlocoCicloIdParaConcluir { get; set; }

    public bool ConcluirBlocoCiclo { get; set; }
}
