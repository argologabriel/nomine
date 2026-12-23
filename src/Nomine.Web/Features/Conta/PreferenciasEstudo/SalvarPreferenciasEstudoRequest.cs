using System.ComponentModel.DataAnnotations;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Features.Conta.PreferenciasEstudo;

public sealed class SalvarPreferenciasEstudoRequest
{
    [Required(ErrorMessage = "Informe a meta padrão de taxa de acerto.")]
    [Range(1, 100, ErrorMessage = "A meta de taxa de acerto deve estar entre 1% e 100%.")]
    public decimal MetaTaxaAcerto { get; set; } = PreferenciaEstudo.MetaTaxaAcertoInicial;

    [Required(ErrorMessage = "Selecione o modo de disponibilidade semanal.")]
    public ModoDisponibilidadeSemanal ModoDisponibilidade { get; set; } = ModoDisponibilidadeSemanal.TotalSemanal;

    [Range(0, 168, ErrorMessage = "O total semanal deve estar entre 0 e 168 horas.")]
    public decimal HorasSemanaisTotais { get; set; }

    [Range(0, 24, ErrorMessage = "As horas de segunda-feira devem estar entre 0 e 24.")]
    public decimal HorasSegunda { get; set; }

    [Range(0, 24, ErrorMessage = "As horas de terça-feira devem estar entre 0 e 24.")]
    public decimal HorasTerca { get; set; }

    [Range(0, 24, ErrorMessage = "As horas de quarta-feira devem estar entre 0 e 24.")]
    public decimal HorasQuarta { get; set; }

    [Range(0, 24, ErrorMessage = "As horas de quinta-feira devem estar entre 0 e 24.")]
    public decimal HorasQuinta { get; set; }

    [Range(0, 24, ErrorMessage = "As horas de sexta-feira devem estar entre 0 e 24.")]
    public decimal HorasSexta { get; set; }

    [Range(0, 24, ErrorMessage = "As horas de sábado devem estar entre 0 e 24.")]
    public decimal HorasSabado { get; set; }

    [Range(0, 24, ErrorMessage = "As horas de domingo devem estar entre 0 e 24.")]
    public decimal HorasDomingo { get; set; }
}
