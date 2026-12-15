using System;
using System.IO;
using System.Text;
using System.Web.Hosting;

namespace WebMVC_CoffeeShopSystem.Utilities
{
    /// <summary>
    /// Outgoing e-mails that carry one-time links. There is no working SMTP account yet, so every message is
    /// appended to App_Data/outbox/mail.log (git-ignored, local only) where a developer or a test can read it.
    /// When SMTP is set up, send through SendMailKit here as well.
    /// </summary>
    public static class MailOutbox
    {
        private static readonly object Gate = new object();

        public static string LogPath => Path.Combine(HostingEnvironment.MapPath("~/App_Data") ?? AppDomain.CurrentDomain.BaseDirectory, "outbox", "mail.log");

        public static void Send(string to, string subject, string body)
        {
            string path = LogPath;
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var sb = new StringBuilder();
                sb.AppendLine("----- " + DateTime.UtcNow.ToString("o"));
                sb.AppendLine("To: " + to);
                sb.AppendLine("Subject: " + subject);
                sb.AppendLine(body);
                File.AppendAllText(path, sb.ToString(), Encoding.UTF8);
            }
        }
    }
}
