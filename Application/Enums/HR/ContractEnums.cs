namespace ERP_Platform_API.Application.Enums.HR
{
    /// <summary>
    /// Statut du cycle de vie d'un contrat.
    /// </summary>
    public enum ContractStatus
    {
        Active = 1,
        Expired = 2,
        Terminated = 3,
        Renewed = 4,
        Suspended = 5
    }

    /// <summary>
    /// Type d'avenant au contrat.
    /// </summary>
    public enum AmendmentType
    {
        SalaryChange = 1,
        PositionChange = 2,
        Extension = 3,
        ScheduleChange = 4,
        Other = 5
    }
}
