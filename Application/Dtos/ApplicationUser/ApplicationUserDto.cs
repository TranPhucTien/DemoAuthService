namespace Application.Dtos.ApplicationUser;

public record class ApplicationUserDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public string? Email { get; set; }

    public IEnumerable<string> Roles { get; set; } = new List<string>();

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

}