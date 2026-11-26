using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴 요청 전달과 처리 상태 표시
/// </summary>
[DisallowMultipleComponent]
public class MainMenuView : MonoBehaviour
{
    [Header("----- 메인 메뉴 -----")]
    [SerializeField] Button _startButton;
    [SerializeField] Button _continueButton;
    [SerializeField] Button _logoutButton;
    [SerializeField] TMP_Text _statusText;

    Func<Task<string>> _requestStart;
    Func<Task<string>> _requestContinue;
    Func<Task<string>> _requestLogout;
    bool _busy;

    void Awake()
    {
        if (_startButton == null || _continueButton == null || _logoutButton == null || _statusText == null ||
            _startButton == _continueButton || _startButton == _logoutButton ||
            _continueButton == _logoutButton)
            throw new MissingReferenceException($"{name}: 시작하기, 계속하기, 로그아웃, 상태 UI 연결 필요");

        SetButtonsInteractable(false);
        _startButton.onClick.AddListener(HandleStartClicked);
        _continueButton.onClick.AddListener(HandleContinueClicked);
        _logoutButton.onClick.AddListener(HandleLogoutClicked);
    }

    void OnDestroy()
    {
        if (_startButton != null)
            _startButton.onClick.RemoveListener(HandleStartClicked);
        if (_continueButton != null)
            _continueButton.onClick.RemoveListener(HandleContinueClicked);
        if (_logoutButton != null)
            _logoutButton.onClick.RemoveListener(HandleLogoutClicked);
    }

    void SetButtonsInteractable(bool interactable)
    {
        _startButton.interactable = interactable;
        _continueButton.interactable = interactable;
        _logoutButton.interactable = interactable;
    }

    async void HandleStartClicked()
    {
        await RunRequestAsync(_requestStart);
    }

    async void HandleContinueClicked()
    {
        await RunRequestAsync(_requestContinue);
    }

    async void HandleLogoutClicked()
    {
        await RunRequestAsync(_requestLogout);
    }

    async Task RunRequestAsync(Func<Task<string>> request)
    {
        if (_busy || request == null)
            return;

        _busy = true;
        SetButtonsInteractable(false);
        _statusText.text = "처리 중...";

        string error;
        try
        {
            error = await request();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
            error = "요청을 완료하지 못했습니다. 다시 시도해 주세요.";
        }

        if (this == null || error == null)
            return;

        _statusText.text = error;
        _busy = false;
        SetButtonsInteractable(true);
    }

    /// <summary>
    /// 메뉴 버튼과 인증된 씬 전환 요청 연결
    /// </summary>
    /// <param name="showContinue">계속하기 버튼 표시 여부</param>
    /// <param name="requestStart">시작하기 요청</param>
    /// <param name="requestContinue">계속하기 요청</param>
    /// <param name="requestLogout">로그아웃 요청</param>
    public void Bind(bool showContinue, Func<Task<string>> requestStart, Func<Task<string>> requestContinue,
        Func<Task<string>> requestLogout)
    {
        if (_requestStart != null)
            throw new InvalidOperationException($"{name}: 메인 메뉴가 이미 연결됨");
        if (requestStart == null)
            throw new ArgumentNullException(nameof(requestStart));
        if (requestContinue == null)
            throw new ArgumentNullException(nameof(requestContinue));
        if (requestLogout == null)
            throw new ArgumentNullException(nameof(requestLogout));

        _requestStart = requestStart;
        _requestContinue = requestContinue;
        _requestLogout = requestLogout;
        _statusText.text = string.Empty;
        _startButton.gameObject.SetActive(!showContinue);
        _continueButton.gameObject.SetActive(showContinue);
        SetButtonsInteractable(true);

        Button selectedButton = showContinue ? _continueButton : _startButton;
        selectedButton.Select();
    }
}
