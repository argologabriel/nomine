using Microsoft.AspNetCore.Identity;
using Nomine.Web.Data.Entities;

namespace Nomine.Web.Infrastructure.Email;

public sealed class EmailSenderDev(ILogger<EmailSenderDev> logger) : IEmailSender<Usuario>
{
    public Task SendConfirmationLinkAsync(Usuario user, string email, string confirmationLink)
    {
        logger.LogInformation(
            "[EMAIL DEV] Confirmação de conta para {Email}: {Link}",
            email,
            confirmationLink);

        return Task.CompletedTask;
    }

    public Task SendPasswordResetLinkAsync(Usuario user, string email, string resetLink)
    {
        logger.LogWarning(
            "[EMAIL DEV] Recuperação de senha para {Email} ({Nome}): {Link}",
            email,
            user.Nome,
            resetLink);

        return Task.CompletedTask;
    }

    public Task SendPasswordResetCodeAsync(Usuario user, string email, string resetCode)
    {
        logger.LogWarning(
            "[EMAIL DEV] Código de recuperação de senha para {Email}: {Codigo}",
            email,
            resetCode);

        return Task.CompletedTask;
    }
}
