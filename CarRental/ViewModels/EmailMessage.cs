namespace CarRental.ViewModels
{
    public class EmailMessage
    {
        public List<EmailAddress> ToAddresses { get; set; } = []; //Collection of email address, this will let you send one message too many
        public string Subject { get; set; } = "";
        public string Content { get; set; } = ""; //The body og the email
    }
}
