using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로비 메뉴 표시와 화면 전환 요청
/// </summary>
[DisallowMultipleComponent]
public class LobbyMenuView : MonoBehaviour, ILobbyView
{
    [SerializeField] Button _continueButton;
    [SerializeField] Button _settingsButton;
    [SerializeField] Button _exitToMenuButton;
    [SerializeField] Button _exitToDesktopButton;
    [SerializeField] TMP_Text _exitStatusText;

    public event Action OnContinueRequested;
    public event Action OnSettingsRequested;
    public event Action OnExitToMenuRequested;

    void Awake()
    {
        if (_continueButton == null || _settingsButton == null ||
            _exitToMenuButton == null || _exitToDesktopButton == null || _exitStatusText == null)
            throw new MissingReferenceException($"{name}: 로비 메뉴 버튼과 종료 상태 텍스트 연결 필요");

        _exitToMenuButton.interactable = false;
        _continueButton.onClick.AddListener(HandleContinue);
        _settingsButton.onClick.AddListener(HandleSettings);
        _exitToMenuButton.onClick.AddListener(HandleExitToMenu);
        _exitToDesktopButton.onClick.AddListener(HandleExitToDesktop);
    }

    void OnDestroy()
    {
        if (_continueButton != null)
            _continueButton.onClick.RemoveListener(HandleContinue);
        if (_settingsButton != null)
            _settingsButton.onClick.RemoveListener(HandleSettings);
        if (_exitToMenuButton != null)
            _exitToMenuButton.onClick.RemoveListener(HandleExitToMenu);
        if (_exitToDesktopButton != null)
            _exitToDesktopButton.onClick.RemoveListener(HandleExitToDesktop);
    }

    void HandleContinue() => OnContinueRequested?.Invoke();
    void HandleSettings() => OnSettingsRequested?.Invoke();
    void HandleExitToMenu() => OnExitToMenuRequested?.Invoke();

    void HandleExitToDesktop()
    {
        Application.Quit();
    }

    /// <summary>
    /// 전환 상태에 따른 로비 메뉴 버튼 입력 갱신
    /// </summary>
    /// <param name="enabled">메뉴 입력 허용 여부</param>
    /// <param name="canExitToMenu">메인 메뉴 복귀 허용 여부</param>
    public void SetInteraction(bool enabled, bool canExitToMenu)
    {
        _continueButton.interactable = enabled;
        _settingsButton.interactable = enabled;
        _exitToMenuButton.interactable = enabled && canExitToMenu;
        _exitToDesktopButton.interactable = enabled;
    }

    /// <summary>
    /// 메인 메뉴 복귀 요청의 처리 상태 표시
    /// </summary>
    /// <param name="status">저장 또는 전환 상태의 안내 문구</param>
    public void SetExitStatus(string status)
    {
        _exitStatusText.text = status;
    }

    /// <summary>
    /// 로비 메뉴 표시와 최초 버튼 선택
    /// </summary>
    public void Open()
    {
        gameObject.SetActive(true);
        SetExitStatus(string.Empty);
        _continueButton.Select();
    }

    /// <summary>
    /// 로비 메뉴 숨김
    /// </summary>
    public void Close()
    {
        gameObject.SetActive(false);
    }
}
