using System.ComponentModel.DataAnnotations;

namespace CarService.Api.Dtos;

public record UserListItemDto(
    int Id,
    string Email,
    string Role,
    bool IsActive,
    DateTime CreatedAt);

public record ChangeRoleDto(
    [Required, RegularExpression("^(Admin|Staff|Customer)$", ErrorMessage = "Роль має бути: Admin, Staff або Customer")]
    string Role);