using System.ComponentModel.DataAnnotations;

namespace Web.Contracts;

public sealed class ProductModel
{
    public string Id { get; set; } = "";

    [Required(ErrorMessage = "Артикул обов'язковий.")]
    [StringLength(50, ErrorMessage = "Артикул — до 50 символів.")]
    public string Sku { get; set; } = "";

    [Required(ErrorMessage = "Назва обов'язкова.")]
    [StringLength(200, ErrorMessage = "Назва — до 200 символів.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Категорія обов'язкова.")]
    public string Category { get; set; } = "";

    [Required(ErrorMessage = "Одиниця виміру обов'язкова.")]
    [StringLength(20, ErrorMessage = "Одиниця виміру — до 20 символів.")]
    public string Unit { get; set; } = "";

    [Range(0, 1_000_000, ErrorMessage = "Кількість має бути від 0 до 1 000 000.")]
    public int Quantity { get; set; }

    [StringLength(200, ErrorMessage = "Примітка — до 200 символів.")]
    public string? Note { get; set; }
}
