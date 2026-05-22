using System;
using System.Collections.Generic;

namespace PROTOTIPO.Models;

public partial class Aviso
{
    public int IdAviso { get; set; }

    public string? Titulo { get; set; }

    public string? Contenido { get; set; }

    public DateTime? FechaPublicacion { get; set; }

    public int? IdCondominio { get; set; }

    public virtual Condominio? IdCondominioNavigation { get; set; }
}
