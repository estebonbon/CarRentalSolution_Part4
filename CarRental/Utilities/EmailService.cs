using CarRental.ViewModels;
using MailKit;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Identity.UI.Services;
using MimeKit;
using MimeKit.Text;

namespace CarRental.Utilities
{
    public class EmailSender : IEmailSender
    {
        private readonly IEmailConfiguration _emailConfiguration; //Configuration properties that we defined earlier
        private readonly ILogger<EmailSender> _logger; //Catch Any errors when sending an email

        public EmailSender(IEmailConfiguration emailConfiguration, ILogger<EmailSender> logger)
        {
            _emailConfiguration = emailConfiguration;
            _logger = logger;
        }
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var message = new MimeMessage(); //This represents the email message itself
            message.To.Add(new MailboxAddress(email, email)); //The display name and the email address
            //message.From.Add(new MailboxAddress(_emailConfiguration.SmtpFromName, _emailConfiguration.SmtpUsername));
            message.From.Add(new MailboxAddress(_emailConfiguration.SmtpFromName, _emailConfiguration.SmtpUsername));

            message.Subject = subject;
            //We will say we are sending HTML. But there are options for plaintext etc. 
            message.Body = new TextPart(TextFormat.Html) // where the content is stored
            {
                Text = htmlMessage
            };

            await SendEmailMessageAsync(message);

        }

        /// <summary>
        /// Sends the MimeMessage
        /// </summary>
        /// <param name="theMessage">The MimeMessage</param>
        /// <returns></returns>
        public async Task SendEmailMessageAsync(MimeMessage theMessage) //this is acutally responsible for sending the message
        {
            try
            {
                //Be careful that the SmtpClient class is the one from Mailkit not the framework!
                using var emailClient = new SmtpClient();
                //The last parameter here is to use SSL 
                emailClient.Connect(_emailConfiguration.SmtpServer, _emailConfiguration.SmtpPort, false); //establishing the connection with the email server

                //Remove any OAuth functionality as we won't be using it. 
                emailClient.AuthenticationMechanisms.Remove("XOAUTH2");

                emailClient.Authenticate(_emailConfiguration.SmtpUsername, _emailConfiguration.SmtpPassword);

                await emailClient.SendAsync(theMessage); //This here send the message

                emailClient.Disconnect(true); //Then we can disconnect from the server
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.GetBaseException().Message);
            }
        }
        //public Task SendEmailAsync(string email, string subject, string htmlMessage)
        //{
        //    throw new NotImplementedException();
        //}
    }
}
