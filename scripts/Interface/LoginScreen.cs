using ArpgBase.Accounts;
using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class LoginScreen : Control
{
    private const int VersionLabelMargin = 12;
    private const float SignInProgress = 0.35f;
    private const float SavesProgress = 0.75f;

    private static readonly Color ErrorColor = new(1f, 0.6f, 0.45f);
    private static readonly Color AcceptedColor = new(0.55f, 0.9f, 0.58f);
    private static readonly Color HintColor = InterfacePalette.Muted;
    private static readonly Color ProgressColor = InterfacePalette.Frost;

    [Export] private LineEdit _nameField = null!;
    [Export] private LineEdit _passwordField = null!;
    [Export] private LineEdit _serverField = null!;
    [Export] private CheckBox _rememberBox = null!;
    [Export] private Button _continueButton = null!;
    [Export] private Button _signInButton = null!;
    [Export] private Button _registerButton = null!;
    [Export] private Button _offlineButton = null!;
    [Export] private Button _quitButton = null!;
    [Export] private Label _statusLabel = null!;
    [Export] private Label _passwordHint = null!;
    [Export] private PortalRing _ring = null!;

    private bool _isBusy;

    public override void _Ready()
    {
        GameSettings.Apply();
        _nameField.Text = OnlineSettings.AccountName;
        _serverField.Text = OnlineSettings.ServerAddress;
        _rememberBox.ButtonPressed = OnlineSettings.Token is not null;
        _nameField.TextSubmitted += _ => _passwordField.GrabFocus();
        _passwordField.TextChanged += ShowPasswordHint;
        _passwordField.TextSubmitted += _ => SignIn();
        _continueButton.Pressed += ContinueSession;
        _signInButton.Pressed += SignIn;
        _registerButton.Pressed += Register;
        _offlineButton.Pressed += () => GameSession.PlayOffline(GetTree());
        _quitButton.Pressed += () => GetTree().Quit();
        ShowError(GameSession.LoginNotice ?? string.Empty);
        ShowPasswordHint(_passwordField.Text);
        ShowContinueButton();
        AddChild(CreateVersionLabel());
        AddChild(LanguagePicker.CreateForScreen(GetTree(), GameSession.LoginScenePath));
        FocusFirstEmptyField();
    }

    private static Label CreateVersionLabel()
    {
        var versionLabel = new Label { Text = GameVersion.Describe(), Modulate = new Color(1f, 1f, 1f, 0.6f) };
        versionLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.Minsize, VersionLabelMargin);
        return versionLabel;
    }

    private void ShowContinueButton()
    {
        _continueButton.Visible = OnlineSettings.Token is not null;
        _continueButton.Text = Localize($"Continuar como {OnlineSettings.AccountName}");
    }

    private void FocusFirstEmptyField()
    {
        if (_continueButton.Visible)
        {
            _continueButton.GrabFocus();
            return;
        }

        var firstField = _nameField.Text.Length == 0 ? _nameField : _passwordField;
        firstField.GrabFocus();
    }

    private void SignIn()
    {
        EnterWithCredentials((api, credentials) => api.SignInAsync(credentials), Localize("Entrando..."));
    }

    private void Register()
    {
        if (_isBusy || !MeetsRegistrationRules())
        {
            return;
        }

        EnterWithCredentials((api, credentials) => api.RegisterAsync(credentials), Localize("Criando a conta..."));
    }

    private async void EnterWithCredentials(
        Func<AccountApi, Credentials, Task<ApiResult<SignedInAccount>>> requestSession, string progressText)
    {
        var credentials = new Credentials(_nameField.Text.Trim(), _passwordField.Text);
        if (_isBusy || !HasCredentials(credentials) || FindApi() is not { } api)
        {
            return;
        }

        ShowProgress(progressText, SignInProgress);
        var result = await requestSession(api, credentials);
        if (result.Content is not { } session)
        {
            ShowFailure(result.Failure!);
            return;
        }

        _passwordField.Clear();
        ShowPasswordHint(string.Empty);
        api.UseToken(session.Token);
        OnlineSettings.Remember(
            _serverField.Text.Trim(), session.Account.Name, _rememberBox.ButtonPressed ? session.Token : null);
        await OpenAccountAsync(api, session.Account.Name);
    }

    private async void ContinueSession()
    {
        if (_isBusy || OnlineSettings.Token is not { } token || FindApi() is not { } api)
        {
            return;
        }

        ShowProgress(Localize("Entrando..."), SignInProgress);
        api.UseToken(token);
        await OpenAccountAsync(api, OnlineSettings.AccountName);
    }

    private async Task OpenAccountAsync(AccountApi api, string accountName)
    {
        ShowProgress(Localize("Carregando os personagens..."), SavesProgress);
        var result = await api.LoadSavesAsync();
        if (result.Content is not { } snapshot)
        {
            ShowFailure(result.Failure!);
            return;
        }

        GameSession.PlayOnline(GetTree(), new OnlineLink(api, accountName, new OnlineSaveStore(snapshot)));
    }

    private bool HasCredentials(Credentials credentials)
    {
        if (credentials.Name.Length == 0)
        {
            ShowError(Localize("Digite o nome da conta."));
            _nameField.GrabFocus();
            return false;
        }

        if (credentials.Password.Length == 0)
        {
            ShowError(Localize("Digite a senha."));
            _passwordField.GrabFocus();
            return false;
        }

        return true;
    }

    private bool MeetsRegistrationRules()
    {
        if (CredentialRules.FindNameProblem(_nameField.Text.Trim()) is { } nameProblem)
        {
            ShowError(nameProblem);
            _nameField.GrabFocus();
            return false;
        }

        if (CredentialRules.FindPasswordProblem(_passwordField.Text) is { } passwordProblem)
        {
            ShowError(passwordProblem);
            _passwordField.GrabFocus();
            return false;
        }

        return true;
    }

    private void ShowPasswordHint(string password)
    {
        const int minimumLength = CredentialRules.MinimumPasswordLength;
        var (hint, color) = password.Length switch
        {
            0 => (Localize($"Para criar conta, a senha precisa de {minimumLength} caracteres ou mais."), HintColor),
            < minimumLength => (Localize($"Senha com {password.Length} de {minimumLength} caracteres"), ErrorColor),
            _ => (Localize("A senha já tem o tamanho certo"), AcceptedColor)
        };
        ShowText(_passwordHint, hint, color);
    }

    private AccountApi? FindApi()
    {
        var api = AccountApi.Connect(_serverField.Text);
        if (api is null)
        {
            ShowError(Localize("O endereço do servidor não é válido."));
        }

        return api;
    }

    private void ShowFailure(ApiFailure failure)
    {
        if (failure.Kind == ApiFailureKind.SignedOut)
        {
            OnlineSettings.ForgetToken();
        }

        ChangeBusy(false);
        _ring.Progress = 1f;
        ShowContinueButton();
        ShowError(failure.Message);
    }

    private void ShowProgress(string text, float progress)
    {
        ChangeBusy(true);
        _ring.Progress = progress;
        ShowText(_statusLabel, text, ProgressColor);
    }

    private void ShowError(string text) => ShowText(_statusLabel, text, ErrorColor);

    private static void ShowText(Label label, string text, Color color)
    {
        label.Text = text;
        label.AddThemeColorOverride("font_color", color);
    }

    private void ChangeBusy(bool isBusy)
    {
        _isBusy = isBusy;
        foreach (var button in new[] { _continueButton, _signInButton, _registerButton, _offlineButton })
        {
            button.Disabled = isBusy;
        }

        foreach (var field in new[] { _nameField, _passwordField, _serverField })
        {
            field.Editable = !isBusy;
        }
    }
}
