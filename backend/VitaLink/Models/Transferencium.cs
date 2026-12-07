using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VitaLink.Models;

public partial class Transferencium
{
    [Key]
    public int IdTransferencia { get; set; }

    public int IdUpa { get; set; }

    public int? IdLeito { get; set; }

    public string Iniciais { get; set; } = null!;

    public int Idade { get; set; }

    public string Especialidade { get; set; } = null!;

    public int Saturacao { get; set; }

    public int FreqCardiaca { get; set; }

    public int Pressao { get; set; }

    public int Score { get; set; }

    public string Risco { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime CriadoEm { get; set; }

    public virtual ICollection<Historico> Historicos { get; set; } = new List<Historico>();

    public virtual Leito? IdLeitoNavigation { get; set; }

    public virtual UnidadeSaude IdUpaNavigation { get; set; } = null!;
}
