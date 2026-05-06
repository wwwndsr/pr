using MailKit.Net.Smtp;
using MailKit.Net.Imap;
using MailKit.Net.Pop3;
using MimeKit;
using MailKit;
using MailKit.Security;

public class EmailService
{
    private readonly string _host = "mail-green";

    private const int SmtpPort = 3025;
    private const int ImapPort = 3143;
    private const int Pop3Port = 3110;

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var email = new MimeMessage();
        email.From.Add(new MailboxAddress("Tasks", "test@task.com"));
        email.To.Add(MailboxAddress.Parse(to));
        email.Subject = subject;
        email.Body = new TextPart("plain") { Text = body };

        using var smtp = new SmtpClient();
        smtp.ServerCertificateValidationCallback = (s, c, h, e) => true;

        await smtp.ConnectAsync(_host, SmtpPort, SecureSocketOptions.None);
        // GreenMail автоматически создаст пользователя при первой попытке
        await smtp.AuthenticateAsync("test@task.com", "test");
        await smtp.SendAsync(email);
        await smtp.DisconnectAsync(true);
    }

    public async Task<int> GetMessageCountImapAsync()
    {
        try
        {
            using var client = new ImapClient();
            client.ServerCertificateValidationCallback = (s, c, h, e) => true;

            await client.ConnectAsync(_host, ImapPort, SecureSocketOptions.None);
            await client.AuthenticateAsync("test@task.com", "test");

            var inbox = client.Inbox;
            await inbox.OpenAsync(FolderAccess.ReadOnly);
            int count = inbox.Count;

            await client.DisconnectAsync(true);
            return count;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"!!! ОШИБКА IMAP: {ex.Message}");
            throw;
        }
    }

    public async Task<string> GetLastMessageSubjectPop3Async()
    {
        using var client = new Pop3Client();
        client.ServerCertificateValidationCallback = (s, c, h, e) => true;

        await client.ConnectAsync(_host, Pop3Port, SecureSocketOptions.None);
        await client.AuthenticateAsync("test@task.com", "test");

        int count = client.Count;
        string subject = "Писем нет";

        if (count > 0)
        {
            var message = await client.GetMessageAsync(count - 1);
            subject = message.Subject;
        }

        await client.DisconnectAsync(true);
        return subject;
    }
}