namespace FlyScreen.Ui.Validation;

/// <summary>可参与表单校验的输入控件契约（跨端）。</summary>
public interface IValidatableInput
{
    /// <summary>是否启用输入错误反馈。</summary>
    bool IsValidationEnabled { get; }

    /// <summary>当前是否处于校验失败态。</summary>
    bool HasValidationError { get; }

    /// <summary>当前错误消息（无错误时为 null）。</summary>
    string? ValidationErrorMessage { get; }

    /// <summary>执行校验；失败时置错误态（红框等）并返回 false。</summary>
    bool Validate();

    /// <summary>清除错误态（再次输入时应调用）。</summary>
    void ClearValidationError();

    event EventHandler? ValidationStateChanged;
}
