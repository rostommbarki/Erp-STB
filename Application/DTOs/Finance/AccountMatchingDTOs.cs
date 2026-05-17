namespace ERP_Platform_API.Application.DTOs.Finance
{
    public class CreateMatchingDTO
    {
        public int AccountId { get; set; }

        // The line IDs to match together — must balance
        public List<int> LineIds { get; set; } = [];
    }

    public class MatchingFilterDTO
    {
        public int? AccountId { get; set; }
        public bool? IsReversed { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}