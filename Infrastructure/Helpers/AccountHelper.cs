using ERP_Platform_API.Application.DTOs.Finance;

namespace ERP_Platform_API.Infrastructure.Helpers
{
    public class AccountHelper()
    {
        public static List<AccountTreeDTO> BuildTree(
            ILookup<int?, AccountFlatDTO> lookup,
            int? parentId)
        {
            return lookup[parentId].Select(a => new AccountTreeDTO
            {
                Id = a.Id,
                Code = a.Code,
                Label = a.Label,
                Class = a.Class,
                Type = a.Type,
                Nature = a.Nature,
                IsLeaf = a.IsLeaf,
                IsActive = a.IsActive,
                Children = BuildTree(lookup, a.Id)
            }).ToList();
        }
    }
}