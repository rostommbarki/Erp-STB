// Application/DTOs/Finance/JournalEntryDTOs.cs
using ERP_Platform_API.Application.Enums.Finance;

namespace ERP_Platform_API.Application.DTOs.Finance
{
    // Create
    public class CreateJournalEntryDTO
    {
        public string Description { get; set; } = string.Empty;
        public DateTime EntryDate { get; set; }
        public JournalType JournalType { get; set; }
        public List<CreateJournalEntryLineDTO> Lines { get; set; } = [];
    }

    public class CreateJournalEntryLineDTO
    {
        public int AccountId { get; set; }
        public decimal Debit { get; set; } = 0;
        public decimal Credit { get; set; } = 0;
        public string? Description { get; set; }
    }

    // Update
    // Only draft entries can be updated
    public class UpdateJournalEntryDTO
    {
        public string? Reference { get; set; }
        public string? Description { get; set; }
        public DateTime? EntryDate { get; set; }
        public JournalType? JournalType { get; set; }

        // When provided, replaces ALL existing lines
        public List<CreateJournalEntryLineDTO>? Lines { get; set; }
    }

    // Filters for Get all method
    public class JournalEntryFilterDTO
    {
        public JournalType? JournalType { get; set; }
        public JournalEntryStatus? Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int? AccountId { get; set; } // filter by account involved
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}