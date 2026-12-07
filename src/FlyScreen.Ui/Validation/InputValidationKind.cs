namespace FlyScreen.Ui.Validation;

/// <summary>
/// 输入校验类型。启用校验后可选基础数据类型，或 <see cref="Regex"/>（需提供表达式）。
/// </summary>
public enum InputValidationKind
{
    /// <summary>不按类型校验（仍可走 CustomValidator）。</summary>
    None = 0,

    /// <summary>自定义正则；表达式见 <c>ValidationPattern</c> / Request.Pattern。</summary>
    Regex = 1,

    /// <summary>日期；格式见 Format（如 yyyy-MM-dd）。</summary>
    Date = 2,

    /// <summary>时间；格式见 Format（如 HH:mm）。</summary>
    Time = 3,

    /// <summary>仅自定义委托。</summary>
    Custom = 4,

    /// <summary>整数。</summary>
    Integer = 5,

    /// <summary>小数 / 浮点。</summary>
    Decimal = 6,

    /// <summary>电子邮箱。</summary>
    Email = 7,

    /// <summary>
    /// 电话号码：国内手机/座机与国际号码。
    /// 可用 <c>ValidationFormat</c> 收窄：空/Any=全部；CN=国内；Mobile=手机；Landline=座机；International=国际。
    /// </summary>
    Phone = 8
}
