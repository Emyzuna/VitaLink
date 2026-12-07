using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VitaLink.Models;

public partial class Historico
{
    [Key]
    public int IdHistorico { get; set; }

    public int IdTransferencia { get; set; }

    public int IdGestor { get; set; }

    public string? StatusAntigo { get; set; }

    public string StatusNovo { get; set; } = null!;

    public DateTime DataHora { get; set; }

    public virtual Gestor IdGestorNavigation { get; set; } = null!;

    public virtual Transferencium IdTransferenciaNavigation { get; set; } = null!;
}
