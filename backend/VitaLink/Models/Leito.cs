using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VitaLink.Models;

public partial class Leito
{
    [Key]
    public int IdLeito { get; set; }

    public int IdHospital { get; set; }

    public string Especialidade { get; set; } = null!;

    public int Total { get; set; }

    public int Disponiveis { get; set; }

    public virtual UnidadeSaude IdHospitalNavigation { get; set; } = null!;

    public virtual ICollection<Transferencium> Transferencia { get; set; } = new List<Transferencium>();
}
