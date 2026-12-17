using System.ComponentModel.DataAnnotations;

namespace ShopEase.Models;

/// <summary>Admin operations (addProduct, updateProductStock, deleteProduct, updateOrderStatus)
/// are implemented in Services/AdminService.cs and exposed by the Admin area controllers.</summary>
public class Admin : User
{
    [Required, MaxLength(30)] public string EmployeeCode { get; set; } = "";
}
