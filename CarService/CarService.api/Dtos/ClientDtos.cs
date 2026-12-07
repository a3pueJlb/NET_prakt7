namespace CarService.Api.Dtos;

public record ClientListItemDto(
    int Id,
    string FullName,
    string Phone,
    string? Email,
    int WorkOrdersCount);