namespace CRUD1.DTOs;

public record InventoryEntryDto(int Id, int UserId, int ItemId, string ItemName, int Quantity, int ClickValue, int Price, int MaxQuantity);
