namespace ERP_Platform_API.Application.Enums.HR
{
    /// <summary>
    /// Statut d'activité de l'employé dans l'entreprise.
    /// </summary>
    public enum EmploymentStatus
    {
        Active = 1,       // En activité
        Suspended = 2,    // Mis en disponibilité
        Resigned = 3,     // Démissionné
        Terminated = 4,   // Licencié
        Retired = 5       // Retraité
    }
}
