using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VitaLink.Models;

public partial class UnidadeSaude
{
    [Key]
    public int IdUnidade { get; set; }

    public string NomeUnidade { get; set; } = null!;

    public string Tipo { get; set; } = null!;

    public string Cidade { get; set; } = null!;

    public virtual ICollection<Gestor> Gestors { get; set; } = new List<Gestor>();

    public virtual ICollection<Leito> Leitos { get; set; } = new List<Leito>();

    public virtual ICollection<Transferencium> Transferencia { get; set; } = new List<Transferencium>();
}
