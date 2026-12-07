namespace FlyScreen.Ui.Validation;

/// <summary>
/// 表单级校验组：注册启用了错误反馈的输入控件；
/// <see cref="ValidateAll"/> 失败时应阻止提交。
/// </summary>
public sealed class InputValidationGroup
{
    private readonly List<IValidatableInput> _targets = new();

    public IReadOnlyList<IValidatableInput> Targets => _targets;

    public bool HasErrors => _targets.Any(t => t.HasValidationError);

    public void Add(IValidatableInput target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!_targets.Contains(target))
            _targets.Add(target);
    }

    public void Remove(IValidatableInput target) => _targets.Remove(target);

    public void Clear() => _targets.Clear();

    /// <summary>
    /// 校验全部已注册且 <see cref="IValidatableInput.IsValidationEnabled"/> 的控件。
    /// 返回 false 表示存在未通过项，调用方应阻止表单提交。
    /// </summary>
    public bool ValidateAll()
    {
        var ok = true;
        foreach (var t in _targets)
        {
            if (!t.IsValidationEnabled)
                continue;
            if (!t.Validate())
                ok = false;
        }

        return ok;
    }

    public IReadOnlyList<IValidatableInput> GetInvalid() =>
        _targets.Where(t => t.IsValidationEnabled && t.HasValidationError).ToList();
}
