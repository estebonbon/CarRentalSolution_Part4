namespace CarRental.ViewModels
{
    /// <summary>
    /// Interface for my own email service
    /// </summary>
    public interface IMyEmailSender
    {
        Task SendOneAsync(string name, string email, string subject, string htmlMessage); //Send an email while specifying there name
        Task SendToManyAsync(EmailMessage emailMessage); //Means a collection of recipients, a subject, the content

        //noth methods happen asyncly
    }
}
