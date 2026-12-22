using PharmaCare.API.DTOs.Suppliers;

namespace PharmaCare.API.Interfaces;

public interface ISupplierService
{
    Task<IReadOnlyList<SupplierResponse>> GetAllAsync(bool? activeOnly, CancellationToken cancellationToken);
    Task<SupplierResponse> GetByIdAsync(int supplierId, CancellationToken cancellationToken);
    Task<SupplierResponse> CreateAsync(SaveSupplierRequest request, CancellationToken cancellationToken);
    Task<SupplierResponse> UpdateAsync(int supplierId, SaveSupplierRequest request, CancellationToken cancellationToken);
    Task SetActiveAsync(int supplierId, bool isActive, CancellationToken cancellationToken);
    Task DeleteAsync(int supplierId, CancellationToken cancellationToken);
}
