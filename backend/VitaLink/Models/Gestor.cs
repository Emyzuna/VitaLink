using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VitaLink.Models;

public partial class Gestor
{
    [Key]
    public int IdGestor { get; set; }

    public int IdUniPresente { get; set; }

    public string NomeGestor { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string SenhaHash { get; set; } = null!;

    public string Perfil { get; set; } = null!;

    public virtual ICollection<Historico> Historicos { get; set; } = new List<Historico>();

    public virtual UnidadeSaude IdUniPresenteNavigation { get; set; } = null!;
}
