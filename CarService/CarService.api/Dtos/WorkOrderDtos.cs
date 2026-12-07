using System.ComponentModel.DataAnnotations;
using CarService.DAL.Entities;

namespace CarService.Api.Dtos;

public record WorkOrderListItemDto(
    int Id,
    string ClientName,
    string CarModel,
    string PlateNumber,
    DateTime CreatedAt,
    WorkOrderStatus Status,
    int ServicesCount,
    decimal TotalAmount);

public record WorkOrderLineDto(
    int Id,
    int ServiceId,
    string ServiceCode,
    string ServiceName,
    decimal Price,
    string? Comment);

public record WorkOrderDetailsDto(
    int Id,
    int ClientId,
    string ClientName,
    string CarModel,
    string PlateNumber,
    DateTime CreatedAt,
    WorkOrderStatus Status,
    List<WorkOrderLineDto> Services,
    decimal TotalAmount);

public class WorkOrderQuery : PageQuery
{
    public int? ClientId { get; set; }

    public WorkOrderStatus? Status { get; set; }

    [StringLength(20)]
    public string? PlateNumber { get; set; }

    public bool Desc { get; set; } = true;
}

public record CreateWorkOrderDto(
    [Range(1, int.MaxValue)] int? ClientId,
    [Required, StringLength(100, MinimumLength = 2)] string CarModel,
    [Required, RegularExpression(@"^[A-ZА-ЯІЇЄ]{2}\d{4}[A-ZА-ЯІЇЄ]{2}$",
        ErrorMessage = "Держномер має відповідати шаблону АА1234ВВ")]
    string PlateNumber);

public record AddWorkOrderLineDto(
    [Range(1, int.MaxValue)] int ServiceId,
    [StringLength(500)] string? Comment);

public record UpdateWorkOrderLineDto(
    [StringLength(500)] string? Comment);