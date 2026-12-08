
using System.ComponentModel.DataAnnotations;

namespace SIGEVA_Web.Models;

// HU-CATE-002: Modelo de categorías
public class CategoriaModel
{
    public int IdCategoria { get; set; }

    public string Nombre { get; set; } = "";

    public string? Descripcion { get; set; }

    public bool Estado { get; set; }

    public DateTime FechaRegistro { get; set; }
}

// HU-CATE-002: Consulta y búsqueda
public class CategoriaFiltroModel
{
    public string Busqueda { get; set; } = "";

    public List<CategoriaModel> Categorias { get; set; } = new();
}

// HU-CATE-001: Registrar categoría
public class CategoriaRegistroModel
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100)]
    public string Nombre { get; set; } = "";

    [StringLength(300)]
    public string? Descripcion { get; set; }
}

// HU-CATE-003: Actualizar categoría
public class CategoriaEditarModel
{
    public int IdCategoria { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(
        100,
        ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    public string Nombre { get; set; } = "";

    [StringLength(
        300,
        ErrorMessage = "La descripción no puede superar los 300 caracteres.")]
    public string? Descripcion { get; set; }
}
