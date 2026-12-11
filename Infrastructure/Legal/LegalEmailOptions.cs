namespace REAL_ESTATE_CLEAN.Infrastructure.Legal;

public sealed class LegalEmailOptions
{
    public bool Enabled { get; set; } = false;
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "Estarelq";

    public bool IsReady =>
        Enabled &&
        !string.IsNullOrWhiteSpace(Host) &&
        Port == 587 &&
        !string.IsNullOrWhiteSpace(Username) &&
        !string.IsNullOrWhiteSpace(Password) &&
        !string.IsNullOrWhiteSpace(FromAddress) &&
        System.Net.Mail.MailAddress.TryCreate(
            FromAddress, out var sender) &&
        sender.Address == FromAddress &&
        !FromName.Any(char.IsControl) &&
        !Host.Any(char.IsWhiteSpace) &&
        !Host.Any(char.IsControl);
}
