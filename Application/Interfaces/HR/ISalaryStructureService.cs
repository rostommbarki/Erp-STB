using ERP_Platform_API.Application.DTOs.HR.Salary;

namespace ERP_Platform_API.Application.Interfaces.HR
{
    public interface ISalaryStructureService
    {
        // ── Structures ───────────────────────────────────────────────────
        Task<object> CreateStructureAsync(SalaryStructureCreateDTO dto);
        Task<IEnumerable<SalaryStructureResponseDTO>> GetAllStructuresAsync();
        Task<SalaryStructureResponseDTO> GetStructureByIdAsync(int id);
        Task<object> UpdateStructureAsync(int id, SalaryStructureUpdateDTO dto);
        Task<object> DeleteStructureAsync(int id);

        // ── Components ───────────────────────────────────────────────────
        Task<object> AddComponentAsync(int structureId, SalaryComponentCreateDTO dto);
        Task<object> UpdateComponentAsync(int structureId, int componentId, SalaryComponentUpdateDTO dto);
        Task<object> DeleteComponentAsync(int structureId, int componentId);

        // ── Simulation ───────────────────────────────────────────────────
        Task<SalarySimulationResponseDTO> SimulateSalaryAsync(int structureId, decimal baseSalary);
    }
}
