using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Util.Store;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Windows;

namespace MailSender.wpf
{
	/// <summary>
	/// Interaction logic for MainWindow.xaml
	/// </summary>
	public partial class MainWindow : Window
	{
		public MainWindow()
		{
			InitializeComponent();
		}
		private async Task<SaslMechanismOAuthBearer> Authenticate()
		{
			const string GMailAccount = "me@gmail.com";

			var clientSecrets = new ClientSecrets
			{
				ClientId = "XXX.apps.googleusercontent.com",
				ClientSecret = "XXX"
			};

			var codeFlow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
			{
				// Cache tokens in ~/.local/share/google-filedatastore/CredentialCacheFolder on Linux/Mac
				DataStore = new FileDataStore("CredentialCacheFolder", false),
				Scopes = new[] { "https://mail.google.com/" },
				ClientSecrets = clientSecrets,
				LoginHint = GMailAccount
			});

			// Note: For a web app, you'll want to use AuthorizationCodeWebApp instead.
			var codeReceiver = new LocalServerCodeReceiver();
			var authCode = new AuthorizationCodeInstalledApp(codeFlow, codeReceiver);

			var credential = await authCode.AuthorizeAsync(GMailAccount, CancellationToken.None);

			if (credential.Token.IsStale)
				await credential.RefreshTokenAsync(CancellationToken.None);

			return new SaslMechanismOAuthBearer(credential.UserId, credential.Token.AccessToken);
		}
		private async void Button_Click(object sender, RoutedEventArgs e)
		{
			var message = new MimeMessage();
			message.From.Add(new MailboxAddress(TxbUserName.Text, TxbUserName.Text));
			message.To.Add(new MailboxAddress(TxbReceiver.Text, TxbReceiver.Text));
			message.Subject = TxbSubject.Text;

			message.Body = new TextPart("plain")
			{
				Text = TxbContent.Text
			};

			using (var client = new SmtpClient())
			{
				client.Connect("smtp.gmail.com", 587, false);

				// Note: only needed if the SMTP server requires authentication
				//Deprecated
				//client.Authenticate(TxbUserName.Text, TxbPassword.Text);
				var auth = await Authenticate();
				await client.AuthenticateAsync(auth);

				client.Send(message);
				client.Disconnect(true);
			}
		}
	}
}