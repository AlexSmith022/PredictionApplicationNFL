namespace NFLPredictions.Data
{
    /// <summary>Defines the role names shared by Identity and MVC authorization.</summary>
    public static class ApplicationRoles
    {
        /// <summary>The role assigned to a newly registered account.</summary>
        public const string User = "User";
        /// <summary>The role permitted to import and manage NFL data.</summary>
        public const string Admin = "Admin";
    }
}
