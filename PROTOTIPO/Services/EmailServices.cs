using System.Net;
using System.Net.Mail;

namespace PROTOTIPO.Services
{
    public class EmailServices
    {
        private readonly string _host = "smtp.gmail.com";
        private readonly int _port = 587;
        private readonly string _user = "wilfridoantoniorojasmota@gmail.com";
        private readonly string _pass = "kewu kpti hmwc wdkf";

        public async Task SendEmailAsync(string to, string subject, string htmlBody)
        {
            using var client = new SmtpClient(_host, _port)
            {
                Credentials = new NetworkCredential(_user, _pass),
                EnableSsl = true
            };

            var mail = new MailMessage
            {
                From = new MailAddress(_user, "Condominio Los Almendros"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };

            mail.To.Add(to);

            await client.SendMailAsync(mail);
        }
    }
}